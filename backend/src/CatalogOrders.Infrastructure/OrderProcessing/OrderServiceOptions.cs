namespace CatalogOrders.Infrastructure.OrderProcessing;

public sealed class OrderServiceOptions
{
    public const string SectionName = "OrderService";
    public const int ApiKeyMinLength = 32;

    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Same value as InternalApi:ApiKey of the internal service.</summary>
    public string ApiKey { get; init; } = string.Empty;

    public static bool IsValid(OrderServiceOptions options) =>
        Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _) && options.ApiKey.Length >= ApiKeyMinLength;

    public const string InvalidMessage =
        "OrderService:BaseUrl debe ser una URL absoluta y OrderService:ApiKey debe tener al menos 32 caracteres.";
}
