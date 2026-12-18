using FluentValidation;

namespace CatalogOrders.Application.Orders;

/// <summary>
/// Quick shape check for the form. The internal service owns the rules and validates the order again.
/// </summary>
internal sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    private const int MaxItems = 50;

    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La orden debe tener al menos un producto.")
            .Must(items => items.Count <= MaxItems).WithMessage($"La orden no puede tener más de {MaxItems} productos.")
            .Must(items => items.Select(i => i.ProductId).Distinct().Count() == items.Count)
            .WithMessage("No repitas productos: ajusta la cantidad en una sola línea.");

        RuleForEach(x => x.Items).SetValidator(new OrderItemRequestValidator());
    }
}

internal sealed class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
{
    private const int MaxQuantity = 10_000;

    public OrderItemRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("El producto es obligatorio.");

        RuleFor(x => x.Quantity)
            .InclusiveBetween(1, MaxQuantity).WithMessage($"La cantidad debe estar entre 1 y {MaxQuantity}.");
    }
}
