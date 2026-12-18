using CatalogOrders.Application.Abstractions.Results;

namespace CatalogOrders.Application.Orders;

public static class OrderErrors
{
    public static Error NotFound() =>
        Error.NotFound("order.not-found", "La orden no existe.");

    /// <summary>The order cannot be registered because of the state of its products.</summary>
    public static Error Rejected(IReadOnlyDictionary<string, string[]> fields) =>
        new("order.rejected", "No se pudo registrar la orden", ErrorType.Conflict, fields);

    /// <summary>Another order took the stock between the calculation and the save (D7).</summary>
    public static Error StockChanged(string productName) =>
        Error.Conflict(
            "order.stock-changed",
            $"El stock de '{productName}' cambió mientras se registraba la orden. Revisa la orden e intenta de nuevo.");

    public static Error NotCancellable() =>
        Error.Conflict("order.not-cancellable", "Solo se pueden anular órdenes registradas");

    public static Error ServiceUnavailable() =>
        Error.Unavailable(
            "order-service.unavailable",
            "El servicio de procesamiento de órdenes no está disponible. Intenta en unos minutos.");
}
