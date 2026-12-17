using CatalogOrders.Domain.Common;
using CatalogOrders.Domain.Enums;

namespace CatalogOrders.Domain.Entities;

public class Order : BaseAuditableEntity
{
    public int Id { get; set; }
    public DateTimeOffset OrderDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Registered;
    public decimal Total { get; set; }

    public ICollection<OrderDetail> Details { get; set; } = [];
}
