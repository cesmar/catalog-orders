using CatalogOrders.Application.Abstractions.Results;

namespace CatalogOrders.Application.Orders;

/// <summary>Asks the internal service to validate an order and calculate its amounts.</summary>
public interface IOrderProcessingClient
{
    Task<Result<OrderCalculation>> ProcessAsync(
        IReadOnlyList<OrderItemInput> items,
        CancellationToken cancellationToken);
}
