using CatalogOrders.Application.Abstractions.Results;

namespace CatalogOrders.Application.Categories;

public static class CategoryErrors
{
    /// <summary>Also used by the database error translator, for the unique index race.</summary>
    public const string DuplicateNameCode = "category.duplicate-name";

    public static Error NotFound() =>
        Error.NotFound("category.not-found", "La categoría no existe.");

    public static Error DuplicateName(string name) =>
        Error.Conflict(DuplicateNameCode, $"Ya existe una categoría con el nombre '{name}'");

    public static Error HasActiveProducts(int count) =>
        Error.Conflict("category.has-active-products", count == 1
            ? "La categoría tiene 1 producto activo. Desactívalo o muévelo antes de desactivarla."
            : $"La categoría tiene {count} productos activos. Desactívalos o muévelos antes de desactivarla.");
}
