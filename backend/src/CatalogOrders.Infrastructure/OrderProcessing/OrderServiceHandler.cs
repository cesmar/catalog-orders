using CatalogOrders.Contracts.Http;
using CatalogOrders.Infrastructure.Http;
using Microsoft.Extensions.Options;

namespace CatalogOrders.Infrastructure.OrderProcessing;

/// <summary>Adds the API key and the correlation id of the current request to every call.</summary>
public sealed class OrderServiceHandler(
    IOptions<OrderServiceOptions> options,
    ICorrelationIdAccessor correlationIdAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.TryAddWithoutValidation(InternalApi.ApiKeyHeader, options.Value.ApiKey);

        if (correlationIdAccessor.CorrelationId is { } correlationId)
            request.Headers.TryAddWithoutValidation(InternalApi.CorrelationIdHeader, correlationId);

        return base.SendAsync(request, cancellationToken);
    }
}
