namespace OrderProcessing.Service.Products;

/// <summary>Product data read at processing time. Not shared with the API entities (D3).</summary>
public sealed record ProductSnapshot(int Id, string Name, decimal Price, int Stock, bool IsActive);
