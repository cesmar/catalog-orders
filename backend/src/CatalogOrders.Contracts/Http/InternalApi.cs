namespace CatalogOrders.Contracts.Http;

/// <summary>Route and HTTP headers shared by the API and the internal service.</summary>
public static class InternalApi
{
    public const string ProcessOrderRoute = "/internal/orders/process";

    public const string ApiKeyHeader = "X-Api-Key";
    public const string CorrelationIdHeader = "X-Correlation-Id";
}
