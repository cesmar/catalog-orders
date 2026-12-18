using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Application.Common.Pagination;

public static class QueryableExtensions
{
    /// <summary>Counts and pages a query that is already ordered.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        // long: a very large page number must not overflow into a negative offset.
        var offset = (long)(request.Page - 1) * request.PageSize;

        IReadOnlyList<T> items = offset < totalCount
            ? await query.Skip((int)offset).Take(request.PageSize).ToListAsync(cancellationToken)
            : [];

        return new PagedResult<T>(items, request.Page, request.PageSize, totalCount);
    }
}
