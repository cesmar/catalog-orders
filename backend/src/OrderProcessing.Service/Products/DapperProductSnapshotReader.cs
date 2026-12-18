using Dapper;
using Microsoft.Data.SqlClient;

namespace OrderProcessing.Service.Products;

public sealed class DapperProductSnapshotReader(string connectionString) : IProductSnapshotReader
{
    private const string Sql =
        "SELECT Id, Name, Price, Stock, IsActive FROM [Cat].[Product] WHERE Id IN @Ids";

    public async Task<IReadOnlyDictionary<int, ProductSnapshot>> ReadAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);

        // Dapper expands @Ids into a parameter list.
        var command = new CommandDefinition(Sql, new { Ids = productIds }, cancellationToken: cancellationToken);
        var products = await connection.QueryAsync<ProductSnapshot>(command);

        return products.ToDictionary(p => p.Id);
    }
}
