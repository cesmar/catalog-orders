using CatalogOrders.Application.Common.Pagination;
using FluentValidation;

namespace CatalogOrders.Application.Products;

internal sealed class SaveProductRequestValidator : AbstractValidator<SaveProductRequest>
{
    // Same lengths and precision as Cat.Product.
    private const int NameMaxLength = 150;
    private const int DescriptionMaxLength = 500;
    private const int PricePrecision = 18;
    private const int PriceScale = 2;

    public SaveProductRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .Must(name => name == name.Trim()).WithMessage("El nombre no puede empezar ni terminar con espacios.")
            .MaximumLength(NameMaxLength).WithMessage($"El nombre no puede superar {NameMaxLength} caracteres.");

        RuleFor(x => x.Description)
            .MaximumLength(DescriptionMaxLength)
            .WithMessage($"La descripción no puede superar {DescriptionMaxLength} caracteres.");

        RuleFor(x => x.Price)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El precio es obligatorio.")
            .GreaterThan(0).WithMessage("El precio debe ser mayor a 0.")
            .PrecisionScale(PricePrecision, PriceScale, ignoreTrailingZeros: true)
            .WithMessage("El precio admite como máximo 2 decimales y 16 dígitos enteros.");

        RuleFor(x => x.Stock)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El stock es obligatorio.")
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.");

        RuleFor(x => x.CategoryId)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("La categoría es obligatoria.")
            .GreaterThan(0).WithMessage("La categoría es obligatoria.");
    }
}

internal sealed class ProductListRequestValidator : AbstractValidator<ProductListRequest>
{
    public ProductListRequestValidator() => Include(new PagedRequestValidator());
}
