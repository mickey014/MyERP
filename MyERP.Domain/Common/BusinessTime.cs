namespace MyERP.Domain.Common;

/// <summary>
/// The one place that knows what "today" and "now" mean for the business (roadmap T5).
///
/// THE RULE
///  - Moments in time (SaleDate, PaidAt, ReturnDate, CreatedAt, UpdatedAt, audit times...) are
///    stored in UTC. Nothing here changes that, and no data needs converting.
///  - "Calendar" values the user types as a date (follow-up DueDate, opportunity ExpectedCloseDate)
///    and the activity date/time typed on the form are stored as the business-local value that
///    was entered, and are compared against <see cref="Today"/> / <see cref="Now"/>.
///  - Whenever the app needs to know what day it is, where a day starts and ends, or how to show a
///    stored UTC moment to a person, it asks this class — never DateTime.Today / DateTime.Now /
///    DateTime.UtcNow.Date and never the web server's own time zone. Without that, "today's sales"
///    shifted by hours depending on where the server happened to be hosted.
///
/// The zone defaults to Asia/Manila (UTC+8, no daylight saving) and can be changed with
/// "Application:TimeZoneId" in appsettings (an IANA id such as "Asia/Manila", or a Windows id such as
/// "Singapore Standard Time"). It is set once at start-up by <see cref="Configure"/>.
/// </summary>
public static class BusinessTime
{
    public const string DefaultTimeZoneId = "Asia/Manila";

    private static TimeZoneInfo _zone = Resolve(DefaultTimeZoneId);

    /// <summary>The business time zone currently in use.</summary>
    public static TimeZoneInfo Zone => _zone;

    /// <summary>
    /// Called once at start-up with the configured id (null or blank means the default). An id
    /// that can't be found stops the app at start-up rather than quietly shifting every date.
    /// </summary>
    public static void Configure(string? timeZoneId)
    {
        _zone = Resolve(string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId.Trim());
    }

    /// <summary>The current date and time on the business's clock.</summary>
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zone);

    /// <summary>The current calendar date on the business's clock (time of day is 00:00).</summary>
    public static DateTime Today => Now.Date;

    /// <summary>Shows a stored UTC moment on the business's clock.</summary>
    public static DateTime ToLocal(DateTime utc)
    {
        // Stored values come back from SQL Server with Kind = Unspecified; they are UTC.
        var asUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(asUtc, _zone);
    }

    /// <summary>The business-local calendar date of a stored UTC moment.</summary>
    public static DateTime ToLocalDate(DateTime utc) => ToLocal(utc).Date;

    /// <summary>Turns a business-local date/time into the UTC moment it corresponds to.</summary>
    public static DateTime ToUtc(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (_zone.IsInvalidTime(unspecified))
        {
            // A wall-clock time skipped by a daylight-saving jump; use the hour after it.
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, _zone);
    }

    /// <summary>
    /// The UTC range [start, end) covering the business-local calendar days fromDate..toDate,
    /// both days included. Use it to filter UTC-stored columns by "these days".
    /// </summary>
    public static (DateTime StartUtc, DateTime EndUtc) UtcRangeForDays(DateTime fromDate, DateTime toDate)
    {
        return (ToUtc(fromDate.Date), ToUtc(toDate.Date.AddDays(1)));
    }

    /// <summary>The UTC range [start, end) of the business's current calendar day.</summary>
    public static (DateTime StartUtc, DateTime EndUtc) TodayUtcRange()
    {
        var today = Today;
        return UtcRangeForDays(today, today);
    }

    private static TimeZoneInfo Resolve(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // A host without IANA zone data (some Windows setups) knows Manila as part of
            // "Singapore Standard Time" (also UTC+8, no daylight saving).
            if (string.Equals(id, DefaultTimeZoneId, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time");
                }
                catch (Exception inner) when (inner is TimeZoneNotFoundException or InvalidTimeZoneException)
                {
                    return TimeZoneInfo.CreateCustomTimeZone(DefaultTimeZoneId, TimeSpan.FromHours(8), "Philippine Time", "Philippine Time");
                }
            }

            throw new InvalidOperationException(
                $"The time zone '{id}' set in Application:TimeZoneId was not found on this server. " +
                "Use a valid IANA id (e.g. \"Asia/Manila\") or Windows id (e.g. \"Singapore Standard Time\").", ex);
        }
    }
}

/// <summary>Lets views write <c>sale.SaleDate.ToBusinessTime()</c> for a stored UTC moment.</summary>
public static class BusinessTimeExtensions
{
    public static DateTime ToBusinessTime(this DateTime utc) => BusinessTime.ToLocal(utc);

    public static DateTime? ToBusinessTime(this DateTime? utc) => utc.HasValue ? BusinessTime.ToLocal(utc.Value) : null;
}
