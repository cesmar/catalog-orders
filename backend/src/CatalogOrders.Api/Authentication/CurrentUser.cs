using System.Globalization;
using System.Security.Claims;
using CatalogOrders.Application.Abstractions.Authentication;

namespace CatalogOrders.Api.Authentication;

/// <summary>Reads the signed-in user from the JWT claims of the current request.</summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private const string SystemUserName = "system";

    private ClaimsPrincipal? Principal =>
        httpContextAccessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

    public int? UserId =>
        int.TryParse(Principal?.FindFirstValue("sub"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    public string? UserName => Principal?.FindFirstValue("unique_name") ?? SystemUserName;

    public bool IsAuthenticated => Principal is not null;
}
