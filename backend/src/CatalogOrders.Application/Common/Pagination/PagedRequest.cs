namespace CatalogOrders.Application.Common.Pagination;

/// <summary>Paging parameters of a list request (D20).</summary>
public record PagedRequest
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
