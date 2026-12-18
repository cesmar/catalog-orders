using CatalogOrders.Application.Abstractions.Results;

namespace CatalogOrders.Application.Products;

public static class ProductErrors
{
    public static Error NotFound() =>
        Error.NotFound("product.not-found", "El producto no existe.");

    public static Error CategoryNotFound() =>
        Error.Validation(new Dictionary<string, string[]> { ["categoryId"] = ["La categoría no existe"] });

    public static Error CategoryInactive(string categoryName) =>
        Error.Conflict("product.category-inactive", $"La categoría '{categoryName}' está inactiva");
}
