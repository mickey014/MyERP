using MyERP.Application.Validation;

namespace MyERP.UnitTests.Validation;

public class ValidationAttributesTests
{
    [Fact]
    public void MaxDecimalPlaces_AllowsNullAndValidPrecision_RejectsExtraDigits()
    {
        var attribute = new MaxDecimalPlacesAttribute(2);

        Assert.True(attribute.IsValid(null));
        Assert.True(attribute.IsValid(12.34m));
        Assert.False(attribute.IsValid(12.345m));
        Assert.Equal("Use at most 2 decimal places.", attribute.FormatErrorMessage("Amount"));
    }

    [Fact]
    public void SaneDate_AllowsNullAndPlausibleDates_RejectsOutliers()
    {
        var attribute = new SaneDateAttribute();

        Assert.True(attribute.IsValid(null));
        Assert.True(attribute.IsValid(new DateTime(2027, 1, 15)));
        Assert.False(attribute.IsValid(new DateTime(1999, 12, 31)));
        Assert.False(attribute.IsValid(new DateTime(2101, 1, 1)));
    }

    [Fact]
    public void ContactPhone_AllowsNullAndValidNumbers_RejectsInvalidText()
    {
        var attribute = new ContactPhoneAttribute();

        Assert.True(attribute.IsValid(null));
        Assert.True(attribute.IsValid("+63 917 123 4567"));
        Assert.False(attribute.IsValid("not a phone"));
    }
}
