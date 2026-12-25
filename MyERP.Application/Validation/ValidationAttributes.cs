using System.ComponentModel.DataAnnotations;
using System.Globalization;
using MyERP.Domain.Common;

namespace MyERP.Application.Validation;

/// <summary>Money-style numbers: reject 12.345 up front instead of letting the database quietly round it.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class MaxDecimalPlacesAttribute : ValidationAttribute
{
    public int Places { get; }

    public MaxDecimalPlacesAttribute(int places) : base("Use at most {0} decimal places.")
    {
        Places = places;
    }

    public override string FormatErrorMessage(string name)
        => string.Format(CultureInfo.CurrentCulture, ErrorMessageString, Places);

    public override bool IsValid(object? value)
    {
        return value switch
        {
            null => true, // [Required] decides whether empty is allowed
            decimal d => ValidationLimits.HasAtMostDecimalPlaces(d, Places),
            _ => true
        };
    }
}

/// <summary>
/// A date a person could plausibly mean (2000-2100). Without it, a typo like
/// year 0202 or 9999 is saved happily and then breaks date maths later.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SaneDateAttribute : ValidationAttribute
{
    public SaneDateAttribute() : base("Enter a date between the years 2000 and 2100.")
    {
    }

    public override bool IsValid(object? value)
    {
        return value switch
        {
            null => true,
            DateTime d => ValidationLimits.IsSaneDate(d),
            _ => true
        };
    }
}

/// <summary>
/// A phone number in any common local or international style
/// ("0917-123-4567", "+63 917 123 4567", "(02) 8123 4567"): digits plus
/// spaces, dashes, dots, brackets and a leading +, with 5 to 15 digits.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class ContactPhoneAttribute : ValidationAttribute
{
    public ContactPhoneAttribute() : base(ValidationLimits.ContactPhoneMessage)
    {
    }

    public override bool IsValid(object? value)
    {
        return value is not string text || ValidationLimits.IsValidContactPhone(text);
    }
}
