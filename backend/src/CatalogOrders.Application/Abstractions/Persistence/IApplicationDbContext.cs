using CatalogOrders.Application.Abstractions.Results;
using Microsoft.EntityFrameworkCore.Infrastructure;
using CatalogOrders.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    DbSet<Role> Roles { get; }
    DbSet<AppUser> Users { get; }
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderDetail> OrderDetails { get; }

    DatabaseFacade Database { get; }

    /// <summary>
    /// Saves the changes. A known database failure (duplicate, constraint) is returned as an <see cref="Error"/>;
    /// anything else is thrown.
    /// </summary>
    Task<Result<Unit>> SaveAsync(CancellationToken cancellationToken = default);
}
