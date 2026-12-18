using CatalogOrders.Application.Abstractions.Authentication;
using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Domain.Entities;
using CatalogOrders.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CatalogOrders.Application.Orders;

public interface IOrderService
{
    Task<Result<PagedResult<OrderListItemDto>>> ListAsync(OrderQuery query, CancellationToken cancellationToken);
    Task<Result<OrderDetailDto>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<Result<OrderDetailDto>> GetAsync(int id, CancellationToken cancellationToken);
    Task<Result<OrderDetailDto>> CancelAsync(int id, CancellationToken cancellationToken);
}

public sealed class OrderService(
    IApplicationDbContext db,
    IOrderProcessingClient processingClient,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<OrderService> logger) : IOrderService
{
    public async Task<Result<PagedResult<OrderListItemDto>>> ListAsync(
        OrderQuery query,
        CancellationToken cancellationToken)
    {
        var orders = db.Orders.AsNoTracking();

        // D21: the days are Lima days; From is inclusive and To is exclusive. Uses IX_Order_OrderDate.
        var (from, to) = LimaDateRange.ToUtcRange(query.DateFrom, query.DateTo);

        if (from is not null)
            orders = orders.Where(o => o.OrderDate >= from);

        if (to is not null)
            orders = orders.Where(o => o.OrderDate < to);

        if (query.Status is not null)
            orders = orders.Where(o => o.Status == query.Status);

        var page = await orders
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderListItemDto(
                o.Id,
                o.OrderDate,
                o.Status,
                o.Status == OrderStatus.Registered ? "Registrada" : "Anulada",
                o.Total,
                o.Details.Count,
                o.CreatedBy))
            .ToPagedResultAsync(query, cancellationToken);

        return Result<PagedResult<OrderListItemDto>>.Success(page);
    }

    public async Task<Result<OrderDetailDto>> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var items = request.Items.Select(i => new OrderItemInput(i.ProductId, i.Quantity)).ToList();

        // The internal service validates the order and calculates the amounts. Its error goes out as it is.
        var calculation = await processingClient.ProcessAsync(items, cancellationToken);
        if (!calculation.IsSuccess)
            return calculation.Error!;

        var saved = await SaveOrderAsync(calculation.Value!, cancellationToken);
        if (!saved.IsSuccess)
            return saved.Error!;

        logger.LogInformation(
            "Orden {OrderId} registrada: {ItemCount} ítems, total {Total}",
            saved.Value,
            calculation.Value!.Lines.Count,
            calculation.Value.Total);

        return await GetAsync(saved.Value, cancellationToken);
    }

    public async Task<Result<OrderDetailDto>> GetAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailDto(
                o.Id,
                o.OrderDate,
                o.Status,
                o.Status == OrderStatus.Registered ? "Registrada" : "Anulada",
                o.Total,
                o.CreatedAt,
                o.CreatedBy,
                o.UpdatedAt,
                o.UpdatedBy,
                o.Details
                    .OrderBy(d => d.Id)
                    .Select(d => new OrderLineDto(d.ProductId, d.ProductName, d.Quantity, d.UnitPrice, d.Subtotal))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return order is null ? OrderErrors.NotFound() : Result<OrderDetailDto>.Success(order);
    }

    public async Task<Result<OrderDetailDto>> CancelAsync(int id, CancellationToken cancellationToken)
    {
        if (!await db.Orders.AnyAsync(o => o.Id == id, cancellationToken))
            return OrderErrors.NotFound();

        var cancelled = await CancelAndReturnStockAsync(id, cancellationToken);
        if (!cancelled.IsSuccess)
            return cancelled.Error!;

        logger.LogInformation("Orden {OrderId} anulada", id);

        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Changes the status and gives the stock back in one transaction.</summary>
    private async Task<Result<Unit>> CancelAndReturnStockAsync(int id, CancellationToken cancellationToken)
    {
        var now = (DateTimeOffset?)timeProvider.GetUtcNow();
        var userName = currentUser.UserName ?? "system";

        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // Leaving without commit rolls the transaction back.
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // Conditional UPDATE, same pattern as the stock (D7): of two simultaneous cancellations,
            // only one changes a row, so the stock is never returned twice.
            var rows = await db.Orders
                .Where(o => o.Id == id && o.Status == OrderStatus.Registered)
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(o => o.Status, OrderStatus.Cancelled)
                        .SetProperty(o => o.UpdatedAt, now)
                        .SetProperty(o => o.UpdatedBy, userName),
                    cancellationToken);

            if (rows == 0)
                return OrderErrors.NotCancellable();

            // Same order by product as when registering, to avoid deadlocks.
            var lines = await db.OrderDetails
                .AsNoTracking()
                .Where(d => d.OrderId == id)
                .OrderBy(d => d.ProductId)
                .Select(d => new { d.ProductId, d.Quantity })
                .ToListAsync(cancellationToken);

            foreach (var line in lines)
            {
                // The stock goes back even if the product is now inactive.
                await db.Products
                    .Where(p => p.Id == line.ProductId)
                    .ExecuteUpdateAsync(
                        s => s
                            .SetProperty(p => p.Stock, p => p.Stock + line.Quantity)
                            .SetProperty(p => p.UpdatedAt, now)
                            .SetProperty(p => p.UpdatedBy, userName),
                        cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        });
    }

    /// <summary>Discounts the stock and saves the order in one transaction. Returns the id of the order.</summary>
    private async Task<Result<int>> SaveOrderAsync(OrderCalculation calculation, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var userName = currentUser.UserName ?? "system";

        // Lines sorted by product: two simultaneous orders lock rows in the same order and cannot deadlock.
        var lines = calculation.Lines.OrderBy(l => l.ProductId).ToList();

        // The strategy repeats the whole block if the database fails with a transient error (when retries are on).
        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // A repeated attempt must not find the entities of the previous one.
            db.Products.Local.Clear();
            db.Orders.Local.Clear();

            // Leaving without commit rolls the transaction back.
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            foreach (var line in lines)
            {
                // D7: conditional UPDATE. Zero rows means someone else took the stock or deactivated the product.
                // ExecuteUpdate skips the interceptor (D15): the audit fields are set here.
                var rows = await db.Products
                    .Where(p => p.Id == line.ProductId && p.IsActive && p.Stock >= line.Quantity)
                    .ExecuteUpdateAsync(
                        s => s
                            .SetProperty(p => p.Stock, p => p.Stock - line.Quantity)
                            .SetProperty(p => p.UpdatedAt, (DateTimeOffset?)now)
                            .SetProperty(p => p.UpdatedBy, userName),
                        cancellationToken);

                if (rows == 0)
                    return OrderErrors.StockChanged(line.ProductName);
            }

            // D8, S2: name, price and subtotal are the ones the internal service calculated.
            var order = new Order
            {
                OrderDate = now,
                Status = OrderStatus.Registered,
                Total = calculation.Total,
                Details = lines
                    .Select(l => new OrderDetail
                    {
                        ProductId = l.ProductId,
                        ProductName = l.ProductName,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice,
                        Subtotal = l.Subtotal
                    })
                    .ToList()
            };

            db.Orders.Add(order);

            var saved = await db.SaveAsync(cancellationToken);
            if (!saved.IsSuccess)
                return saved.Error!;

            await transaction.CommitAsync(cancellationToken);
            return Result<int>.Success(order.Id);
        });
    }
}
