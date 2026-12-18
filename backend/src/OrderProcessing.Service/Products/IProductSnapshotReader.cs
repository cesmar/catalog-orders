namespace OrderProcessing.Service.Products;

public interface IProductSnapshotReader
{
    /// <summary>Reads the given products in one query. Ids that do not exist are absent from the result.</summary>
    Task<IReadOnlyDictionary<int, ProductSnapshot>> ReadAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);
}
