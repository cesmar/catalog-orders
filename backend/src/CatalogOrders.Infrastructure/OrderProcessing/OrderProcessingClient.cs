using System.Net;
using System.Net.Http.Json;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Application.Orders;
using CatalogOrders.Contracts.Http;
using CatalogOrders.Contracts.Orders;
using Microsoft.Extensions.Logging;

namespace CatalogOrders.Infrastructure.OrderProcessing;

public sealed class OrderProcessingClient(HttpClient httpClient, ILogger<OrderProcessingClient> logger)
    : IOrderProcessingClient
{
    // Errors about the state of the products (409). The rest describe a malformed order (400).
    private static readonly HashSet<string> ProductStateCodes =
    [
        OrderValidationErrorCodes.ProductNotFound,
        OrderValidationErrorCodes.ProductInactive,
        OrderValidationErrorCodes.InsufficientStock
    ];

    public async Task<Result<OrderCalculation>> ProcessAsync(
        IReadOnlyList<OrderItemInput> items,
        CancellationToken cancellationToken)
    {
        var request = new ProcessOrderRequest(items.Select(i => new ProcessOrderItem(i.ProductId, i.Quantity)).ToList());

        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                InternalApi.ProcessOrderRoute, request, cancellationToken);

            return response.StatusCode switch
            {
                HttpStatusCode.OK => await ReadCalculationAsync(response, cancellationToken),
                HttpStatusCode.UnprocessableEntity => await ReadRejectionAsync(response, cancellationToken),
                HttpStatusCode.Unauthorized => ApiKeyRejected(),
                _ => Unavailable($"respuesta inesperada {(int)response.StatusCode}", null)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // The caller gave up: not a service failure.
        }
        catch (Exception ex)
        {
            // Timeout, connection error, open circuit or unreadable body.
            return Unavailable("falló la llamada", ex);
        }
    }

    private static async Task<Result<OrderCalculation>> ReadCalculationAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadFromJsonAsync<ProcessOrderResponse>(cancellationToken)
            ?? throw new InvalidOperationException("El servicio interno devolvió un cuerpo vacío.");

        var lines = body.Lines
            .Select(l => new OrderCalculationLine(l.ProductId, l.ProductName, l.Quantity, l.UnitPrice, l.Subtotal))
            .ToList();

        return Result<OrderCalculation>.Success(new OrderCalculation(lines, body.Total));
    }

    private static async Task<Result<OrderCalculation>> ReadRejectionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var rejection = await response.Content.ReadFromJsonAsync<ProcessOrderRejection>(cancellationToken)
            ?? throw new InvalidOperationException("El servicio interno devolvió un cuerpo vacío.");

        // items = whole order; items[productId=5] = that product.
        var fields = rejection.Errors
            .GroupBy(e => e.ProductId is null ? "items" : $"items[productId={e.ProductId}]")
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());

        return rejection.Errors.Any(e => ProductStateCodes.Contains(e.Code))
            ? OrderErrors.Rejected(fields)
            : Error.Validation(fields);
    }

    private Result<OrderCalculation> ApiKeyRejected()
    {
        logger.LogError("API key rechazada por el servicio interno");
        return OrderErrors.ServiceUnavailable();
    }

    // The details go to the log only; the user never sees them.
    private Result<OrderCalculation> Unavailable(string reason, Exception? exception)
    {
        logger.LogError(exception, "Servicio de procesamiento de órdenes no disponible: {Reason}", reason);
        return OrderErrors.ServiceUnavailable();
    }
}
