namespace CatalogOrders.Contracts.Orders;

public static class OrderValidationErrorCodes
{
    // Structure of the request.
    public const string EmptyOrder = nameof(EmptyOrder);
    public const string InvalidQuantity = nameof(InvalidQuantity);
    public const string DuplicateProduct = nameof(DuplicateProduct);

    // State of the products.
    public const string ProductNotFound = nameof(ProductNotFound);
    public const string ProductInactive = nameof(ProductInactive);
    public const string InsufficientStock = nameof(InsufficientStock);
}
