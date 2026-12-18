namespace CatalogOrders.Application.Orders;

/// <summary>
/// Converts the days a user picks (Lima time) to a UTC range for filtering orders (D21).
/// </summary>
public static class LimaDateRange
{
    private const string LimaZoneId = "America/Lima";

    // Lima has no daylight saving time, so a fixed offset is the same as the zone.
    private static readonly TimeSpan LimaOffset = TimeSpan.FromHours(-5);

    // Resolved once. A Docker image without tzdata, or invariant globalization, may not find it.
    private static readonly TimeZoneInfo? LimaZone = FindLimaZone();

    /// <summary>From is inclusive and To is exclusive. A missing day leaves that side open.</summary>
    public static (DateTimeOffset? From, DateTimeOffset? To) ToUtcRange(DateOnly? dateFrom, DateOnly? dateTo) =>
        (dateFrom is null ? null : StartOfDayUtc(dateFrom.Value),
         dateTo is null ? null : StartOfDayUtc(dateTo.Value.AddDays(1)));

    private static DateTimeOffset StartOfDayUtc(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);

        var offset = LimaZone?.GetUtcOffset(local) ?? LimaOffset;

        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    private static TimeZoneInfo? FindLimaZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(LimaZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }
}
