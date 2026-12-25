using MyERP.Domain.Common;

namespace MyERP.Domain.ValueObjects;

/// <summary>
/// Inclusive local calendar-day range for a report. Keeps the default span,
/// reversed-date handling and the maximum span in one place so every report
/// normalizes its dates identically.
/// </summary>
public sealed record ReportPeriod
{
    public const int DefaultDays = 30;
    public const int MaxDays = 366;

    private ReportPeriod(DateTime from, DateTime to)
    {
        From = from;
        To = to;
    }

    /// <summary>First local calendar day in the range (inclusive, date only).</summary>
    public DateTime From { get; }

    /// <summary>Last local calendar day in the range (inclusive, date only).</summary>
    public DateTime To { get; }

    public static ReportPeriod Normalize(DateTime? fromDate, DateTime? toDate, DateTime today)
    {
        fromDate = IsPlausibleQueryDate(fromDate) ? fromDate : null;
        toDate = IsPlausibleQueryDate(toDate) ? toDate : null;

        var end = (toDate ?? today).Date;
        var start = (fromDate ?? end.AddDays(-(DefaultDays - 1))).Date;

        if (start > end)
        {
            (start, end) = (end, start);
        }

        if ((end - start).TotalDays >= MaxDays)
        {
            start = end.AddDays(-(MaxDays - 1));
        }

        return new ReportPeriod(start, end);
    }

    private static bool IsPlausibleQueryDate(DateTime? value)
    {
        if (!value.HasValue)
        {
            return false;
        }

        var d = value.Value;
        return d >= ValidationLimits.EarliestDate && d <= ValidationLimits.LatestDate;
    }

    /// <summary>The first local day as UTC, for half-open UTC queries.</summary>
    public DateTime FromUtc => DateTime.SpecifyKind(From, DateTimeKind.Local).ToUniversalTime();

    /// <summary>The day after <see cref="To"/> as UTC, for half-open UTC queries.</summary>
    public DateTime ToUtc => DateTime.SpecifyKind(To.AddDays(1), DateTimeKind.Local).ToUniversalTime();

    /// <summary>The local end of the range, exclusive.</summary>
    public DateTime LocalEndExclusive => To.AddDays(1);

    /// <summary>Every calendar day in the range, inclusive.</summary>
    public IEnumerable<DateTime> Days()
    {
        for (var day = From; day <= To; day = day.AddDays(1))
        {
            yield return day;
        }
    }

    /// <summary>Converts a UTC timestamp to the viewer's local calendar day.</summary>
    public static DateTime ToLocalDate(DateTime utc)
        => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().Date;

    /// <summary>The viewer's local calendar days [from, to] as a UTC [start, end) range.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) UtcRange(DateTime from, DateTime to)
    {
        var fromUtc = DateTime.SpecifyKind(from.Date, DateTimeKind.Local).ToUniversalTime();
        var toUtc = DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
        return (fromUtc, toUtc);
    }
}
