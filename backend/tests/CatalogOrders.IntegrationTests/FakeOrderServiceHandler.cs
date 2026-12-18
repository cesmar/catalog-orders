using System.Net;
using System.Net.Http.Json;
using CatalogOrders.Contracts.Orders;

namespace CatalogOrders.IntegrationTests;

/// <summary>
/// Takes the place of the internal order service. Each test sets <see cref="Responder"/> to decide
/// what the "service" answers: a calculation, a rejection, or an exception (service down).
/// </summary>
public sealed class FakeOrderServiceHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; } = _ =>
        throw new InvalidOperationException("The test did not set the answer of the fake order service.");

    /// <summary>The requests the API sent, in order. Useful to check what the API asked for.</summary>
    public List<ProcessOrderRequest> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is not null)
        {
            var body = await request.Content.ReadFromJsonAsync<ProcessOrderRequest>(cancellationToken);
            if (body is not null)
            {
                lock (Requests)
                {
                    Requests.Add(body);
                }
            }
        }

        return Responder(request);
    }

    /// <summary>200: the order is valid and these are its amounts.</summary>
    public static HttpResponseMessage Calculation(params ProcessedOrderLine[] lines) =>
        Json(HttpStatusCode.OK, new ProcessOrderResponse(lines, lines.Sum(l => l.Subtotal)));

    /// <summary>422: the order is rejected with these errors.</summary>
    public static HttpResponseMessage Rejection(params OrderValidationError[] errors) =>
        Json(HttpStatusCode.UnprocessableEntity, new ProcessOrderRejection(errors));

    private static HttpResponseMessage Json<T>(HttpStatusCode status, T body) =>
        new(status) { Content = JsonContent.Create(body) };
}
