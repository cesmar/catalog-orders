using System.Security.Cryptography;
using System.Text;
using CatalogOrders.Contracts.Http;
using Microsoft.Extensions.Options;

namespace OrderProcessing.Service.Security;

/// <summary>Rejects requests without the shared API key (D6).</summary>
public sealed class ApiKeyEndpointFilter(
    IOptions<InternalApiOptions> options,
    ILogger<ApiKeyEndpointFilter> logger) : IEndpointFilter
{
    private readonly byte[] _expectedHash = Hash(options.Value.ApiKey);

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var received = context.HttpContext.Request.Headers[InternalApi.ApiKeyHeader].FirstOrDefault() ?? string.Empty;

        // Comparing SHA-256 hashes gives both sides the same length, so the comparison
        // reveals neither the length nor a matching prefix of the key.
        if (!CryptographicOperations.FixedTimeEquals(Hash(received), _expectedHash))
        {
            logger.LogWarning(
                "Petición rechazada: API key ausente o inválida en {Path}",
                context.HttpContext.Request.Path);

            return ValueTask.FromResult<object?>(
                Results.Problem(title: "No autorizado.", statusCode: StatusCodes.Status401Unauthorized));
        }

        return next(context);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
