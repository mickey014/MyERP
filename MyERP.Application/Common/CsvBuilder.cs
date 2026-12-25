using System.Globalization;
using System.Text;

namespace MyERP.Application.Common;

/// <summary>
/// Builds a CSV file that opens cleanly in Excel. Two things matter:
///  - Text that starts with = + - @ (or a tab/CR) is prefixed with an
///    apostrophe. Otherwise a customer named "=HYPERLINK(...)" would run
///    as a formula when someone opens the export ("CSV injection").
///  - A UTF-8 byte-order mark, so Excel reads the peso sign correctly.
/// Numbers are written plainly (invariant culture), not as text, so they
/// stay numbers.
/// </summary>
public sealed class CsvBuilder
{
    private readonly StringBuilder text = new();

    public CsvBuilder Row(params object?[] cells)
    {
        text.AppendJoin(',', cells.Select(Cell));
        text.Append("\r\n");
        return this;
    }

    public byte[] ToBytes()
    {
        var preamble = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble();
        var body = Encoding.UTF8.GetBytes(text.ToString());
        return preamble.Concat(body).ToArray();
    }

    private static string Cell(object? value)
    {
        switch (value)
        {
            case null:
                return string.Empty;
            case decimal d:
                return d.ToString("0.00", CultureInfo.InvariantCulture);
            case int or long:
                return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            case DateTime dt:
                return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            case bool b:
                return b ? "Yes" : "No";
        }

        var cellText = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

        if (cellText.Length > 0 && "=+-@\t\r".Contains(cellText[0]))
        {
            cellText = "'" + cellText;
        }

        if (cellText.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
        {
            cellText = "\"" + cellText.Replace("\"", "\"\"") + "\"";
        }

        return cellText;
    }
}
