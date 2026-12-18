using CatalogOrders.Application.Common.Pagination;

namespace CatalogOrders.Application.Categories;

public sealed record CategoryDto(int Id, string Name, bool IsActive, int ActiveProductCount);

public sealed record CategoryListRequest : PagedRequest
{
    public string? Name { get; init; }
    public bool? IsActive { get; init; }
}

/// <summary>Body to create or edit a category.</summary>
public sealed record SaveCategoryRequest(string Name);
