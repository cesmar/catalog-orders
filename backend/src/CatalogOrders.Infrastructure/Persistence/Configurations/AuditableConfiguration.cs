using CatalogOrders.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogOrders.Infrastructure.Persistence.Configurations;

internal static class AuditableConfiguration
{
    /// <summary>
    /// Maps the audit columns. The database defaults (DF_*) are not mirrored here:
    /// the interceptor always assigns the values.
    /// </summary>
    public static void ConfigureAudit<T>(this EntityTypeBuilder<T> builder) where T : BaseAuditableEntity
    {
        builder.Property(e => e.CreatedAt).HasColumnType("datetimeoffset(7)");
        builder.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(e => e.UpdatedAt).HasColumnType("datetimeoffset(7)");
        builder.Property(e => e.UpdatedBy).HasMaxLength(100);
    }
}
