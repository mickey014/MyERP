using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Infrastructure.Seeding;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase9;

/// <summary>
/// Phase 9: logged activities and scheduled follow-ups — their two CRUD pages,
/// the customer profile tabs, the lead/deal quick actions, and the demo seed
/// data behind them.
/// </summary>
public class CrmActivitiesFollowUpsTests : IntegrationTestBase
{
    private const string DemoCustomerCode = "CUST-DEMO-001";

    private const string SeededActivitySubject = "Intro call with Maria Santos";
    private const string SeededOpenActivitySubject = "Quarterly review meeting";
    private const string SeededOverdueFollowUp = "Confirm renewal quantities with Maria.";
    private const string SeededFollowUp = "Check whether Carlo has reviewed the starter package quote.";

    public CrmActivitiesFollowUpsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    // ------------------------------------------------------------------
    // Seed lookups
    // ------------------------------------------------------------------

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
            .SingleAsync();
    }

    private async Task<int> ActivityTypeIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.ActivityTypes
            .Where(type => type.Name == name)
            .Select(type => type.ActivityTypeID)
            .SingleAsync();
    }

    private async Task<int> LeadIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.Leads
            .Where(lead => lead.LeadName == name)
            .Select(lead => lead.LeadID)
            .SingleAsync();
    }

    private async Task<long> ActivityIdAsync(string subject)
    {
        Db.ChangeTracker.Clear();
        return await Db.Activities
            .Where(activity => activity.Subject == subject)
            .Select(activity => activity.ActivityID)
            .SingleAsync();
    }

    private async Task<int> FollowUpIdAsync(string notes)
    {
        Db.ChangeTracker.Clear();
        return await Db.FollowUps
            .Where(followUp => followUp.Notes == notes)
            .Select(followUp => followUp.FollowUpID)
            .SingleAsync();
    }

    // ------------------------------------------------------------------
    // Activities — list and filters
    // ------------------------------------------------------------------

    [Fact]
    public async Task Activities_Page_Shows_The_Seeded_Activities()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Activities");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Log Activity", html);
        Assert.Contains(SeededActivitySubject, html);
        Assert.Contains(SeededOpenActivitySubject, html);
        Assert.Contains("Sent annual contract proposal", html);
        Assert.Contains("name=\"completed\" value=\"false\"", html);
        Assert.Contains("name=\"completed\" value=\"true\"", html);
        Assert.DoesNotContain("value=\"value\"", html);
    }

    [Fact]
    public async Task Activities_Page_Filters_By_Status()
    {
        var (openStatus, openHtml) = await GetHtmlAsync("/CRM/Activities?status=open");

        Assert.Equal(HttpStatusCode.OK, openStatus);
        Assert.Contains(SeededOpenActivitySubject, openHtml);
        Assert.DoesNotContain(SeededActivitySubject, openHtml);

        var (doneStatus, doneHtml) = await GetHtmlAsync("/CRM/Activities?status=completed");

        Assert.Equal(HttpStatusCode.OK, doneStatus);
        Assert.Contains(SeededActivitySubject, doneHtml);
        Assert.DoesNotContain(SeededOpenActivitySubject, doneHtml);
    }

    // ------------------------------------------------------------------
    // Activities — create
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Activity_Page_Offers_Types_Links_And_An_Idempotency_Key()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Activities/Create");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Log Activity", html);
        Assert.Contains("name=\"ActivityTypeId\"", html);
        Assert.Contains("Call", html);
        Assert.Contains("name=\"CustomerID\"", html);
        Assert.Contains("name=\"LeadID\"", html);
        Assert.Contains("name=\"OpportunityID\"", html);
        Assert.Contains("IdempotencyKey", html);
    }

    [Fact]
    public async Task Creating_An_Activity_Persists_It()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Activities/Create");
        var customerId = await CustomerIdAsync(DemoCustomerCode);
        var meetingId = await ActivityTypeIdAsync("Meeting");

        var response = await PostFormAsync(
            "/CRM/Activities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", meetingId.ToString()),
            ("Subject", "Quarterly business review"),
            ("Description", "Walked through the numbers and next steps"),
            ("ActivityDate", "2027-03-01T10:30"),
            ("IsCompleted", "false"),
            ("CustomerID", customerId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Activities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Activities
            .SingleAsync(activity => activity.Subject == "Quarterly business review");

        Assert.Equal(meetingId, created.ActivityTypeID);
        Assert.Equal("Walked through the numbers and next steps", created.Description);
        Assert.Equal(new DateTime(2027, 3, 1, 10, 30, 0), created.ActivityDate);
        Assert.Equal(customerId, created.CustomerID);
        Assert.False(created.IsCompleted);
    }

    [Fact]
    public async Task Creating_An_Activity_From_A_Lead_Also_Lands_On_The_Leads_Customer()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Activities/Create");
        var leadId = await LeadIdAsync("Maria Santos");
        var callId = await ActivityTypeIdAsync("Call");
        var demoCustomerId = await CustomerIdAsync(DemoCustomerCode);

        var response = await PostFormAsync(
            "/CRM/Activities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", callId.ToString()),
            ("Subject", "Called after the referral"),
            ("ActivityDate", "2027-03-02T09:00"),
            ("LeadID", leadId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var created = await Db.Activities
            .SingleAsync(activity => activity.Subject == "Called after the referral");

        Assert.Equal(leadId, created.LeadID);
        Assert.Equal(demoCustomerId, created.CustomerID);
    }

    [Fact]
    public async Task Creating_An_Activity_Without_A_Link_Shows_The_Form_Again()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Activities/Create");
        var callId = await ActivityTypeIdAsync("Call");
        var before = await Db.Activities.CountAsync();

        var response = await PostFormAsync(
            "/CRM/Activities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", callId.ToString()),
            ("Subject", "Unlinked activity"),
            ("ActivityDate", "2027-03-02T09:00"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.Activities.CountAsync());
    }

    [Fact]
    public async Task Replayed_Activity_Create_Adds_Only_One_Row()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Activities/Create");
        var customerId = await CustomerIdAsync(DemoCustomerCode);
        var callId = await ActivityTypeIdAsync("Call");
        var key = Guid.NewGuid();

        var fields = new (string, string?)[]
        {
            ("IdempotencyKey", key.ToString()),
            ("ActivityTypeId", callId.ToString()),
            ("Subject", "Replayed activity"),
            ("ActivityDate", "2027-03-03T11:00"),
            ("CustomerID", customerId.ToString())
        };

        var first = await PostFormAsync("/CRM/Activities/Create", token, fields);
        var second = await PostFormAsync("/CRM/Activities/Create", token, fields);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Activities.CountAsync(
            activity => activity.Subject == "Replayed activity"));
    }

    // ------------------------------------------------------------------
    // Activities — edit and complete
    // ------------------------------------------------------------------

    [Fact]
    public async Task Edit_Activity_Page_Shows_The_Stored_Links_As_Read_Only()
    {
        var id = await ActivityIdAsync(SeededActivitySubject);

        var (status, html) = await GetHtmlAsync($"/CRM/Activities/Edit/{id}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Edit Activity", html);
        Assert.Contains("Linked to", html);
        Assert.Contains("Maria", html);
        Assert.Contains("Save changes", html);
        Assert.DoesNotContain("name=\"CustomerID\"", html);
    }

    [Fact]
    public async Task Editing_An_Activity_Persists_The_Changes_And_Keeps_Its_Links()
    {
        var id = await ActivityIdAsync(SeededActivitySubject);
        var token = await GetAntiforgeryTokenAsync($"/CRM/Activities/Edit/{id}");
        var meetingId = await ActivityTypeIdAsync("Meeting");

        Db.ChangeTracker.Clear();
        var linkedCustomerId = await Db.Activities
            .Where(activity => activity.ActivityID == id)
            .Select(activity => activity.CustomerID)
            .SingleAsync();

        var response = await PostFormAsync(
            $"/CRM/Activities/Edit/{id}",
            token,
            ("ActivityTypeId", meetingId.ToString()),
            ("Subject", "Intro call with Maria Santos (recap)"),
            ("Description", "Recap notes"),
            ("ActivityDate", "2027-03-04T15:00"),
            ("IsCompleted", "true"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Activities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var updated = await Db.Activities.SingleAsync(activity => activity.ActivityID == id);
        Assert.Equal(meetingId, updated.ActivityTypeID);
        Assert.Equal("Intro call with Maria Santos (recap)", updated.Subject);
        Assert.Equal("Recap notes", updated.Description);
        Assert.Equal(new DateTime(2027, 3, 4, 15, 0, 0), updated.ActivityDate);
        Assert.True(updated.IsCompleted);
        Assert.Equal(linkedCustomerId, updated.CustomerID);
    }

    [Fact]
    public async Task Editing_A_Missing_Activity_Returns_NotFound()
    {
        var response = await GetAsync("/CRM/Activities/Edit/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Completing_And_Reopening_An_Activity_Updates_Its_Row()
    {
        var id = await ActivityIdAsync(SeededOpenActivitySubject);
        var token = await GetAntiforgeryTokenAsync("/CRM/Activities");

        var completed = await PostFormAsync(
            $"/CRM/Activities/SetCompleted/{id}",
            token,
            ("completed", "true"));

        Assert.Equal(HttpStatusCode.Redirect, completed.StatusCode);
        Assert.Equal("/CRM/Activities", completed.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var done = await Db.Activities.SingleAsync(activity => activity.ActivityID == id);
        Assert.True(done.IsCompleted);

        var reopened = await PostFormAsync(
            $"/CRM/Activities/SetCompleted/{id}",
            token,
            ("completed", "false"));

        Assert.Equal(HttpStatusCode.Redirect, reopened.StatusCode);

        Db.ChangeTracker.Clear();
        var open = await Db.Activities.SingleAsync(activity => activity.ActivityID == id);
        Assert.False(open.IsCompleted);
    }

    // ------------------------------------------------------------------
    // Follow-ups — list and filters
    // ------------------------------------------------------------------

    [Fact]
    public async Task FollowUps_Page_Lists_Pending_Reminders_And_Flags_The_Overdue_One()
    {
        var (status, html) = await GetHtmlAsync("/CRM/FollowUps");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Schedule Follow-up", html);
        Assert.Contains(SeededOverdueFollowUp, html);
        Assert.Contains(SeededFollowUp, html);
        Assert.Contains("is-overdue-text", html);
        Assert.DoesNotContain("Nudge Acme about the signed annual contract.", html);
        Assert.Contains("name=\"completed\" value=\"true\"", html);
        Assert.DoesNotContain("value=\"value\"", html);
    }

    [Fact]
    public async Task FollowUps_Completed_Filter_Shows_Only_Done_Reminders()
    {
        var (status, html) = await GetHtmlAsync("/CRM/FollowUps?status=completed");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Nudge Acme about the signed annual contract.", html);
        Assert.DoesNotContain(SeededOverdueFollowUp, html);
        Assert.DoesNotContain(SeededFollowUp, html);
        Assert.Contains("name=\"completed\" value=\"false\"", html);
    }

    // ------------------------------------------------------------------
    // Follow-ups — create, edit and complete
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_FollowUp_Page_Offers_Links_And_An_Idempotency_Key()
    {
        var (status, html) = await GetHtmlAsync("/CRM/FollowUps/Create");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Schedule Follow-up", html);
        Assert.Contains("name=\"DueDate\"", html);
        Assert.Contains("name=\"Notes\"", html);
        Assert.Contains("name=\"CustomerID\"", html);
        Assert.Contains("name=\"LeadID\"", html);
        Assert.Contains("name=\"OpportunityID\"", html);
        Assert.Contains("IdempotencyKey", html);
    }

    [Fact]
    public async Task Creating_A_FollowUp_Persists_It()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/FollowUps/Create");
        var customerId = await CustomerIdAsync(DemoCustomerCode);

        var response = await PostFormAsync(
            "/CRM/FollowUps/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", "2027-04-01"),
            ("Notes", "Ring about the new quote"),
            ("CustomerID", customerId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/FollowUps", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.FollowUps
            .SingleAsync(followUp => followUp.Notes == "Ring about the new quote");

        Assert.Equal(new DateTime(2027, 4, 1), created.DueDate);
        Assert.Equal(customerId, created.CustomerID);
        Assert.False(created.IsCompleted);
    }

    [Fact]
    public async Task Creating_A_FollowUp_Without_A_Link_Shows_The_Form_Again()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/FollowUps/Create");
        var before = await Db.FollowUps.CountAsync();

        var response = await PostFormAsync(
            "/CRM/FollowUps/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", "2027-04-01"),
            ("Notes", "Unlinked reminder"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.FollowUps.CountAsync());
    }

    [Fact]
    public async Task Editing_A_FollowUp_Changes_Only_The_Date_And_Notes()
    {
        var id = await FollowUpIdAsync(SeededFollowUp);
        var token = await GetAntiforgeryTokenAsync($"/CRM/FollowUps/Edit/{id}");

        Db.ChangeTracker.Clear();
        var stored = await Db.FollowUps
            .Where(followUp => followUp.FollowUpID == id)
            .Select(followUp => new { followUp.CustomerID, followUp.LeadID, followUp.OpportunityID })
            .SingleAsync();

        var response = await PostFormAsync(
            $"/CRM/FollowUps/Edit/{id}",
            token,
            ("DueDate", "2027-05-01"),
            ("Notes", "Check the revised starter package quote"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/FollowUps", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var updated = await Db.FollowUps.SingleAsync(followUp => followUp.FollowUpID == id);
        Assert.Equal(new DateTime(2027, 5, 1), updated.DueDate);
        Assert.Equal("Check the revised starter package quote", updated.Notes);
        Assert.Equal(stored.CustomerID, updated.CustomerID);
        Assert.Equal(stored.LeadID, updated.LeadID);
        Assert.Equal(stored.OpportunityID, updated.OpportunityID);
    }

    [Fact]
    public async Task Editing_A_Missing_FollowUp_Returns_NotFound()
    {
        var response = await GetAsync("/CRM/FollowUps/Edit/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Completing_A_FollowUp_From_The_Overdue_Filter_Stays_On_That_Filter()
    {
        var id = await FollowUpIdAsync(SeededOverdueFollowUp);
        var token = await GetAntiforgeryTokenAsync("/CRM/FollowUps?status=overdue");

        var response = await PostFormAsync(
            $"/CRM/FollowUps/SetCompleted/{id}",
            token,
            ("completed", "true"),
            ("status", "overdue"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/FollowUps?status=overdue", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var done = await Db.FollowUps.SingleAsync(followUp => followUp.FollowUpID == id);
        Assert.True(done.IsCompleted);
        Assert.NotNull(done.CompletedAt);
    }

    // ------------------------------------------------------------------
    // Customer profile tabs
    // ------------------------------------------------------------------

    [Fact]
    public async Task Customer_Profile_Tabs_Show_Activities_And_FollowUps_With_Create_Links()
    {
        var customerId = await CustomerIdAsync(DemoCustomerCode);

        var (status, html) = await GetHtmlAsync($"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);

        Assert.Contains("tab-activities", html);
        Assert.Contains(SeededActivitySubject, html);
        Assert.Contains(
            $"/CRM/Activities/Create?customerId={customerId}",
            html);

        Assert.Contains("tab-followups", html);
        Assert.Contains(SeededOverdueFollowUp, html);
        Assert.Contains(
            $"/CRM/FollowUps/Create?customerId={customerId}",
            html);
    }

    // ------------------------------------------------------------------
    // Lead and deal quick actions
    // ------------------------------------------------------------------

    [Fact]
    public async Task Lead_Rows_Offer_Log_Activity_And_Schedule_FollowUp_Quick_Actions()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Leads");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("/CRM/Activities/Create?leadId=", html);
        Assert.Contains("/CRM/FollowUps/Create?leadId=", html);
    }

    [Fact]
    public async Task Opportunity_Cards_Offer_Log_Activity_And_Schedule_FollowUp_Quick_Actions()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("/CRM/Activities/Create?opportunityId=", html);
        Assert.Contains("/CRM/FollowUps/Create?opportunityId=", html);
    }

    // ------------------------------------------------------------------
    // Seeding and dashboard
    // ------------------------------------------------------------------

    [Fact]
    public async Task Seeding_Twice_Does_Not_Duplicate_Activities_Or_FollowUps()
    {
        var seeder = Services.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
        await seeder.SeedAsync();

        Db.ChangeTracker.Clear();

        Assert.Equal(3, await Db.Activities.CountAsync());
        Assert.Equal(3, await Db.FollowUps.CountAsync());
        Assert.Equal(1, await Db.Activities.CountAsync(
            activity => activity.Subject == SeededActivitySubject));
        Assert.Equal(1, await Db.Activities.CountAsync(
            activity => activity.Subject == SeededOpenActivitySubject));
        Assert.Equal(1, await Db.FollowUps.CountAsync(
            followUp => followUp.Notes == SeededOverdueFollowUp));
        Assert.Equal(1, await Db.FollowUps.CountAsync(
            followUp => followUp.Notes == SeededFollowUp));
    }

    [Fact]
    public async Task Dashboard_Counts_Open_FollowUps()
    {
        Db.ChangeTracker.Clear();
        var pending = await Db.FollowUps.CountAsync(followUp => !followUp.IsCompleted);

        var (status, html) = await GetHtmlAsync("/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Pending Follow-ups", html);
        Assert.Contains(pending.ToString("N0"), html);
    }
}
