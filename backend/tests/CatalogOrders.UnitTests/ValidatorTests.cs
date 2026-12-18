using CatalogOrders.Application;
using CatalogOrders.Application.Orders;
using CatalogOrders.Application.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CatalogOrders.UnitTests;

/// <summary>
/// The validators are internal, so they are asked for by their public interface, as the API does.
/// This also checks that they are registered.
/// </summary>
public class ValidatorTests
{
    private static readonly ServiceProvider Services =
        new ServiceCollection().AddApplication().BuildServiceProvider();

    private static IValidator<T> ValidatorOf<T>() => Services.GetRequiredService<IValidator<T>>();

    public static TheoryData<CreateOrderRequest> InvalidOrders => new()
    {
        new CreateOrderRequest([]),
        new CreateOrderRequest([new OrderItemRequest(1, 1), new OrderItemRequest(1, 2)]),
    };

    [Theory]
    [MemberData(nameof(InvalidOrders))]
    public void CreateOrderRequestValidator_EmptyOrRepeatedItems_FailsOnItems(CreateOrderRequest request)
    {
        var result = ValidatorOf<CreateOrderRequest>().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrderRequest.Items));
    }

    [Theory]
    [InlineData(0, 5, nameof(SaveProductRequest.Price))]
    [InlineData(10, -1, nameof(SaveProductRequest.Stock))]
    public void SaveProductRequestValidator_InvalidPriceOrStock_FailsOnThatField(
        decimal price, int stock, string expectedProperty)
    {
        var request = new SaveProductRequest("Teclado", null, price, stock, CategoryId: 1);

        var result = ValidatorOf<SaveProductRequest>().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void OrderQueryValidator_DateFromAfterDateTo_FailsOnDateFrom()
    {
        var query = new OrderQuery
        {
            DateFrom = new DateOnly(2026, 12, 18),
            DateTo = new DateOnly(2026, 12, 17),
        };

        var result = ValidatorOf<OrderQuery>().Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(OrderQuery.DateFrom));
    }
}
