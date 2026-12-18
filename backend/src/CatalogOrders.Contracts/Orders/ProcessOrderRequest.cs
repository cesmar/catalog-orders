namespace CatalogOrders.Contracts.Orders;

public sealed record ProcessOrderRequest(IReadOnlyList<ProcessOrderItem> Items);

public sealed record ProcessOrderItem(int ProductId, int Quantity);
