using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Results;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CatalogOrders.Api.Validation;

/// <summary>
/// Validates every action argument that has an <see cref="IValidator{T}"/> registered.
/// On failure it short-circuits with a 400 ProblemDetails with camelCase field keys.
/// </summary>
public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var failures = new List<ValidationFailure>();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
                continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
                continue;

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument),
                context.HttpContext.RequestAborted);

            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            await next();
            return;
        }

        context.Result = ResultExtensions.ToProblem(Error.Validation(ToFields(failures)));
    }

    public static Dictionary<string, string[]> ToFields(IEnumerable<ValidationFailure> failures) =>
        failures
            .GroupBy(failure => FieldPath.ToCamelCase(failure.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());
}
