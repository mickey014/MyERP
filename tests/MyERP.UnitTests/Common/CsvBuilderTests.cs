using System.Globalization;
using System.Text;
using MyERP.Application.Common;

namespace MyERP.UnitTests.Common;

public class CsvBuilderTests
{
    private static string Body(CsvBuilder builder, out byte[] bytes)
    {
        bytes = builder.ToBytes();
        return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
    }

    [Fact]
    public void ToBytes_StartsWithUtf8Bom_AndRowsEndWithCrlf()
    {
        var builder = new CsvBuilder()
            .Row("Name", "Qty")
            .Row("Tea", 2);

        var text = Body(builder, out var bytes);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        Assert.Equal("Name,Qty\r\nTea,2\r\n", text);
    }

    [Fact]
    public void Cells_AreFormattedInvariantly()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var builder = new CsvBuilder().Row(
                12.5m,
                new DateTime(2026, 3, 4, 15, 30, 0),
                true,
                false,
                null,
                7);

            var text = Body(builder, out _);

            Assert.Equal("12.50,2026-03-04,Yes,No,,7\r\n", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("=HYPERLINK(\"http://x\")", "\"'=HYPERLINK(\"\"http://x\"\")\"")]
    [InlineData("+SUM(A1)", "'+SUM(A1)")]
    [InlineData("-2+3", "'-2+3")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("\tTabbed", "'\tTabbed")]
    public void DangerousText_IsPrefixedWithApostrophe(string value, string expectedCell)
    {
        var text = Body(new CsvBuilder().Row(value), out _);

        Assert.Equal(expectedCell + "\r\n", text);
    }

    [Fact]
    public void TextWithCommasQuotesOrLineBreaks_IsQuotedAndEscaped()
    {
        var builder = new CsvBuilder()
            .Row("Widget, Deluxe")
            .Row("Say \"hi\"")
            .Row("line1\nline2")
            .Row("\rCarriage");

        var text = Body(builder, out _);

        Assert.Equal(
            "\"Widget, Deluxe\"\r\n" +
            "\"Say \"\"hi\"\"\"\r\n" +
            "\"line1\nline2\"\r\n" +
            "\"'\rCarriage\"\r\n",
            text);
    }
}
