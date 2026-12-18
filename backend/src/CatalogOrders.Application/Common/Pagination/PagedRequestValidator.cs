using FluentValidation;

namespace CatalogOrders.Application.Common.Pagination;

/// <summary>Common paging rules. List validators add them with <c>Include</c>.</summary>
internal sealed class PagedRequestValidator : AbstractValidator<PagedRequest>
{
    public PagedRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PagedRequest.MaxPageSize)
            .WithMessage($"El tamaño de página debe estar entre 1 y {PagedRequest.MaxPageSize}.");
    }
}
