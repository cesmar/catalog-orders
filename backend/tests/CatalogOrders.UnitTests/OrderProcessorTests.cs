using CatalogOrders.Contracts.Orders;
using OrderProcessing.Service.Orders;
using OrderProcessing.Service.Products;

namespace CatalogOrders.UnitTests;

/// <summary>The rules of an order live in <see cref="OrderProcessor"/>: it is pure, so no database is needed.</summary>
public class OrderProcessorTests
{
    private static ProcessOrderRequest Order(params (int ProductId, int Quantity)[] items) =>
        new([.. items.Select(i => new ProcessOrderItem(i.ProductId, i.Quantity))]);

    [Fact]
    public void ValidateStructure_EmptyItems_ReturnsEmptyOrder()
    {
        // Arrange
        var request = Order();

        // Act
        var errors = OrderProcessor.ValidateStructure(request);

        // Assert
        var error = Assert.Single(errors);
        Assert.Equal(OrderValidationErrorCodes.EmptyOrder, error.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateStructure_ZeroOrNegativeQuantity_ReturnsInvalidQuantity(int quantity)
    {
        var request = Order((1, quantity));

        var errors = OrderProcessor.ValidateStructure(request);

        var error = Assert.Single(errors);
        Assert.Equal(OrderValidationErrorCodes.InvalidQuantity, error.Code);
        Assert.Equal(1, error.ProductId);
    }

    [Fact]
    public void ValidateStructure_RepeatedProduct_ReturnsDuplicateProduct()
    {
        var request = Order((7, 1), (7, 2));

        var errors = OrderProcessor.ValidateStructure(request);

        var error = Assert.Single(errors);
        Assert.Equal(OrderValidationErrorCodes.DuplicateProduct, error.Code);
        Assert.Equal(7, error.ProductId);
    }

    [Fact]
    public void Process_NotFoundInactiveAndInsufficientStock_ReturnsThreeErrors()
    {
        // Arrange: product 1 has too little stock, 2 is inactive and 3 does not exist.
        var products = new Dictionary<int, ProductSnapshot>
        {
            [1] = new(1, "Teclado", 50m, Stock: 2, IsActive: true),
            [2] = new(2, "Mouse", 20m, Stock: 10, IsActive: false),
        };
        var request = Order((1, 5), (2, 1), (3, 1));

        // Act
        var result = OrderProcessor.Process(request, products);

        // Assert: the errors accumulate, the first one does not stop the check.
        Assert.False(result.IsSuccess);
        Assert.Equal(
            [
                OrderValidationErrorCodes.InsufficientStock,
                OrderValidationErrorCodes.ProductInactive,
                OrderValidationErrorCodes.ProductNotFound,
            ],
            result.Errors.Select(e => e.Code));
    }

    [Fact]
    public void Process_QuantityEqualsStock_IsAccepted()
    {
        // Arrange: the limit itself is allowed; only asking for more than the stock is rejected.
        var products = new Dictionary<int, ProductSnapshot> { [1] = new(1, "Teclado", 50m, Stock: 5, IsActive: true) };
        var request = Order((1, 5));

        var result = OrderProcessor.Process(request, products);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Process_ValidOrder_CalculatesSubtotalsAndTotal()
    {
        // Arrange: 3 x 19.99 and 2 x 0.10 (S1).
        var products = new Dictionary<int, ProductSnapshot>
        {
            [1] = new(1, "Cable", 19.99m, Stock: 10, IsActive: true),
            [2] = new(2, "Sticker", 0.10m, Stock: 10, IsActive: true),
        };
        var request = Order((1, 3), (2, 2));

        // Act
        var result = OrderProcessor.Process(request, products);

        // Assert
        Assert.True(result.IsSuccess);
        var response = result.Response!;
        Assert.Equal([59.97m, 0.20m], response.Lines.Select(l => l.Subtotal));
        Assert.Equal(60.17m, response.Total);
    }
}
