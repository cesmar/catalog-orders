using System.Net;

namespace CatalogOrders.IntegrationTests;

/// <summary>Checks that the base works: container, scripts, API and helpers. The real tests come next.</summary>
[Collection(ApiCollection.Name)]
public class InfrastructureSmokeTests(ApiFixture api)
{
    [Fact]
    public async Task Health_AfterStartup_ReturnsOk()
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateProductAsync_WithStock_StockIsReadBackFromDatabase()
    {
        var product = await api.CreateProductAsync(stock: 7);

        var stock = await api.GetStockAsync(product.Id);

        Assert.Equal(7, stock);
    }
}
