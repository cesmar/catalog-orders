namespace CatalogOrders.Contracts.Orders;

/// <summary>Body of the 422 response: every rule the order breaks.</summary>
public sealed record ProcessOrderRejection(IReadOnlyList<OrderValidationError> Errors);

/// <param name="Code">One of <see cref="OrderValidationErrorCodes"/>.</param>
/// <param name="Message">Message in Spanish, ready to show to the user.</param>
/// <param name="ProductId">Product that caused the error, or null when it applies to the whole order.</param>
public sealed record OrderValidationError(string Code, string Message, int? ProductId);
