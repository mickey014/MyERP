using MyERP.Domain.ValueObjects;

namespace MyERP.UnitTests.Domain;

public class ReportPeriodTests
{
    [Fact]
    public void Normalize_DefaultsToLastThirtyDaysInclusive()
    {
        var today = new DateTime(2026, 12, 18);

        var period = ReportPeriod.Normalize(null, null, today);

        Assert.Equal(new DateTime(2026, 11, 19), period.From);
        Assert.Equal(today, period.To);
        Assert.Equal(30, period.Days().Count());
    }

    [Fact]
    public void Normalize_NullFromWithExplicitTo_EndsAtThatDay()
    {
        var period = ReportPeriod.Normalize(null, new DateTime(2026, 2, 10), new DateTime(2026, 12, 18));

        Assert.Equal(new DateTime(2026, 1, 12), period.From);
        Assert.Equal(new DateTime(2026, 2, 10), period.To);
    }

    [Fact]
    public void Normalize_ExplicitDates_KeepCalendarDaysAndIgnoreTime()
    {
        var period = ReportPeriod.Normalize(
            new DateTime(2026, 1, 5, 13, 30, 0),
            new DateTime(2026, 1, 10, 23, 59, 0),
            new DateTime(2026, 12, 18));

        Assert.Equal(new DateTime(2026, 1, 5), period.From);
        Assert.Equal(new DateTime(2026, 1, 10), period.To);
        Assert.Equal(6, period.Days().Count());
    }

    [Fact]
    public void Normalize_ReversedDates_AreSwapped()
    {
        var period = ReportPeriod.Normalize(
            new DateTime(2026, 1, 10),
            new DateTime(2026, 1, 5),
            new DateTime(2026, 12, 18));

        Assert.Equal(new DateTime(2026, 1, 5), period.From);
        Assert.Equal(new DateTime(2026, 1, 10), period.To);
    }

    [Fact]
    public void Normalize_RangeLongerThan366Days_IsCappedFromTheEnd()
    {
        var period = ReportPeriod.Normalize(
            new DateTime(2020, 1, 1),
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 1));

        Assert.Equal(new DateTime(2025, 1, 1), period.From);
        Assert.Equal(new DateTime(2026, 1, 1), period.To);
        Assert.Equal(ReportPeriod.MaxDays, period.Days().Count());
    }

    [Fact]
    public void Normalize_Exactly366Days_IsNotShortened()
    {
        var period = ReportPeriod.Normalize(
            new DateTime(2025, 1, 1),
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 1));

        Assert.Equal(new DateTime(2025, 1, 1), period.From);
        Assert.Equal(366, period.Days().Count());
    }

    [Fact]
    public void Days_IncludesEmptyDaysInOrder()
    {
        var period = ReportPeriod.Normalize(
            new DateTime(2026, 3, 1),
            new DateTime(2026, 3, 4),
            new DateTime(2026, 3, 4));

        Assert.Equal(
            [
                new DateTime(2026, 3, 1),
                new DateTime(2026, 3, 2),
                new DateTime(2026, 3, 3),
                new DateTime(2026, 3, 4)
            ],
            period.Days());
    }

    [Fact]
    public void UtcRange_ConvertsLocalCalendarDaysToHalfOpenUtcRange()
    {
        var from = new DateTime(2026, 6, 10);
        var to = new DateTime(2026, 6, 12);
        var period = ReportPeriod.Normalize(from, to, to);
        var expectedFrom = DateTime.SpecifyKind(from, DateTimeKind.Local).ToUniversalTime();
        var expectedTo = DateTime.SpecifyKind(to.AddDays(1), DateTimeKind.Local).ToUniversalTime();

        Assert.Equal(expectedFrom, period.FromUtc);
        Assert.Equal(expectedTo, period.ToUtc);
        Assert.Equal(to.AddDays(1), period.LocalEndExclusive);

        var (rangeFrom, rangeTo) = ReportPeriod.UtcRange(from, to);

        Assert.Equal(expectedFrom, rangeFrom);
        Assert.Equal(expectedTo, rangeTo);
    }

    [Fact]
    public void ToLocalDate_ReturnsLocalCalendarDayOfUtcTimestamp()
    {
        var local = new DateTime(2026, 5, 4, 23, 30, 0, DateTimeKind.Local);
        var utc = local.ToUniversalTime();

        Assert.Equal(local.Date, ReportPeriod.ToLocalDate(utc));
    }

    [Fact]
    public void Normalize_OutOfRangeFromDate_IsTreatedAsMissing()
    {
        var today = new DateTime(2026, 12, 18);

        var period = ReportPeriod.Normalize(new DateTime(1999, 12, 31), null, today);

        Assert.Equal(new DateTime(2026, 11, 19), period.From);
        Assert.Equal(today, period.To);
    }

    [Fact]
    public void Normalize_OutOfRangeToDate_IsTreatedAsMissing()
    {
        var today = new DateTime(2026, 12, 18);

        var period = ReportPeriod.Normalize(null, new DateTime(2101, 1, 1), today);

        Assert.Equal(new DateTime(2026, 11, 19), period.From);
        Assert.Equal(today, period.To);
    }

    [Fact]
    public void Normalize_BothOutOfRange_DefaultsToLastThirtyDays()
    {
        var today = new DateTime(2026, 12, 18);

        var period = ReportPeriod.Normalize(
            new DateTime(1999, 12, 31),
            new DateTime(2101, 1, 1),
            today);

        Assert.Equal(new DateTime(2026, 11, 19), period.From);
        Assert.Equal(today, period.To);
        Assert.Equal(30, period.Days().Count());
    }
}
