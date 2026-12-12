using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Read-only browser journeys across Phases 1-5. They need a running app and
/// <c>MYERP_E2E=1</c>; otherwise every test is skipped by the custom attributes.
/// </summary>
public class ReadOnlyJourneyTests : E2ETestBase
{
    public ReadOnlyJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2ETheory]
    [InlineData("/Modules", "POS System")]
    [InlineData("/Modules", "CRM System")]
    [InlineData("/POS", "POS Dashboard")]
    [InlineData("/CRM", "CRM Dashboard")]
    [InlineData("/POS/Categories", "Beverages")]
    [InlineData("/POS/Products", "BEV-001")]
    [InlineData("/POS/Inventory", "BEV-001")]
    [InlineData("/POS/Sales", "INV-DEMO-0001")]
    [InlineData("/POS/Payments", "INV-DEMO-0001")]
    [InlineData("/POS/Returns", "Invoice number")]
    [InlineData("/CRM/Customers", "Maria Santos")]
    [InlineData("/CRM/Leads", "Maria Santos")]
    public void Page_Shows_Expected_Content(string path, string expectedText)
    {
        Open(path);
        WaitForText(expectedText);
    }

    [E2EFact]
    public void Terminal_Renders_The_Product_Grid()
    {
        Open("/POS/Terminal");

        // terminal.js fills the grid from the embedded JSON after load.
        Wait(Driver).Until(d =>
            d.FindElements(OpenQA.Selenium.By.CssSelector(".terminal__product-card")).Count > 0);
    }

    [E2ETheory]
    [InlineData("/CRM/Opportunities", "Opportunities")]
    [InlineData("/CRM/Activities", "Activities")]
    [InlineData("/CRM/FollowUps", "Follow-ups")]
    public void Crm_Placeholder_Pages_Render(string path, string title)
    {
        Open(path);
        WaitForText(title);
    }
}
