using CatalogOrders.Application.Common.Pagination;

namespace CatalogOrders.Application.Products;

public sealed record ProductListItemDto(
    int Id,
    string Name,
    decimal Price,
    int Stock,
    int CategoryId,
    string CategoryName,
    bool IsActive);

public sealed record ProductDetailDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    int CategoryId,
    string CategoryName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset? UpdatedAt,
    string? UpdatedBy);

public sealed record ProductListRequest : PagedRequest
{
    public string? Name { get; init; }
    public int? CategoryId { get; init; }
    public bool? IsActive { get; init; }

    /// <summary>True returns only products with stock; false or absent does not filter.</summary>
    public bool? InStock { get; init; }
}

/// <summary>
/// Body to create or edit a product. The numbers are nullable so that a missing value is rejected
/// instead of being read as 0.
/// </summary>
public sealed record SaveProductRequest(
    string Name,
    string? Description,
    decimal? Price,
    int? Stock,
    int? CategoryId);
