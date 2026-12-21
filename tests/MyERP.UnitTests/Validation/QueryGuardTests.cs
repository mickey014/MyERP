using MyERP.Application.Validation;

namespace MyERP.UnitTests.Validation;

public class QueryGuardTests
{
    [Fact]
    public void SaneDate_KeepsPlausibleDatesAndDropsOutliers()
    {
        Assert.Null(QueryGuard.SaneDate(null));
        Assert.Equal(new DateTime(2026, 12, 20), QueryGuard.SaneDate(new DateTime(2026, 12, 20)));
        Assert.Equal(new DateTime(2000, 1, 1), QueryGuard.SaneDate(new DateTime(2000, 1, 1)));
        Assert.Equal(new DateTime(2100, 12, 31), QueryGuard.SaneDate(new DateTime(2100, 12, 31)));
        Assert.Null(QueryGuard.SaneDate(new DateTime(1999, 12, 31)));
        Assert.Null(QueryGuard.SaneDate(new DateTime(2101, 1, 1)));
    }

    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(42, 42)]
    [InlineData(100_000, 100_000)]
    [InlineData(100_001, 100_000)]
    [InlineData(int.MaxValue, 100_000)]
    public void Page_ClampsToASafeRange(int requested, int expected)
    {
        Assert.Equal(expected, QueryGuard.Page(requested));
    }
}
