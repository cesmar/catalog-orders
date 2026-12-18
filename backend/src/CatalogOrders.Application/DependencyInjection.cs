using CatalogOrders.Application.Auth;
using CatalogOrders.Application.Categories;
using CatalogOrders.Application.Orders;
using CatalogOrders.Application.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CatalogOrders.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}
