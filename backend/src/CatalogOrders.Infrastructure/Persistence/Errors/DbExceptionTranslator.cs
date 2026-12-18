using System.Text.RegularExpressions;
using CatalogOrders.Application.Abstractions.Results;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Infrastructure.Persistence.Errors;

internal static partial class DbExceptionTranslator
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ConstraintViolation = 547;

    // Index names are read from the message with a pattern that does not depend on the message language.
    [GeneratedRegex(@"\b(?:UX|UQ)_\w+")]
    private static partial Regex IndexNameRegex();

    /// <summary>Returns the matching <see cref="Error"/>, or null when the exception is not a known database failure.</summary>
    public static Error? Translate(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException sqlException)
            return null;

        foreach (SqlError sqlError in sqlException.Errors)
        {
            var error = Map(sqlError);
            if (error is not null)
                return error;
        }

        return null;
    }

    private static Error? Map(SqlError sqlError) =>
        sqlError.Number switch
        {
            UniqueIndexViolation or UniqueConstraintViolation => MapDuplicate(sqlError.Message),
            ConstraintViolation => Error.Conflict(DbErrorMessages.ConstraintCode, DbErrorMessages.ConstraintMessage),
            _ => null
        };

    private static Error MapDuplicate(string message)
    {
        var match = IndexNameRegex().Match(message);

        if (match.Success && DbErrorMessages.UniqueIndexes.TryGetValue(match.Value, out var field))
        {
            var fields = new Dictionary<string, string[]> { [field.Field] = [field.Message] };
            return Error.Validation(fields);
        }

        if (match.Success && DbErrorMessages.UniqueConflicts.TryGetValue(match.Value, out var conflict))
            return Error.Conflict(conflict.Code, conflict.Message);

        return Error.Conflict(DbErrorMessages.DuplicateCode, DbErrorMessages.DuplicateMessage);
    }
}
