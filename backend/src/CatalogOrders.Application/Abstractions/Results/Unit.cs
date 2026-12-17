namespace CatalogOrders.Application.Abstractions.Results;

/// <summary>Return type for operations that have no value to return.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = new();
}
