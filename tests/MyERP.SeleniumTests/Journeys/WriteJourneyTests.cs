using OpenQA.Selenium;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Browser journeys that create data. They need <c>MYERP_E2E=1</c> and
/// <c>MYERP_E2E_WRITES=1</c> and use unique values so repeated runs do not collide.
/// </summary>
public class WriteJourneyTests : E2ETestBase
{
    public WriteJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Can_Create_A_Category_Through_The_Form()
    {
        var name = $"E2E {Guid.NewGuid():N}";

        Open("/POS/Categories/Create");

        var nameInput = Wait(Driver).Until(d => d.FindElement(By.Id("Name")));
        nameInput.Clear();
        nameInput.SendKeys(name);

        Driver.FindElement(By.CssSelector("form[data-submit-once] button[type='submit']")).Click();

        Wait(Driver).Until(d => !d.Url.Contains("/Create"));
        WaitForText(name);
    }

    [E2EWriteFact]
    public void Can_Quick_Add_A_Customer_At_The_Terminal()
    {
        var lastName = $"E2E{Guid.NewGuid():N}"[..12];

        Open("/POS/Terminal");

        // Wait for the client-side catalog before touching the modal.
        Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector(".terminal__product-card")).Count > 0);

        Driver.FindElement(By.CssSelector("[data-bs-target='#quickAddCustomerModal']")).Click();

        var modal = Wait(Driver).Until(d => d.FindElement(By.Id("quickAddCustomerModal")));
        Wait(Driver).Until(_ => modal.Displayed);

        Driver.FindElement(By.Id("newCustomerFirstName")).SendKeys("E2E");
        Driver.FindElement(By.Id("newCustomerLastName")).SendKeys(lastName);
        Driver.FindElement(By.Id("btnSaveCustomer")).Click();

        Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector("#terminalCustomer option"))
                .Any(option => option.Text.Contains(lastName)));
    }
}
