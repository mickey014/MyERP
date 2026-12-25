using MyERP.Domain.Common;

namespace MyERP.Application.Validation;

/// <summary>
/// Query-string values arrive from the address bar, so they can be anything.
/// These turn "anything" into something safe to do arithmetic on, rather than
/// letting ?toDate=9999-12-31 or ?page=2147483647 overflow into a 500.
/// </summary>
public static class QueryGuard
{
    public const int MaxPage = 100_000;

    /// <summary>The date if it's a plausible one, otherwise null (as if it hadn't been supplied).</summary>
    public static DateTime? SaneDate(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        var d = value.Value;
        return d >= ValidationLimits.EarliestDate && d <= ValidationLimits.LatestDate ? d : null;
    }

    public static int Page(int page) => Math.Clamp(page, 1, MaxPage);
}
