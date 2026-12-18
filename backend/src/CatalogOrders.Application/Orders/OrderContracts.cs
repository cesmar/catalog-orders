using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Domain.Enums;

namespace CatalogOrders.Application.Orders;

public sealed record CreateOrderRequest(IReadOnlyList<OrderItemRequest> Items);

public sealed record OrderItemRequest(int ProductId, int Quantity);

public sealed record OrderDetailDto(
    int Id,
    DateTimeOffset OrderDate,
    OrderStatus Status,
    string StatusName,
    decimal Total,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset? UpdatedAt,
    string? UpdatedBy,
    IReadOnlyList<OrderLineDto> Items);

/// <summary>Line with the values stored when the order was registered, not the current ones of the product (D8).</summary>
public sealed record OrderLineDto(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);

public sealed record OrderQuery : PagedRequest
{
    /// <summary>First day to include, in Lima time (yyyy-MM-dd).</summary>
    public DateOnly? DateFrom { get; init; }

    /// <summary>Last day to include, in Lima time (yyyy-MM-dd).</summary>
    public DateOnly? DateTo { get; init; }

    public OrderStatus? Status { get; init; }
}

public sealed record OrderListItemDto(
    int Id,
    DateTimeOffset OrderDate,
    OrderStatus Status,
    string StatusName,
    decimal Total,
    int ItemCount,
    string CreatedBy);
