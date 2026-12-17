using CatalogOrders.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogOrders.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Order", "Sale");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.OrderDate).HasColumnType("datetimeoffset(7)");
        builder.Property(e => e.Status).HasColumnType("tinyint");
        builder.Property(e => e.Total).HasPrecision(18, 2);

        builder.ConfigureAudit();
    }
}
