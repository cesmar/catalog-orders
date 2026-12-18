namespace CatalogOrders.Infrastructure.Http;

/// <summary>Correlation id of the current request, to pass it on to other services. Implemented by the Api.</summary>
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; }
}
