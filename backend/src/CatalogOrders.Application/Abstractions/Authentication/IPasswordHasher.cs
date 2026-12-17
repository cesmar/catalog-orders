namespace CatalogOrders.Application.Abstractions.Authentication;

public interface IPasswordHasher
{
    /// <summary>
    /// Checks the password against the hash. With a null hash (unknown user) it still does the same work and
    /// returns false, so the response time does not reveal which users exist.
    /// </summary>
    bool Verify(string password, string? hash);
}
