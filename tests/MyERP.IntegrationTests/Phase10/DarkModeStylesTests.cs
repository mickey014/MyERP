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

    [Fact]
    public async Task Dark_Overrides_Brighten_Nav_Hover_Status_Pill_And_Audit_Summary()
    {
        var navbar = await GetCssAsync("/css/navbar.css");

        var navHover = ExtractRule(navbar, "[data-bs-theme=\"dark\"] .main-nav-links .nav-link:hover");
        Assert.Contains("--erp-muted-bg-hover", navHover);
        Assert.Contains("--erp-ink", navHover);

        var iconHover = ExtractRule(navbar, "[data-bs-theme=\"dark\"] .nav-icon-btn:hover");
        Assert.Contains("--erp-muted-bg-hover", iconHover);
        Assert.Contains("--erp-ink", iconHover);

        var tables = await GetCssAsync("/css/tables.css");

        var pill = ExtractRule(tables, "[data-bs-theme=\"dark\"] .status-pill--info");
        Assert.True(Luminance(ExtractDeclaration(pill, "color")!) > 140);

        var summary = ExtractRule(tables, "[data-bs-theme=\"dark\"] .audit-details summary");
        Assert.True(Luminance(ExtractDeclaration(summary, "color")!) > 140);
    }

    [Fact]
    public async Task Bell_Item_Hover_And_Active_Share_The_Light_Fill()
    {
        var css = await GetCssAsync("/css/navbar.css");
        var match = Regex.Match(
            css,
            @"\.erp-bell__item:hover[\s\S]*?\.erp-bell__footer:active\s*\{(?<body>[^}]*)\}");

        Assert.True(match.Success, "No bell hover/active rule found.");
        var body = match.Groups["body"].Value;
        Assert.Contains("background: var(--erp-muted-bg-hover)", body);
        Assert.Contains("color: var(--erp-text)", body);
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
