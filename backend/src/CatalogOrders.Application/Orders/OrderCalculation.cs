namespace CatalogOrders.Application.Orders;

public sealed record OrderItemInput(int ProductId, int Quantity);

/// <summary>Amounts calculated by the internal service. Application does not reference Contracts.</summary>
public sealed record OrderCalculation(IReadOnlyList<OrderCalculationLine> Lines, decimal Total);

public sealed record OrderCalculationLine(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
