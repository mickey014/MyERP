using MyERP.Domain.Common;

namespace MyERP.UnitTests.Common;

/// <summary>
/// Roadmap T5: one definition of "today" for the whole app. These use the default zone
/// (Asia/Manila, UTC+8, no daylight saving) and never change it, because that is a
/// process-wide setting other tests run against.
/// </summary>
public class BusinessTimeTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0)
        => new(y, m, d, h, min, 0, DateTimeKind.Unspecified); // how SQL Server hands back datetime2

    [Fact]
    public void A_stored_UTC_moment_is_shown_eight_hours_ahead()
    {
        var shown = BusinessTime.ToLocal(Utc(2026, 11, 9, 16, 30));

        Assert.Equal(new DateTime(2026, 11, 10, 0, 30, 0), shown);
    }

    [Fact]
    public void A_sale_late_in_the_UTC_day_belongs_to_the_next_business_day()
    {
        // 17:00 UTC is 01:00 the next morning in Manila: "today's sales" must count it on that day.
        Assert.Equal(new DateTime(2026, 11, 10), BusinessTime.ToLocalDate(Utc(2026, 11, 9, 17, 0)));
        Assert.Equal(new DateTime(2026, 11, 9), BusinessTime.ToLocalDate(Utc(2026, 11, 9, 15, 59)));
    }

    [Fact]
    public void A_business_day_runs_from_16_00_UTC_to_16_00_UTC()
    {
        var (start, end) = BusinessTime.UtcRangeForDays(new DateTime(2026, 11, 9), new DateTime(2026, 11, 9));

        Assert.Equal(Utc(2026, 11, 8, 16, 0), start);
        Assert.Equal(Utc(2026, 11, 9, 16, 0), end);
    }

    [Fact]
    public void A_range_of_days_includes_both_end_days()
    {
        var (start, end) = BusinessTime.UtcRangeForDays(new DateTime(2026, 11, 1), new DateTime(2026, 11, 3, 13, 45, 0));

        Assert.Equal(Utc(2026, 10, 31, 16, 0), start);
        Assert.Equal(Utc(2026, 11, 3, 16, 0), end); // end of the 3rd, time of day ignored
    }

    [Fact]
    public void Todays_range_is_exactly_24_hours_and_contains_now()
    {
        var (start, end) = BusinessTime.TodayUtcRange();

        Assert.Equal(TimeSpan.FromHours(24), end - start);
        Assert.InRange(DateTime.UtcNow, start, end);
    }

    [Fact]
    public void Converting_to_local_and_back_gives_the_same_moment()
    {
        var original = Utc(2026, 11, 9, 3, 15);

        var roundTrip = BusinessTime.ToUtc(BusinessTime.ToLocal(original));

        Assert.Equal(original, roundTrip);
    }

    [Fact]
    public void Today_is_the_date_part_of_Now()
    {
        var now = BusinessTime.Now;

        Assert.Equal(TimeSpan.Zero, BusinessTime.Today.TimeOfDay);
        Assert.True(BusinessTime.Today <= BusinessTime.Now);
        Assert.Equal(now.Date, BusinessTime.Today);
    }

    [Fact]
    public void The_extension_matches_BusinessTime_ToLocal_and_passes_null_through()
    {
        var utc = Utc(2026, 11, 9, 1, 0);

        Assert.Equal(BusinessTime.ToLocal(utc), utc.ToBusinessTime());
        DateTime? none = null;
        Assert.Null(none.ToBusinessTime());
        DateTime? some = utc;
        Assert.Equal(new DateTime(2026, 11, 9, 9, 0, 0), some.ToBusinessTime());
    }

    [Fact]
    public void Default_zone_is_Asia_Manila()
    {
        Assert.Equal(
            TimeZoneInfo.FindSystemTimeZoneById(BusinessTime.DefaultTimeZoneId),
            BusinessTime.Zone);
    }

    [Fact]
    public void Configure_With_Unknown_Zone_Throws()
    {
        var before = BusinessTime.Zone;

        Assert.Throws<InvalidOperationException>(
            () => BusinessTime.Configure("Not/A_Real_Zone"));

        Assert.Equal(before, BusinessTime.Zone);
    }
}
