using CatalogOrders.Domain.Common;

namespace CatalogOrders.Domain.Entities;

public class AppUser : BaseAuditableEntity
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;

    public Role Role { get; set; } = null!;
}
