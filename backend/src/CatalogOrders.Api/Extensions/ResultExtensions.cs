using CatalogOrders.Application.Abstractions.Results;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Extensions;

public static class ResultExtensions
{
    /// <summary>200 with the value, or the mapped error.</summary>
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : ToProblem(result.Error!);

    /// <summary>201 with a Location header, or the mapped error.</summary>
    public static IActionResult ToCreatedResult<T>(
        this ControllerBase controller,
        Result<T> result,
        Func<T, string> location) =>
        result.IsSuccess ? controller.Created(location(result.Value!), result.Value) : ToProblem(result.Error!);

    /// <summary>204, or the mapped error.</summary>
    public static IActionResult ToNoContentResult<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.NoContent() : ToProblem(result.Error!);

    /// <summary>Maps an <see cref="Error"/> to a ProblemDetails response (RFC 9457).</summary>
    public static ObjectResult ToProblem(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        ProblemDetails problem = error.Type == ErrorType.Validation
            ? new ValidationProblemDetails(
                error.Fields?.ToDictionary(field => field.Key, field => field.Value)
                ?? new Dictionary<string, string[]>())
            {
                Status = status,
                Title = error.Message
            }
            : new ProblemDetails
            {
                Status = status,
                Title = error.Message
            };

        problem.Extensions["code"] = error.Code;

        // Detail per field or product (for example items[productId=5]) in errors that are not validation.
        if (error.Type != ErrorType.Validation && error.Fields is { Count: > 0 })
            problem.Extensions["errors"] = error.Fields;

        return new ObjectResult(problem) { StatusCode = status };
    }
}
