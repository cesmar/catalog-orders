using System.Net;
using System.Net.Http.Json;
using CatalogOrders.Application.Orders;
using CatalogOrders.Contracts.Orders;

namespace CatalogOrders.IntegrationTests;

/// <summary>
/// The rules of an order that need a real database: the stock only goes down when the order is saved,
/// and never goes below zero. The internal service is the fake of the fixture.
/// </summary>
[Collection(ApiCollection.Name)]
public class OrderTests(ApiFixture api)
{
    private static CreateOrderRequest OrderOf(int productId, int quantity) =>
        new([new OrderItemRequest(productId, quantity)]);

    [Fact]
    public async Task CreateOrder_Valid_Returns201AndDecrementsStock()
    {
        // Arrange: stock 10, and the "internal service" approves 3 units at 10.00.
        var product = await api.CreateProductAsync(stock: 10, price: 10m);
        api.OrderService.Responder = _ => FakeOrderServiceHandler.Calculation(
            new ProcessedOrderLine(product.Id, product.Name, 3, 10m, 30m));
        using var operador = await api.LoginAsOperatorAsync();

        // Act
        var response = await operador.PostAsJsonAsync("/api/orders", OrderOf(product.Id, 3));

        // Assert: 201 with the order, and the stock in the database went from 10 to 7.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.Equal(30m, order!.Total);
        var line = Assert.Single(order.Items);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(7, await api.GetStockAsync(product.Id));
    }

    [Fact]
    public async Task CreateOrder_StockChangedAfterCalculation_Returns409AndKeepsStock()
    {
        // Arrange: stock 2, but the "service" approves 5 units, as if another order had taken
        // the stock between the validation and the save (D7).
        var product = await api.CreateProductAsync(stock: 2);
        api.OrderService.Responder = _ => FakeOrderServiceHandler.Calculation(
            new ProcessedOrderLine(product.Id, product.Name, 5, 10m, 50m));
        using var operador = await api.LoginAsOperatorAsync();

        // Act
        var response = await operador.PostAsJsonAsync("/api/orders", OrderOf(product.Id, 5));

        // Assert: the conditional UPDATE did not apply, so nothing changed and no order was saved.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.stock-changed", problem.GetProperty("code").GetString());
        Assert.Equal(2, await api.GetStockAsync(product.Id));
        Assert.Equal(0, await api.CountOrderLinesAsync(product.Id));
    }

    [Fact]
    public async Task CreateOrder_OrderServiceDown_Returns503()
    {
        // Arrange: the "service" cannot be reached. The message must not reach the client.
        const string internalDetail = "boom-internal-detail";
        var product = await api.CreateProductAsync(stock: 10);
        api.OrderService.Responder = _ => throw new HttpRequestException(internalDetail);
        using var operador = await api.LoginAsOperatorAsync();

        // Act
        var response = await operador.PostAsJsonAsync("/api/orders", OrderOf(product.Id, 1));

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("order-service.unavailable", body);
        Assert.DoesNotContain(internalDetail, body);
        Assert.Equal(10, await api.GetStockAsync(product.Id));
        Assert.Equal(0, await api.CountOrderLinesAsync(product.Id));
    }

    [Fact]
    public async Task CreateOrder_ServiceRejectsStock_Returns409WithErrorOnTheProduct()
    {
        // Arrange: the "service" answers 422 InsufficientStock for this product.
        var product = await api.CreateProductAsync(stock: 2);
        api.OrderService.Responder = _ => FakeOrderServiceHandler.Rejection(new OrderValidationError(
            OrderValidationErrorCodes.InsufficientStock,
            $"Stock insuficiente para '{product.Name}': disponible 2, solicitado 5",
            product.Id));
        using var operador = await api.LoginAsOperatorAsync();

        // Act
        var response = await operador.PostAsJsonAsync("/api/orders", OrderOf(product.Id, 5));

        // Assert: 409, with the error under the key of that product, as the frontend expects.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.rejected", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty($"items[productId={product.Id}]", out _));
        Assert.Equal(2, await api.GetStockAsync(product.Id));
    }
}
