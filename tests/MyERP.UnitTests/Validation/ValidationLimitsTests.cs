using MyERP.Domain.Common;

namespace MyERP.UnitTests.Validation;

public class ValidationLimitsTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("12.34")]
    [InlineData("999999999.99")]
    public void IsValidMoney_AcceptsZeroAndTwoDecimalAmountsWithinRange(string raw)
    {
        Assert.True(ValidationLimits.IsValidMoney(decimal.Parse(raw, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("12.345")]
    [InlineData("1000000000")]
    public void IsValidMoney_RejectsNegativeTooPreciseOrTooLarge(string raw)
    {
        Assert.False(ValidationLimits.IsValidMoney(decimal.Parse(raw, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void HasAtMostDecimalPlaces_CountsFractionalDigits()
    {
        Assert.True(ValidationLimits.HasAtMostDecimalPlaces(12m, 2));
        Assert.True(ValidationLimits.HasAtMostDecimalPlaces(12.30m, 2));
        Assert.False(ValidationLimits.HasAtMostDecimalPlaces(12.345m, 2));
        Assert.True(ValidationLimits.HasAtMostDecimalPlaces(5m, 0));
        Assert.False(ValidationLimits.HasAtMostDecimalPlaces(5.5m, 0));
    }

    [Fact]
    public void IsSaneDate_AcceptsThe2000To2100Window()
    {
        Assert.True(ValidationLimits.IsSaneDate(new DateTime(2000, 1, 1)));
        Assert.True(ValidationLimits.IsSaneDate(new DateTime(2100, 12, 31, 23, 59, 59)));
        Assert.False(ValidationLimits.IsSaneDate(new DateTime(1999, 12, 31)));
        Assert.False(ValidationLimits.IsSaneDate(new DateTime(2101, 1, 1)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0917-123-4567")]
    [InlineData("+63 917 123 4567")]
    [InlineData("(02) 8123 4567")]
    [InlineData("0917.123.4567")]
    [InlineData("12345")]
    [InlineData("123456789012345")]
    public void IsValidContactPhone_AcceptsBlankAndCommonStyles(string? phone)
    {
        Assert.True(ValidationLimits.IsValidContactPhone(phone));
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("1234567890123456")]
    [InlineData("0917-CALL-NOW")]
    [InlineData("0917/123/4567")]
    [InlineData("+63+9171234567")]
    public void IsValidContactPhone_RejectsBadCharactersOrDigitCounts(string phone)
    {
        Assert.False(ValidationLimits.IsValidContactPhone(phone));
    }
}
