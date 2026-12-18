using CatalogOrders.Contracts.Orders;
using OrderProcessing.Service.Products;

namespace OrderProcessing.Service.Orders;

public sealed record OrderProcessingResult(
    ProcessOrderResponse? Response,
    IReadOnlyList<OrderValidationError> Errors)
{
    public bool IsSuccess => Response is not null;

    public static OrderProcessingResult Success(ProcessOrderResponse response) => new(response, []);
    public static OrderProcessingResult Rejected(IReadOnlyList<OrderValidationError> errors) => new(null, errors);
}

/// <summary>Validates an order and calculates its amounts. Pure: no database, no HTTP.</summary>
public static class OrderProcessor
{
    private const int Decimals = 2;

    /// <summary>Checks the shape of the request. It needs no data, so it runs before reading products.</summary>
    public static IReadOnlyList<OrderValidationError> ValidateStructure(ProcessOrderRequest request)
    {
        var items = request.Items;
        if (items is null || items.Count == 0)
        {
            return [new OrderValidationError(
                OrderValidationErrorCodes.EmptyOrder, "La orden debe tener al menos un producto.", null)];
        }

        var errors = new List<OrderValidationError>();

        foreach (var item in items.Where(i => i.Quantity <= 0))
        {
            errors.Add(new OrderValidationError(
                OrderValidationErrorCodes.InvalidQuantity,
                $"La cantidad del producto {item.ProductId} debe ser mayor a 0.",
                item.ProductId));
        }

        // S3: a repeated product is rejected; one error per product, however many times it repeats.
        foreach (var group in items.GroupBy(i => i.ProductId).Where(g => g.Count() > 1))
        {
            errors.Add(new OrderValidationError(
                OrderValidationErrorCodes.DuplicateProduct,
                $"El producto {group.Key} está repetido. Ajusta su cantidad en una sola línea.",
                group.Key));
        }

        return errors;
    }

    /// <summary>Checks every product and calculates subtotals and total (S1). Assumes a valid structure.</summary>
    public static OrderProcessingResult Process(
        ProcessOrderRequest request,
        IReadOnlyDictionary<int, ProductSnapshot> products)
    {
        var errors = new List<OrderValidationError>();
        var lines = new List<ProcessedOrderLine>();

        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                errors.Add(new OrderValidationError(
                    OrderValidationErrorCodes.ProductNotFound,
                    $"El producto {item.ProductId} no existe.",
                    item.ProductId));
            }
            else if (!product.IsActive)
            {
                errors.Add(new OrderValidationError(
                    OrderValidationErrorCodes.ProductInactive,
                    $"El producto '{product.Name}' no está disponible.",
                    item.ProductId));
            }
            else if (product.Stock < item.Quantity)
            {
                errors.Add(new OrderValidationError(
                    OrderValidationErrorCodes.InsufficientStock,
                    $"Stock insuficiente para '{product.Name}': disponible {product.Stock}, solicitado {item.Quantity}",
                    item.ProductId));
            }
            else
            {
                lines.Add(new ProcessedOrderLine(
                    product.Id,
                    product.Name,
                    item.Quantity,
                    product.Price,
                    Round(product.Price * item.Quantity)));
            }
        }

        if (errors.Count > 0)
            return OrderProcessingResult.Rejected(errors);

        return OrderProcessingResult.Success(new ProcessOrderResponse(lines, Round(lines.Sum(l => l.Subtotal))));
    }

    private static decimal Round(decimal value) => Math.Round(value, Decimals, MidpointRounding.AwayFromZero);
}
