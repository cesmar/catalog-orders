namespace CatalogOrders.Application.Abstractions.Results;

public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? Fields = null)
{
    public const string ValidationCode = "validation";
    public const string ValidationMessage = "Hay datos por corregir.";

    public static Error NotFound(string code, string message) =>
        new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) =>
        new(code, message, ErrorType.Conflict);

    public static Error Forbidden(string code, string message) =>
        new(code, message, ErrorType.Forbidden);

    public static Error Unauthorized(string code, string message) =>
        new(code, message, ErrorType.Unauthorized);

    public static Error Unavailable(string code, string message) =>
        new(code, message, ErrorType.Unavailable);

    public static Error Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new(ValidationCode, ValidationMessage, ErrorType.Validation, fields);
}
