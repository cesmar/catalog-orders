using System.Reflection;
using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Domain.Entities;
using CatalogOrders.Infrastructure.Persistence.Errors;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();

    public async Task<Result<Unit>> SaveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
        catch (DbUpdateException exception)
        {
            var error = DbExceptionTranslator.Translate(exception);
            if (error is null)
                throw;

            DiscardFailedEntries(exception);
            return error;
        }
    }

    // After a failed save the tracked entries keep their pending state and would be retried on the next
    // save. Detach the ones that failed so the context stays usable.
    private void DiscardFailedEntries(DbUpdateException exception)
    {
        if (exception.Entries.Count == 0)
        {
            ChangeTracker.Clear();
            return;
        }

        foreach (var entry in exception.Entries)
            entry.State = EntityState.Detached;
    }

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
}
