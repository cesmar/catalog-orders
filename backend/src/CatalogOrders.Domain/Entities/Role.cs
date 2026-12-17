namespace CatalogOrders.Domain.Entities;

public class Role
{
    public const int AdminId = 1;
    public const int OperatorId = 2;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
