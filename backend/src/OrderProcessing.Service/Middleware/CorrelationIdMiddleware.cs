using CatalogOrders.Contracts.Http;

namespace OrderProcessing.Service.Middleware;

/// <summary>
/// Reads X-Correlation-Id (or generates one), returns it in the response and adds it to the logging scope.
/// Same behavior as the API's middleware: the internal service only references Contracts, so it is repeated here.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ReadOrCreate(context);

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[InternalApi.CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }

    private static string ReadOrCreate(HttpContext context)
    {
        var value = context.Request.Headers[InternalApi.CorrelationIdHeader].FirstOrDefault();

        return !string.IsNullOrWhiteSpace(value) && value.Length <= MaxLength && value.All(IsSafe)
            ? value
            : Guid.NewGuid().ToString("N");
    }

    private static bool IsSafe(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_';
}
