using OpenQA.Selenium;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Main-nav dropdown journey: opens the "Modules" dropdown, expands a module's
/// feature submenu, navigates to a feature, then opens the profile dropdown to
/// reach the User Profile page and its grouped module shortcuts.
/// </summary>
[Collection("E2E")]
public class MainNavProfileJourneyTests : E2ETestBase
{
    public MainNavProfileJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Main_Nav_Modules_Dropdown_And_Profile_Page_Are_Reachable()
    {
        Journey.Open("/Modules");
        Journey.WaitForText("Select a module to continue.");

        // Open the Modules dropdown and expand POS System's feature submenu.
        var modulesToggle = Driver.FindElement(By.CssSelector("#mainNav .main-nav-modules > a.nav-link"));
        Journey.Click(modulesToggle);
        Wait(Driver).Until(d => d.FindElement(By.CssSelector(".main-nav__menu")).Displayed);

        var posToggle = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector(".main-nav__submenu-toggle"))
                .FirstOrDefault(b => b.Displayed && b.Text.Contains("POS System", StringComparison.Ordinal)));
        Assert.NotNull(posToggle);
        Journey.Click(posToggle!);

        var terminalLink = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector(".main-nav__submenu.show a[href='/POS/Terminal']"))
                .FirstOrDefault(a => a.Displayed));
        Assert.NotNull(terminalLink);
        Journey.Click(terminalLink!);
        Journey.WaitForPathEndsWith("/POS/Terminal");

        // The profile dropdown opens the new User Profile page.
        Journey.Click(Driver.FindElement(By.CssSelector(".nav-profile-btn")));
        var profileLink = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector(".dropdown-menu a[href='/Account/Profile']"))
                .FirstOrDefault(a => a.Displayed));
        Assert.NotNull(profileLink);
        Journey.Click(profileLink!);
        Journey.WaitForPathEndsWith("/Account/Profile");

        Journey.WaitForText("User &amp; Access Management");
        Journey.WaitForText("Security &amp; Monitoring");
        Journey.WaitForText("Data Management");

        // The Reports shortcut on the profile page opens the Reports module.
        var reportsLink = Driver.FindElement(By.CssSelector(".profile-link[href='/Reports']"));
        Journey.Click(reportsLink);
        Journey.WaitForPathEndsWith("/Reports");
        Journey.WaitForText("How the business is doing.");
    }
}
