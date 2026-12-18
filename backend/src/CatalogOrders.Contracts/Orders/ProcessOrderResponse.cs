namespace CatalogOrders.Contracts.Orders;

public sealed record ProcessOrderResponse(IReadOnlyList<ProcessedOrderLine> Lines, decimal Total);

public sealed record ProcessedOrderLine(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
