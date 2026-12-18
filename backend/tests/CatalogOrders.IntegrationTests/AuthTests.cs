using System.Net;
using System.Net.Http.Json;
using CatalogOrders.Application.Auth;

namespace CatalogOrders.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFixture api)
{
    [Fact]
    public async Task Login_ValidCredentials_Returns200WithToken()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(TestApi.AdminUser, TestApi.AdminPassword));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrWhiteSpace(login!.AccessToken));
        Assert.Equal("Admin", login.User.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        using var client = api.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(TestApi.AdminUser, "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
