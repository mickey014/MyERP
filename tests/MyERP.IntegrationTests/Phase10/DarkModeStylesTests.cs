using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>
/// Phase 10: dark mode must keep text readable. The theme switches through
/// <c>[data-bs-theme="dark"]</c>, so every colour a component uses has to
/// resolve through a token the dark block redefines; these checks guard the
/// tokens and the shared hover states that regressed.
/// </summary>
public class DarkModeStylesTests : Phase10TestBase
{
    public DarkModeStylesTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Dark_Theme_Redefines_The_Text_Tokens()
    {
        var css = await GetCssAsync("/css/site.css");
        var block = ExtractRule(css, "[data-bs-theme=\"dark\"]");

        foreach (var token in new[]
                 {
                     "--erp-ink", "--erp-ink-soft", "--erp-text",
                     "--erp-text-muted", "--erp-text-faint"
                 })
        {
            var value = ExtractDeclaration(block, token);

            Assert.False(
                string.IsNullOrWhiteSpace(value),
                $"{token} is not redefined in the dark theme block of site.css.");
            Assert.True(
                Luminance(value!) > 140,
                $"{token} stays dark ({value}) in the dark theme.");
        }
    }

    [Fact]
    public async Task Icon_Button_Hover_Uses_The_Theme_Hover_Tokens()
    {
        var css = await GetCssAsync("/css/tables.css");
        var rule = ExtractRule(css, ".icon-btn:hover");

        Assert.Contains("--erp-muted-bg-hover", rule);
        Assert.Contains("var(--text-primary)", rule);
    }

    [Fact]
    public async Task Terminal_Dark_Overrides_Keep_The_Pill_And_Totals_Labels_Light()
    {
        var css = await GetCssAsync("/css/pos.css");

        var pill = ExtractRule(css, "[data-bs-theme=\"dark\"] .terminal__category-pill");
        Assert.Contains("color: #fff", pill, StringComparison.OrdinalIgnoreCase);

        var label = ExtractRule(css, "[data-bs-theme=\"dark\"] .terminal__totals-row label");
        Assert.Contains("var(--erp-text)", label);
    }

    private async Task<string> GetCssAsync(string path)
    {
        var response = await AnonymousClient.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("text/css", response.Content.Headers.ContentType?.MediaType);

        return await response.Content.ReadAsStringAsync();
    }

    private static string ExtractRule(string css, string selector)
    {
        var match = Regex.Match(css, Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}");

        Assert.True(match.Success, $"No rule found for {selector}.");
        return match.Groups["body"].Value;
    }

    private static string? ExtractDeclaration(string block, string property)
    {
        var match = Regex.Match(block, Regex.Escape(property) + @"\s*:\s*(?<value>[^;]+);");

        return match.Success ? match.Groups["value"].Value.Trim() : null;
    }

    /// <summary>Perceived brightness of a hex colour, 0 (black) to 255 (white).</summary>
    private static double Luminance(string colour)
    {
        var hex = colour.Trim().TrimStart('#');
        if (hex.Length != 6)
        {
            return 0;
        }

        var red = int.Parse(hex[..2], NumberStyles.HexNumber);
        var green = int.Parse(hex[2..4], NumberStyles.HexNumber);
        var blue = int.Parse(hex[4..6], NumberStyles.HexNumber);

        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }
}
