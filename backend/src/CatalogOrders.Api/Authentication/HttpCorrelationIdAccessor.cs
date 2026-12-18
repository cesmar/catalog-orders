using CatalogOrders.Infrastructure.Http;

namespace CatalogOrders.Api.Authentication;

/// <summary>Reads the correlation id that <c>CorrelationIdMiddleware</c> stored for the current request.</summary>
public sealed class HttpCorrelationIdAccessor(IHttpContextAccessor httpContextAccessor) : ICorrelationIdAccessor
{
    public const string ItemKey = "CorrelationId";

    public string? CorrelationId =>
        httpContextAccessor.HttpContext?.Items[ItemKey] as string;
}
