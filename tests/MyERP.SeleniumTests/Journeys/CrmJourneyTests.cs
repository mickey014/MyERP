using OpenQA.Selenium;
using MyERP.Domain.Common;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// CRM journeys that create real records through the UI and read them back.
/// They share the serialized <c>E2E</c> collection with the POS journeys.
/// </summary>
[Collection("E2E")]
public class CrmJourneyTests : E2ETestBase
{
    public CrmJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Customer_Journey_Creates_And_Updates_A_Customer()
    {
        var lastName = E2EJourney.NextLastName();
        var phone = E2EJourney.NextPhone();

        Journey.CreateCustomer("E2E", lastName, phone);

        Journey.OpenCustomerDetails(lastName);
        Journey.WaitForText(phone);

        Journey.Click(Driver.FindElement(By.CssSelector("a[href*='/CRM/Customers/Edit/']")));
        Journey.WaitForUrlContaining("/CRM/Customers/Edit/");

        var updatedPhone = E2EJourney.NextPhone();
        Journey.Fill("Phone", updatedPhone);
        Journey.Submit();
        Journey.WaitForPathEndsWith("/CRM/Customers");
        Journey.WaitForText($"Customer \"E2E {lastName}\" was updated.");

        Journey.OpenCustomerDetails(lastName);
        Journey.WaitForText(updatedPhone);
    }

    [E2EWriteFact]
    public void Opportunity_Journey_Creates_Edits_And_Moves_A_Deal_On_The_Board()
    {
        var lastName = E2EJourney.NextLastName();
        var name = $"E2E Deal {E2EJourney.NextLastName()}";
        var updatedName = $"{name} (updated)";

        Journey.CreateCustomer("E2E", lastName, E2EJourney.NextPhone());
        Journey.CreateOpportunity(lastName, name, 12345m);

        Journey.OpenOpportunityEdit(name);
        Journey.Fill("Name", updatedName);
        Journey.Fill("EstimatedValue", "15000.00");
        Journey.Submit();
        Journey.WaitForPathEndsWith("/CRM/Opportunities");
        Journey.WaitForText($"Opportunity \"{updatedName}\" was updated.");
        Journey.WaitForText(updatedName);

        Journey.MoveOpportunityToStage(updatedName, "Won");

        Journey.OpenCustomerDetails(lastName);
        Journey.Click(Driver.FindElement(By.CssSelector("[data-bs-target='#tab-opportunities']")));
        Journey.WaitForText(updatedName);
    }

    [E2EWriteFact]
    public void Activity_And_FollowUp_Journey_Creates_And_Completes_Reminders()
    {
        var lastName = E2EJourney.NextLastName();
        var activitySubject = $"E2E Activity {lastName}";
        var followUpNotes = $"E2E reminder for {lastName}";

        Journey.CreateCustomer("E2E", lastName, E2EJourney.NextPhone());

        Journey.CreateActivity(lastName, activitySubject);
        Journey.CompleteActivity(activitySubject);

        Journey.CreateFollowUp(lastName, followUpNotes);
        Journey.CompleteFollowUp(followUpNotes);

        // A completed reminder leaves the pending list and shows under Completed.
        Journey.Open("/CRM/FollowUps?status=completed");
        Journey.WaitForRow(followUpNotes);

        // Both records hang off the customer, so the profile tabs show them too.
        Journey.OpenCustomerDetails(lastName);
        Journey.Click(Driver.FindElement(By.CssSelector("[data-bs-target='#tab-activities']")));
        Journey.WaitForText(activitySubject);
        Journey.Click(Driver.FindElement(By.CssSelector("[data-bs-target='#tab-followups']")));
        Journey.WaitForText(followUpNotes);
    }

    [E2EWriteFact]
    public void Ownership_And_Notifications_Journey_Assigns_FollowUps_And_Shows_The_Bell()
    {
        var lastName = E2EJourney.NextLastName();
        var adminNotes = $"E2E admin reminder {lastName}";
        var repNotes = $"E2E due today {lastName}";
        var repName = E2EJourney.NextUserFullName();
        var repEmail = E2EJourney.NextUserEmail();
        var repPassword = E2EJourney.NextUserPassword();

        // The administrator schedules a follow-up owned by the administrator.
        Journey.CreateCustomer("E2E", lastName, E2EJourney.NextPhone());
        Journey.CreateFollowUp(lastName, adminNotes);

        // A fresh CRM user owns a follow-up due today (the form preselects its creator).
        Journey.Open("/Admin/Users");
        Journey.CreateAdminUser(repName, repEmail, "CRM User", repPassword);

        Journey.SignOut();
        Journey.SignIn(repEmail, repPassword);
        Journey.WaitForPathEndsWith("/Modules");

        Journey.CreateFollowUp(lastName, repNotes, BusinessTime.Today);

        // "Assigned to me" narrows the rows to the signed-in user's own work.
        Journey.Open("/CRM/FollowUps?mine=true");
        var repRow = Journey.WaitForRow(repNotes);
        Assert.Contains(repName, repRow.Text);
        Assert.DoesNotContain(adminNotes, Driver.PageSource);

        Journey.Open("/CRM/FollowUps");
        Journey.WaitForRow(adminNotes);
        Journey.WaitForRow(repNotes);

        // The bell on every page carries the due-today follow-up and its links.
        Journey.Open("/Modules");
        Journey.WaitForBellBadge("1");
        Journey.OpenNotificationsBell();
        var bell = Driver.FindElement(By.CssSelector(".erp-bell__menu"));
        Wait(Driver).Until(_ => bell.Text.Contains(repNotes));
        Assert.Contains("Due today", bell.Text);
        Assert.Contains("See all my follow-ups", bell.Text);

        // Restore the seeded administrator session for the rest of the class.
        Journey.SignOut();
        Journey.SignIn(E2EEnvironment.Email, E2EEnvironment.Password);
        Journey.WaitForPathEndsWith("/Modules");
    }

    [E2EWriteFact]
    public void Lead_And_Customer_Note_Journey_Creates_Records_As_The_SignedIn_User()
    {
        var lastName = E2EJourney.NextLastName();
        var note = $"E2E note for {lastName}";
        var leadName = $"E2E Lead {lastName}";
        var email = $"{lastName.ToLowerInvariant()}@example.com";

        Journey.CreateCustomer("E2E", lastName, E2EJourney.NextPhone());
        Journey.AddCustomerNote(lastName, note);
        Journey.CreateLead(leadName, email);

        Journey.Open($"/CRM/Leads?search={Uri.EscapeDataString(leadName)}");
        Journey.WaitForRow(leadName);

        Journey.OpenCustomerDetails(lastName);
        Journey.WaitForText(note);
    }

    [E2EWriteFact]
    public void Terminal_Quick_Add_Journey_Creates_A_Customer_For_The_Picker()
    {
        var lastName = E2EJourney.NextLastName();

        Journey.Open("/POS/Terminal");
        Journey.WaitForTerminalGrid();

        Journey.Click(Driver.FindElement(By.CssSelector("[data-bs-target='#quickAddCustomerModal']")));

        var modal = Wait(Driver).Until(d => d.FindElement(By.Id("quickAddCustomerModal")));
        Wait(Driver).Until(_ => modal.Displayed);

        Driver.FindElement(By.Id("newCustomerFirstName")).SendKeys("E2E");
        Driver.FindElement(By.Id("newCustomerLastName")).SendKeys(lastName);
        Journey.Click(Driver.FindElement(By.Id("btnSaveCustomer")));

        Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector("#terminalCustomer option"))
                .Any(option => option.Text.Contains(lastName)));

        Journey.Open($"/CRM/Customers?search={Uri.EscapeDataString(lastName)}");
        Journey.WaitForRow(lastName);
    }
}
