using CatalogOrders.Application.Abstractions.Authentication;
using CatalogOrders.Infrastructure.Persistence.Interceptors;
using CatalogOrders.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CatalogOrders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUser, SystemCurrentUser>();
        services.AddScoped<AuditableEntityInterceptor>();
        return services;
    }
}
