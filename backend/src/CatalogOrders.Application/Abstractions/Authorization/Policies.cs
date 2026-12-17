namespace CatalogOrders.Application.Abstractions.Authorization;

public static class Policies
{
    public const string CatalogWrite = "CatalogWrite";
    public const string OrderWrite = "OrderWrite";
    public const string OrderCancel = "OrderCancel";
}
