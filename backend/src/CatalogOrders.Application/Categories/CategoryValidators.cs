using CatalogOrders.Application.Common.Pagination;
using FluentValidation;

namespace CatalogOrders.Application.Categories;

internal sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    // Same length as Cat.Category.Name.
    private const int NameMaxLength = 100;

    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .Must(name => name == name.Trim()).WithMessage("El nombre no puede empezar ni terminar con espacios.")
            .MaximumLength(NameMaxLength).WithMessage($"El nombre no puede superar {NameMaxLength} caracteres.");
    }
}

internal sealed class CategoryListRequestValidator : AbstractValidator<CategoryListRequest>
{
    public CategoryListRequestValidator() => Include(new PagedRequestValidator());
}
