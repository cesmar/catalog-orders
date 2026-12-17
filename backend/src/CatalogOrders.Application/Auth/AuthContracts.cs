namespace CatalogOrders.Application.Auth;

public sealed record LoginRequest(string UserName, string Password);

public sealed record UserDto(string UserName, string FullName, string Role);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);
