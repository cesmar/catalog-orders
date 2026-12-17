using CatalogOrders.Application.Abstractions.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace CatalogOrders.Api.Authorization;

/// <summary>The permission matrix (section 3 of the decisions document) lives here.</summary>
public static class AuthorizationPolicyExtensions
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            // Everything requires a signed-in user unless marked with AllowAnonymous.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.CatalogWrite, policy => policy.RequireRole(Roles.Admin))
            .AddPolicy(Policies.OrderWrite, policy => policy.RequireRole(Roles.Admin, Roles.Operator))
            .AddPolicy(Policies.OrderCancel, policy => policy.RequireRole(Roles.Admin));

        return services;
    }
}
