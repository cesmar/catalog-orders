using System.Net;
using System.Net.Http.Json;
using CatalogOrders.Application.Products;

namespace CatalogOrders.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ProductPermissionTests(ApiFixture api)
{
    [Fact]
    public async Task CreateProduct_AsOperator_Returns403()
    {
        // Arrange: a valid request, so the only reason to fail is the role. The category exists.
        var existing = await api.CreateProductAsync(stock: 1);
        using var operador = await api.LoginAsOperatorAsync();
        var request = new SaveProductRequest($"IT-{Guid.NewGuid():N}", null, 10m, 5, existing.CategoryId);

        // Act
        var response = await operador.PostAsJsonAsync("/api/products", request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
