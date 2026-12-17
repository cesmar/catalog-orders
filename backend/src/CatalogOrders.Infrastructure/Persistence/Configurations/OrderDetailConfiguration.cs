using CatalogOrders.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogOrders.Infrastructure.Persistence.Configurations;

internal sealed class OrderDetailConfiguration : IEntityTypeConfiguration<OrderDetail>
{
    public void Configure(EntityTypeBuilder<OrderDetail> builder)
    {
        builder.ToTable("OrderDetail", "Sale");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.ProductName).HasMaxLength(150).IsRequired();
        builder.Property(e => e.UnitPrice).HasPrecision(18, 2);
        builder.Property(e => e.Subtotal).HasPrecision(18, 2);

        builder.HasOne(e => e.Order)
            .WithMany(o => o.Details)
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(e => e.Product)
            .WithMany()
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
