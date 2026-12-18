using CatalogOrders.Contracts.Http;
using CatalogOrders.Contracts.Orders;
using OrderProcessing.Service.Products;
using OrderProcessing.Service.Security;

namespace OrderProcessing.Service.Orders;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        // The filter protects the whole /internal group. /health and Swagger stay outside.
        var group = app.MapGroup("/internal")
            .AddEndpointFilter<ApiKeyEndpointFilter>()
            .WithTags("Órdenes");

        group.MapPost(InternalApi.ProcessOrderRoute["/internal".Length..], ProcessAsync)
            .WithSummary("Valida una orden y calcula subtotales y total.")
            .Produces<ProcessOrderResponse>(StatusCodes.Status200OK)
            .Produces<ProcessOrderRejection>(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<IResult> ProcessAsync(
        ProcessOrderRequest request,
        IProductSnapshotReader reader,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("OrderProcessing.Service.Orders");

        // Structure first: if it fails, the database is not queried.
        var structuralErrors = OrderProcessor.ValidateStructure(request);
        if (structuralErrors.Count > 0)
            return Reject(logger, structuralErrors);

        var ids = request.Items.Select(i => i.ProductId).Distinct().ToArray();
        var products = await reader.ReadAsync(ids, cancellationToken);

        var result = OrderProcessor.Process(request, products);
        if (!result.IsSuccess)
            return Reject(logger, result.Errors);

        logger.LogInformation(
            "Orden procesada: {ItemCount} ítems, total {Total}",
            result.Response!.Lines.Count,
            result.Response.Total);

        return Results.Ok(result.Response);
    }

    private static IResult Reject(ILogger logger, IReadOnlyList<OrderValidationError> errors)
    {
        logger.LogInformation(
            "Orden rechazada: {ErrorCodes}",
            string.Join(", ", errors.Select(e => e.Code)));

        return Results.UnprocessableEntity(new ProcessOrderRejection(errors));
    }
}
