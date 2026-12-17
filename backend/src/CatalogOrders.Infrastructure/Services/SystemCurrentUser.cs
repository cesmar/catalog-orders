using CatalogOrders.Application.Abstractions.Authentication;

namespace CatalogOrders.Infrastructure.Services;

/// <summary>Fixed user used until JWT authentication exists (block 2 replaces it).</summary>
public sealed class SystemCurrentUser : ICurrentUser
{
    public int? UserId => null;
    public string? UserName => "system";
    public bool IsAuthenticated => false;
}
