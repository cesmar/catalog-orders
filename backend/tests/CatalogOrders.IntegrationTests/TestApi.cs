using System.Net.Http.Headers;
using System.Text.Json;
using System.Net.Http.Json;
using CatalogOrders.Application.Auth;
using CatalogOrders.Application.Categories;
using CatalogOrders.Application.Products;
using Microsoft.Data.SqlClient;

namespace CatalogOrders.IntegrationTests;

/// <summary>Helpers that every integration test uses to prepare data and to read the result.</summary>
public static class TestApi
{
    // Test users of db/init/05_seed_users.sql (S8). They are sample data, not secrets.
    public const string AdminUser = "admin";
    public const string AdminPassword = "Admin123!";
    public const string OperatorUser = "operador";
    public const string OperatorPassword = "Operador123!";

    /// <summary>A client with the token of that user already set.</summary>
    public static async Task<HttpClient> LoginAsync(this ApiFixture api, string userName, string password)
    {
        var client = api.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password));
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    public static Task<HttpClient> LoginAsAdminAsync(this ApiFixture api) =>
        api.LoginAsync(AdminUser, AdminPassword);

    public static Task<HttpClient> LoginAsOperatorAsync(this ApiFixture api) =>
        api.LoginAsync(OperatorUser, OperatorPassword);

    /// <summary>
    /// Creates a category and a product in it, through the API as admin. The names are unique,
    /// so the tests do not need to clean up and cannot affect each other (D22).
    /// </summary>
    public static async Task<ProductDetailDto> CreateProductAsync(this ApiFixture api, int stock, decimal price = 10m)
    {
        using var admin = await api.LoginAsAdminAsync();
        var unique = Guid.NewGuid().ToString("N");

        var categoryResponse = await admin.PostAsJsonAsync("/api/categories", new SaveCategoryRequest($"IT-cat-{unique}"));
        categoryResponse.EnsureSuccessStatusCode();
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();

        var productResponse = await admin.PostAsJsonAsync(
            "/api/products",
            new SaveProductRequest($"IT-{unique}", null, price, stock, category!.Id));
        productResponse.EnsureSuccessStatusCode();

        return (await productResponse.Content.ReadFromJsonAsync<ProductDetailDto>())!;
    }

    /// <summary>Reads the stock straight from the database, not from the API.</summary>
    public static async Task<int> GetStockAsync(this ApiFixture api, int productId)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand("SELECT [Stock] FROM [Cat].[Product] WHERE [Id] = @id", connection);
        command.Parameters.AddWithValue("@id", productId);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>How many order lines exist for that product: 0 means that no order was saved with it.</summary>
    public static async Task<int> CountOrderLinesAsync(this ApiFixture api, int productId)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            "SELECT COUNT(*) FROM [Sale].[OrderDetail] WHERE [ProductId] = @id", connection);
        command.Parameters.AddWithValue("@id", productId);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>The body of an error response (ProblemDetails) as JSON, to read its "code" and "errors".</summary>
    public static async Task<JsonElement> ReadProblemAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>())!;
}
