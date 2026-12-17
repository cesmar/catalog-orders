using CatalogOrders.Domain.Common;

namespace CatalogOrders.Domain.Entities;

public class Category : BaseAuditableEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = [];
}
