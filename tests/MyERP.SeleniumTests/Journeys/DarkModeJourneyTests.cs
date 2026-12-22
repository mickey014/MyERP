using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Dark mode must keep module text and hover states readable. The theme is a
/// client-side attribute (<c>data-bs-theme="dark"</c>) over the shared CSS
/// tokens, so this journey toggles it in the real UI and reads computed colours
/// instead of trusting the stylesheet.
/// </summary>
[Collection("E2E")]
public class DarkModeJourneyTests : E2ETestBase
{
    public DarkModeJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Dark_Mode_Keeps_Module_Text_And_Hover_States_Readable()
    {
        Journey.Open("/POS/Terminal");
        Journey.Click(Driver.FindElement(By.Id("themeToggle")));
        Wait(Driver).Until(d => ((IJavaScriptExecutor)d)
            .ExecuteScript("return document.documentElement.getAttribute('data-bs-theme')")?.ToString() == "dark");

        // Catalog pills and product names must not fall back to the light ink.
        var pill = Driver.FindElement(By.CssSelector(".terminal__category-pill"));
        Assert.Equal("rgb(255, 255, 255)", Computed(pill, "color"));

        Wait(Driver).Until(d => d.FindElements(By.CssSelector(".terminal__product-card")).Count > 0);
        var productName = Driver.FindElement(By.CssSelector(".terminal__product-name"));
        Assert.True(
            Luminance(Computed(productName, "color")) > 200,
            "The terminal product name is not light in dark mode.");

        // Pipeline stage headings use the ink token.
        Journey.Open("/CRM/Opportunities");
        var stage = Driver.FindElement(By.CssSelector(".pipeline__stage"));
        Assert.True(
            Luminance(Computed(stage, "color")) > 200,
            "The opportunity pipeline stage is not light in dark mode.");

        // The Leads page tabs (filter pills) must brighten on hover.
        Journey.Open("/CRM/Leads");
        var tab = Driver.FindElement(By.CssSelector(".filter-pill:not(.is-active)"));
        Hover(tab);
        Wait(Driver).Until(_ => Luminance(Computed(tab, "color")) > 210);

        // Row action icons must brighten on hover too.
        Journey.Open("/POS/Products");
        var edit = Driver.FindElement(By.CssSelector("a[title='Edit']"));
        Hover(edit);
        Wait(Driver).Until(_ => Luminance(Computed(edit, "color")) > 200);
        Assert.NotEqual("rgba(0, 0, 0, 0)", Computed(edit, "backgroundColor"));

        // Main-nav links and the theme toggle brighten on hover instead of
        // falling back to the darker --surface-alt and brand blue.
        var modulesLink = Driver.FindElement(By.CssSelector("#mainNav .main-nav-modules > a.nav-link"));
        Hover(modulesLink);
        Wait(Driver).Until(_ => Luminance(Computed(modulesLink, "color")) > 200);

        var themeToggle = Driver.FindElement(By.Id("themeToggle"));
        Hover(themeToggle);
        Wait(Driver).Until(_ => Luminance(Computed(themeToggle, "color")) > 200);

        // Users > role pill and the Audit log details summary must stay readable.
        Journey.Open("/Admin/Users");
        var rolePill = Driver.FindElement(By.CssSelector(".status-pill--info"));
        Assert.True(
            Luminance(Computed(rolePill, "color")) > 140,
            "The Users role pill text is too dark in dark mode.");

        Journey.Open("/Admin/AuditLog");
        var auditSummary = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector(".audit-details summary")).FirstOrDefault(e => e.Displayed));
        Assert.NotNull(auditSummary);
        Assert.True(
            Luminance(Computed(auditSummary!, "color")) > 140,
            "The Audit log details summary is too dark in dark mode.");
    }

    private void Hover(IWebElement element) =>
        new Actions(Driver).MoveToElement(element).Perform();

    private string Computed(IWebElement element, string property) =>
        ((IJavaScriptExecutor)Driver)
            .ExecuteScript($"return getComputedStyle(arguments[0]).{property};", element)
            ?.ToString() ?? string.Empty;

    /// <summary>Perceived brightness of a CSS rgb/rgba colour, 0 (black) to 255 (white).</summary>
    private static double Luminance(string cssColor)
    {
        var values = cssColor
            .Replace("rgba(", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("rgb(", string.Empty, StringComparison.OrdinalIgnoreCase)
            .TrimEnd(')')
            .Split(',');

        if (values.Length < 3)
        {
            return 0;
        }

        var red = double.Parse(values[0].Trim(), CultureInfo.InvariantCulture);
        var green = double.Parse(values[1].Trim(), CultureInfo.InvariantCulture);
        var blue = double.Parse(values[2].Trim(), CultureInfo.InvariantCulture);

        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }
}
