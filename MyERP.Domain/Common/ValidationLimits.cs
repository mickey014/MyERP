namespace MyERP.Domain.Common;

/// <summary>
/// The app's shared input rules, defined once so every form, endpoint and
/// entity that takes the same kind of value applies the same limit.
/// </summary>
public static class ValidationLimits
{
    /// <summary>Largest money amount a form will accept (the columns are decimal(18,2); this is far below overflow).</summary>
    public const decimal MaxMoney = 999_999_999.99m;

    /// <summary>Largest quantity of one item in a sale, return or stock adjustment.</summary>
    public const int MaxQuantity = 1_000_000;

    public static readonly DateTime EarliestDate = new(2000, 1, 1);
    public static readonly DateTime LatestDate = new(2100, 12, 31);

    public const string ContactPhoneMessage =
        "Enter a valid phone number (digits, spaces, dashes and + only).";

    /// <summary>True if the value has at most <paramref name="places"/> decimal places.</summary>
    public static bool HasAtMostDecimalPlaces(decimal value, int places)
        => decimal.Round(value, places) == value;

    /// <summary>Money-style amounts: zero or more, within range, at most 2 decimal places.</summary>
    public static bool IsValidMoney(decimal value)
        => value >= 0m && value <= MaxMoney && HasAtMostDecimalPlaces(value, 2);

    /// <summary>A date a person could plausibly mean (2000-2100).</summary>
    public static bool IsSaneDate(DateTime value)
        => value >= EarliestDate && value < LatestDate.AddDays(1);

    /// <summary>
    /// A phone number in any common local or international style
    /// ("0917-123-4567", "+63 917 123 4567", "(02) 8123 4567"): digits plus
    /// spaces, dashes, dots, brackets and a leading +, with 5 to 15 digits.
    /// Blank is allowed here; [Required] decides whether the field is mandatory.
    /// </summary>
    public static bool IsValidContactPhone(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var digits = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (char.IsAsciiDigit(c))
            {
                digits++;
            }
            else if (c == '+' && i == 0)
            {
                // a leading + is the one place it's allowed
            }
            else if (c is ' ' or '-' or '.' or '(' or ')')
            {
                // ordinary separators
            }
            else
            {
                return false;
            }
        }

        return digits is >= 5 and <= 15;
    }
}
