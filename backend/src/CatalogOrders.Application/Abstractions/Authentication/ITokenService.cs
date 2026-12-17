using CatalogOrders.Domain.Entities;

namespace CatalogOrders.Application.Abstractions.Authentication;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateToken(AppUser user, string roleName);
}
