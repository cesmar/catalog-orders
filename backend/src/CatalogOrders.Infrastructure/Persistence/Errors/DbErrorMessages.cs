namespace CatalogOrders.Infrastructure.Persistence.Errors;

internal static class DbErrorMessages
{
    /// <summary>Unique indexes that map to a form field (reported as a validation error).</summary>
    public static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueIndexes =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["UQ_AppUser_UserName"] = ("userName", "El nombre de usuario ya está registrado."),
            ["UQ_Category_Name"] = ("name", "Ya existe una categoría con ese nombre.")
        };

    public const string DuplicateCode = "db.duplicate";
    public const string DuplicateMessage = "El registro ya existe.";
    public const string ConstraintCode = "db.constraint";
    public const string ConstraintMessage = "La operación no cumple una regla de los datos.";
}
