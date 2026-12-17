namespace CatalogOrders.Application.Abstractions.Authentication;

/// <summary>The signed-in user. Never throws: when there is no user every value is null/false.</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
}
