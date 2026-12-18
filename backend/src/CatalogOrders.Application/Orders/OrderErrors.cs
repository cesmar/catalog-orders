using CatalogOrders.Application.Abstractions.Results;

namespace CatalogOrders.Application.Orders;

public static class OrderErrors
{
    /// <summary>The order cannot be registered because of the state of its products.</summary>
    public static Error Rejected(IReadOnlyDictionary<string, string[]> fields) =>
        new("order.rejected", "No se pudo registrar la orden", ErrorType.Conflict, fields);

    public static Error ServiceUnavailable() =>
        Error.Unavailable(
            "order-service.unavailable",
            "El servicio de procesamiento de órdenes no está disponible. Intenta en unos minutos.");
}
