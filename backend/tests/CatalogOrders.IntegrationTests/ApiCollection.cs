namespace CatalogOrders.IntegrationTests;

/// <summary>
/// All the test classes marked with [Collection("api")] share one <see cref="ApiFixture"/>:
/// the container and the API start once. They run one after another, never in parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
