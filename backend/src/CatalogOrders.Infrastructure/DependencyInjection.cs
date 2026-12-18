using CatalogOrders.Application.Abstractions.Authentication;
using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Orders;
using CatalogOrders.Infrastructure.Authentication;
using CatalogOrders.Infrastructure.OrderProcessing;
using CatalogOrders.Infrastructure.Persistence;
using CatalogOrders.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CatalogOrders.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "CatalogDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'. " +
                "Configúrala con user-secrets o con la variable de entorno ConnectionStrings__CatalogDb.");

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddDbContext<ApplicationDbContext>((provider, options) => options
            .UseSqlServer(connectionString)
            .AddInterceptors(provider.GetRequiredService<AuditableEntityInterceptor>()));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        AddOrderProcessingClient(services);

        return services;
    }

    private static void AddOrderProcessingClient(IServiceCollection services)
    {
        // The API does not start without the URL and the key of the internal service.
        services.AddOptions<OrderServiceOptions>()
            .BindConfiguration(OrderServiceOptions.SectionName)
            .Validate(OrderServiceOptions.IsValid, OrderServiceOptions.InvalidMessage)
            .ValidateOnStart();

        services.AddTransient<OrderServiceHandler>();

        services
            .AddHttpClient<IOrderProcessingClient, OrderProcessingClient>((provider, client) =>
                client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<OrderServiceOptions>>().Value.BaseUrl))
            .AddHttpMessageHandler<OrderServiceHandler>()
            // Retrying the POST is safe: processing an order has no side effects (D5).
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                options.Retry.MaxRetryAttempts = 2;
            });
    }
}
