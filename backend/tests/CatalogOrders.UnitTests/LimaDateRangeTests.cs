using CatalogOrders.Application.Orders;

namespace CatalogOrders.UnitTests;

public class LimaDateRangeTests
{
    [Fact]
    public void ToUtcRange_SingleDay_StartsAtFiveAmUtcAndEndsAtFiveAmNextDay()
    {
        // Arrange: Lima is UTC-5 all year, so its day 17 starts at 05:00 UTC (D21).
        var day = new DateOnly(2026, 12, 17);

        // Act
        var (from, to) = LimaDateRange.ToUtcRange(day, day);

        // Assert: From is inclusive and To is the exclusive start of the next day.
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 5, 0, 0, TimeSpan.Zero), from);
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 5, 0, 0, TimeSpan.Zero), to);
    }

    [Fact]
    public void ToUtcRange_MissingDays_LeavesThatSideOpen()
    {
        var (from, to) = LimaDateRange.ToUtcRange(null, null);

        Assert.Null(from);
        Assert.Null(to);
    }
}
