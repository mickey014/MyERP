using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Seeding;
using MyERP.IntegrationTests.Infrastructure;
using MyERP.IntegrationTests.Phase10;

namespace MyERP.IntegrationTests.Phase15;

/// <summary>
/// Phase 15: CRM ownership (the "Assigned to" dropdown, owner names, "mine"
/// filters) and the navbar follow-up notification bell.
/// </summary>
public class OwnershipAndNotificationsTests : Phase10TestBase
{
    private const string DemoCustomerCode = "CUST-DEMO-001";

    public OwnershipAndNotificationsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    // ------------------------------------------------------------------
    // Forms: default owner, eligible options, inactive owner retained
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Forms_Preselect_SignedIn_User_And_Offer_Only_Active_Crm_Users()
    {
        var (client, rep) = await SignInAsNewUserAsync("Rep One", AppRoles.CrmUser);
        using var _ = client;

        var inactive = await CreateUserAsync(
            "Retired Rep", $"retired-{Guid.NewGuid():N}@example.com", UserPassword, AppRoles.CrmUser);
        await DeactivateAsync(inactive.Id);

        await CreateUserAsync(
            "Cashier Person", $"cashier-{Guid.NewGuid():N}@example.com", UserPassword, AppRoles.Cashier);

        var paths = new[]
        {
            "/CRM/Leads/Create",
            "/CRM/Opportunities/Create",
            "/CRM/Activities/Create",
            "/CRM/FollowUps/Create"
        };

        foreach (var path in paths)
        {
            var (status, html) = await GetHtmlAsync(client, path);

            Assert.Equal(HttpStatusCode.OK, status);

            var select = SelectHtml(html, "AssignedTo");
            Assert.Contains("(Unassigned)", select);
            Assert.Contains("Rep One", select);
            Assert.DoesNotContain("Retired Rep", select);
            Assert.DoesNotContain("Cashier Person", select);
            Assert.Equal(rep.Id, SelectedOptionValue(select));
        }
    }

    // ------------------------------------------------------------------
    // Create: blank means Unassigned; invalid owners rejected
    // ------------------------------------------------------------------

    [Fact]
    public async Task Blank_Posted_Owner_Saves_Unassigned_On_All_Four_Create_Forms()
    {
        var token = Guid.NewGuid().ToString("N");
        var customerId = await CustomerIdAsync(DemoCustomerCode);
        var leadStatusId = await LookupIdAsync(db => db.LeadStatuses.Where(s => s.Name == "New").Select(s => s.LeadStatusID));
        var stageId = await LookupIdAsync(db => db.OpportunityStages.Where(s => s.Name == "Qualified").Select(s => s.OpportunityStageID));
        var typeId = await LookupIdAsync(db => db.ActivityTypes.Where(t => t.Name == "Call").Select(t => t.ActivityTypeID));

        // Lead
        var leadResponse = await PostFormAsync(
            "/CRM/Leads/Create",
            await GetAntiforgeryTokenAsync("/CRM/Leads/Create"),
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("LeadName", $"Blank Owner Lead {token}"),
            ("LeadStatusId", leadStatusId.ToString()),
            ("AssignedTo", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, leadResponse.StatusCode);
        Assert.Null((await SingleLeadAsync($"Blank Owner Lead {token}")).AssignedTo);

        // Opportunity
        var opportunityResponse = await PostFormAsync(
            "/CRM/Opportunities/Create",
            await GetAntiforgeryTokenAsync("/CRM/Opportunities/Create"),
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", $"Blank Owner Deal {token}"),
            ("OpportunityStageId", stageId.ToString()),
            ("EstimatedValue", "1000"),
            ("AssignedTo", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, opportunityResponse.StatusCode);
        Db.ChangeTracker.Clear();
        Assert.Null((await Db.Opportunities.SingleAsync(o => o.Name == $"Blank Owner Deal {token}")).AssignedTo);

        // Activity
        var activityResponse = await PostFormAsync(
            "/CRM/Activities/Create",
            await GetAntiforgeryTokenAsync("/CRM/Activities/Create"),
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", typeId.ToString()),
            ("Subject", $"Blank Owner Activity {token}"),
            ("ActivityDate", "2027-03-01T10:30"),
            ("IsCompleted", "false"),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, activityResponse.StatusCode);
        Db.ChangeTracker.Clear();
        Assert.Null((await Db.Activities.SingleAsync(a => a.Subject == $"Blank Owner Activity {token}")).AssignedTo);

        // Follow-up
        var followUpResponse = await PostFormAsync(
            "/CRM/FollowUps/Create",
            await GetAntiforgeryTokenAsync("/CRM/FollowUps/Create"),
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", BusinessTime.Today.AddDays(2).ToString("yyyy-MM-dd")),
            ("Notes", $"Blank Owner FollowUp {token}"),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, followUpResponse.StatusCode);
        Db.ChangeTracker.Clear();
        Assert.Null((await Db.FollowUps.SingleAsync(f => f.Notes == $"Blank Owner FollowUp {token}")).AssignedTo);
    }

    [Fact]
    public async Task Create_Rejects_Inactive_Ineligible_And_Unknown_Owners()
    {
        var inactive = await CreateUserAsync(
            "Inactive Rep", $"inactive-{Guid.NewGuid():N}@example.com", UserPassword, AppRoles.CrmUser);
        await DeactivateAsync(inactive.Id);

        var cashier = await CreateUserAsync(
            "Cashier User", $"cashier-{Guid.NewGuid():N}@example.com", UserPassword, AppRoles.Cashier);

        var leadStatusId = await LookupIdAsync(db => db.LeadStatuses.Where(s => s.Name == "New").Select(s => s.LeadStatusID));
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads/Create");

        var candidates = new[] { inactive.Id, cashier.Id, "no-such-user-id" };

        foreach (var candidate in candidates)
        {
            var name = $"Rejected Owner {candidate}";
            var response = await PostFormAsync(
                "/CRM/Leads/Create",
                token,
                ("IdempotencyKey", Guid.NewGuid().ToString()),
                ("LeadName", name),
                ("LeadStatusId", leadStatusId.ToString()),
                ("AssignedTo", candidate));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Choose someone from the list.", html);

            Db.ChangeTracker.Clear();
            Assert.False(await Db.Leads.AnyAsync(lead => lead.LeadName == name));
        }
    }

    // ------------------------------------------------------------------
    // Reassignment and deactivated owners
    // ------------------------------------------------------------------

    [Fact]
    public async Task Reassignment_By_Another_Crm_Full_User_Persists_And_Shows_The_New_Owner()
    {
        var (repAClient, repA) = await SignInAsNewUserAsync("Rep Alpha", AppRoles.CrmUser);
        using var a = repAClient;
        var (repBClient, repB) = await SignInAsNewUserAsync("Rep Beta", AppRoles.Sales);
        using var b = repBClient;

        var leadName = $"Reassign Lead {Guid.NewGuid():N}";
        var leadStatusId = await LookupIdAsync(db => db.LeadStatuses.Where(s => s.Name == "New").Select(s => s.LeadStatusID));

        await CreateLeadAsync(a, leadName, leadStatusId, repA.Id);
        // Consume the create flash message so the later "mine" assertion only sees rows.
        _ = await GetHtmlAsync(a, "/CRM/Leads");

        var lead = await SingleLeadAsync(leadName);
        Assert.Equal(repA.Id, lead.AssignedTo);

        var editToken = await GetAntiforgeryTokenAsync(b, $"/CRM/Leads/Edit/{lead.LeadID}");
        var response = await PostFormAsync(
            b,
            $"/CRM/Leads/Edit/{lead.LeadID}",
            editToken,
            ("LeadName", leadName),
            ("LeadStatusId", leadStatusId.ToString()),
            ("AssignedTo", repB.Id));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(repB.Id, (await SingleLeadAsync(leadName)).AssignedTo);

        var (status, html) = await GetHtmlAsync(b, "/CRM/Leads?mine=true");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(leadName, html);
        Assert.Contains("Rep Beta", html);
        Assert.DoesNotContain("Rep Alpha", html);

        var (_, oldOwnerHtml) = await GetHtmlAsync(a, "/CRM/Leads?mine=true");
        Assert.DoesNotContain(leadName, oldOwnerHtml);
    }

    [Fact]
    public async Task Deactivated_Owner_Stays_Selected_On_Edit_And_Is_Shown_On_Lists()
    {
        var (repClient, rep) = await SignInAsNewUserAsync("Gone Rep", AppRoles.CrmUser);
        using var repSession = repClient;

        var leadName = $"Deactivated Owner Lead {Guid.NewGuid():N}";
        var leadStatusId = await LookupIdAsync(db => db.LeadStatuses.Where(s => s.Name == "New").Select(s => s.LeadStatusID));
        await CreateLeadAsync(repClient, leadName, leadStatusId, rep.Id);

        var inactive = await CreateUserAsync(
            "Other Inactive", $"other-inactive-{Guid.NewGuid():N}@example.com", UserPassword, AppRoles.CrmUser);
        await DeactivateAsync(inactive.Id);
        await DeactivateAsync(rep.Id);

        var lead = await SingleLeadAsync(leadName);

        // Lists keep showing the name of a deactivated owner.
        var (listStatus, listHtml) = await GetHtmlAsync("/CRM/Leads");
        Assert.Equal(HttpStatusCode.OK, listStatus);
        Assert.Contains("Gone Rep", listHtml);

        // Edit keeps the deactivated owner as a selected "(no longer active)" option.
        var (editStatus, editHtml) = await GetHtmlAsync($"/CRM/Leads/Edit/{lead.LeadID}");
        Assert.Equal(HttpStatusCode.OK, editStatus);
        var select = SelectHtml(editHtml, "AssignedTo");
        Assert.Contains("Gone Rep (no longer active)", select);
        Assert.Equal(rep.Id, SelectedOptionValue(select));

        // Saving other fields without changing the owner is allowed.
        var editToken = await GetAntiforgeryTokenAsync($"/CRM/Leads/Edit/{lead.LeadID}");
        var keepResponse = await PostFormAsync(
            $"/CRM/Leads/Edit/{lead.LeadID}",
            editToken,
            ("LeadName", $"{leadName} updated"),
            ("LeadStatusId", leadStatusId.ToString()),
            ("AssignedTo", rep.Id));

        Assert.Equal(HttpStatusCode.Redirect, keepResponse.StatusCode);
        Db.ChangeTracker.Clear();
        var updated = await SingleLeadAsync($"{leadName} updated");
        Assert.Equal(rep.Id, updated.AssignedTo);

        // Assigning a different inactive user is still rejected.
        var rejectResponse = await PostFormAsync(
            $"/CRM/Leads/Edit/{lead.LeadID}",
            await GetAntiforgeryTokenAsync($"/CRM/Leads/Edit/{lead.LeadID}"),
            ("LeadName", $"{leadName} changed again"),
            ("LeadStatusId", leadStatusId.ToString()),
            ("AssignedTo", inactive.Id));

        Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);
        Assert.Contains("Choose someone from the list.", await rejectResponse.Content.ReadAsStringAsync());

        Db.ChangeTracker.Clear();
        Assert.Equal(rep.Id, (await SingleLeadAsync($"{leadName} updated")).AssignedTo);
    }

    // ------------------------------------------------------------------
    // "Mine" filters and global counts
    // ------------------------------------------------------------------

    [Fact]
    public async Task Mine_Filters_Narrow_Rows_While_Counts_Stay_Global()
    {
        var (repAClient, repA) = await SignInAsNewUserAsync("Rep Alpha", AppRoles.CrmUser);
        using var a = repAClient;
        var (repBClient, repB) = await SignInAsNewUserAsync("Rep Beta", AppRoles.CrmUser);
        using var b = repBClient;

        var token = Guid.NewGuid().ToString("N");
        var customerId = await CustomerIdAsync(DemoCustomerCode);
        var leadStatusId = await LookupIdAsync(db => db.LeadStatuses.Where(s => s.Name == "New").Select(s => s.LeadStatusID));
        var stageId = await LookupIdAsync(db => db.OpportunityStages.Where(s => s.Name == "Qualified").Select(s => s.OpportunityStageID));
        var typeId = await LookupIdAsync(db => db.ActivityTypes.Where(t => t.Name == "Call").Select(t => t.ActivityTypeID));

        var leadA = $"Mine Lead A {token}";
        var leadB = $"Mine Lead B {token}";
        await CreateLeadAsync(a, leadA, leadStatusId, repA.Id);
        await CreateLeadAsync(b, leadB, leadStatusId, repB.Id);

        var due = BusinessTime.Today.AddDays(3).ToString("yyyy-MM-dd");
        var followA = $"Mine FollowUp A {token}";
        var followB = $"Mine FollowUp B {token}";
        await CreateFollowUpAsync(a, followA, due, customerId, repA.Id);
        await CreateFollowUpAsync(b, followB, due, customerId, repB.Id);

        var dealA = $"Mine Deal A {token}";
        var dealB = $"Mine Deal B {token}";
        await CreateOpportunityAsync(a, dealA, customerId, stageId, repA.Id);
        await CreateOpportunityAsync(b, dealB, customerId, stageId, repB.Id);

        var activityA = $"Mine Activity A {token}";
        var activityB = $"Mine Activity B {token}";
        await CreateActivityAsync(a, activityA, typeId, customerId, repA.Id);
        await CreateActivityAsync(b, activityB, typeId, customerId, repB.Id);

        // Leads: rows narrow, the "All" count stays global, and the toggle is checked.
        var (_, allLeadsHtml) = await GetHtmlAsync(a, "/CRM/Leads");
        var globalLeadCount = PillCount(allLeadsHtml, "All");
        Assert.Contains(leadA, allLeadsHtml);
        Assert.Contains(leadB, allLeadsHtml);

        var (_, mineLeadsHtml) = await GetHtmlAsync(a, "/CRM/Leads?mine=true");
        Assert.Contains(leadA, mineLeadsHtml);
        Assert.Contains("Rep Alpha", mineLeadsHtml);
        Assert.DoesNotContain(leadB, mineLeadsHtml);
        Assert.Equal(globalLeadCount, PillCount(mineLeadsHtml, "All"));
        Assert.True(MineCheckboxIsChecked(mineLeadsHtml));

        // Follow-ups: rows narrow, the status counts stay global.
        var (_, allFollowUpsHtml) = await GetHtmlAsync(a, "/CRM/FollowUps");
        var globalPending = PillCount(allFollowUpsHtml, "Pending");
        var globalOverdue = PillCount(allFollowUpsHtml, "Overdue");
        var globalCompleted = PillCount(allFollowUpsHtml, "Completed");
        var globalAll = PillCount(allFollowUpsHtml, "All");

        var (_, mineFollowUpsHtml) = await GetHtmlAsync(a, "/CRM/FollowUps?status=all&mine=true");
        Assert.Contains(followA, mineFollowUpsHtml);
        Assert.Contains("Rep Alpha", mineFollowUpsHtml);
        Assert.DoesNotContain(followB, mineFollowUpsHtml);
        Assert.Equal(globalPending, PillCount(mineFollowUpsHtml, "Pending"));
        Assert.Equal(globalOverdue, PillCount(mineFollowUpsHtml, "Overdue"));
        Assert.Equal(globalCompleted, PillCount(mineFollowUpsHtml, "Completed"));
        Assert.Equal(globalAll, PillCount(mineFollowUpsHtml, "All"));
        Assert.True(MineCheckboxIsChecked(mineFollowUpsHtml));

        // Opportunities: the board only shows the current user's card, with its owner line.
        var (_, mineDealsHtml) = await GetHtmlAsync(a, "/CRM/Opportunities?mine=true");
        Assert.Contains(dealA, mineDealsHtml);
        Assert.Contains("Rep Alpha", mineDealsHtml);
        Assert.DoesNotContain(dealB, mineDealsHtml);

        // Activities: the list only shows the current user's row, with the owner column.
        var (_, mineActivitiesHtml) = await GetHtmlAsync(a, "/CRM/Activities?mine=true");
        Assert.Contains(activityA, mineActivitiesHtml);
        Assert.Contains("Rep Alpha", mineActivitiesHtml);
        Assert.DoesNotContain(activityB, mineActivitiesHtml);
    }

    [Fact]
    public async Task FollowUp_Completion_Redirect_Preserves_Status_Mine_And_Search()
    {
        var (client, rep) = await SignInAsNewUserAsync("Filter Saver", AppRoles.CrmUser);
        using var _ = client;

        var token = Guid.NewGuid().ToString("N");
        var notes = $"Preserve filters {token}";
        var customerId = await CustomerIdAsync(DemoCustomerCode);

        await CreateFollowUpAsync(
            client,
            notes,
            BusinessTime.Today.AddDays(2).ToString("yyyy-MM-dd"),
            customerId,
            rep.Id);

        Db.ChangeTracker.Clear();
        var followUp = await Db.FollowUps.SingleAsync(f => f.Notes == notes);

        var search = $"Preserve {token}";
        var pagePath = $"/CRM/FollowUps?status=pending&mine=true&search={Uri.EscapeDataString(search)}";
        var antiforgery = await GetAntiforgeryTokenAsync(client, pagePath);

        var response = await PostFormAsync(
            client,
            $"/CRM/FollowUps/SetCompleted/{followUp.FollowUpID}",
            antiforgery,
            ("completed", "true"),
            ("status", "pending"),
            ("mine", "true"),
            ("search", search));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.OriginalString;
        Assert.StartsWith("/CRM/FollowUps", location);
        Assert.Contains("status=pending", location);
        Assert.Contains("mine=true", location);

        var query = QueryHelpers.ParseQuery(new Uri("http://localhost" + location).Query);
        Assert.Equal("pending", query["status"].ToString());
        Assert.Equal("true", query["mine"].ToString());
        Assert.Equal(search, query["search"].ToString());

        Db.ChangeTracker.Clear();
        Assert.True((await Db.FollowUps.SingleAsync(f => f.FollowUpID == followUp.FollowUpID)).IsCompleted);
    }

    // ------------------------------------------------------------------
    // Notification bell
    // ------------------------------------------------------------------

    [Fact]
    public async Task Bell_Shows_Due_And_Overdue_FollowUps_Only_For_Crm_Full_Users()
    {
        var (crmClient, rep) = await SignInAsNewUserAsync("Bell Rep", AppRoles.CrmUser);
        using var crm = crmClient;

        var token = Guid.NewGuid().ToString("N");
        var overdueNotes = $"Overdue bell {token}";
        var dueNotes = $"Due today bell {token}";
        var customerId = await CustomerIdAsync(DemoCustomerCode);

        Db.ChangeTracker.Clear();
        var customer = await Db.Customers.SingleAsync(c => c.CustomerID == customerId);
        var expectedContext = $"Customer: {customer.FirstName} {customer.LastName}".Trim();

        Db.FollowUps.Add(FollowUp.CreateHistorical(
            BusinessTime.Today.AddDays(-1),
            overdueNotes,
            customerId: customerId,
            assignedTo: rep.Id));
        Db.FollowUps.Add(FollowUp.Create(
            BusinessTime.Today,
            dueNotes,
            customerId: customerId,
            assignedTo: rep.Id));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (crmStatus, crmHtml) = await GetHtmlAsync(crm, "/Modules");
        Assert.Equal(HttpStatusCode.OK, crmStatus);
        Assert.Contains("erp-bell__badge is-overdue", crmHtml);
        Assert.Contains(">2</span>", crmHtml);
        Assert.Contains(overdueNotes, crmHtml);
        Assert.Contains(dueNotes, crmHtml);
        Assert.True(crmHtml.IndexOf(overdueNotes, StringComparison.Ordinal)
            < crmHtml.IndexOf(dueNotes, StringComparison.Ordinal));
        Assert.Contains("1 day overdue", crmHtml);
        Assert.Contains("Due today", crmHtml);
        Assert.Contains(expectedContext, crmHtml);
        Assert.Contains("See all my follow-ups", crmHtml);
        Assert.Contains("/CRM/FollowUps/Edit/", crmHtml);

        // A CRM-full user with nothing due gets a quiet bell.
        var (_, emptyCrmHtml) = await GetHtmlAsync("/Modules");
        Assert.Contains("erp-bell", emptyCrmHtml);
        Assert.DoesNotContain("erp-bell__badge", emptyCrmHtml);
        Assert.Contains("You're all caught up.", emptyCrmHtml);

        // A user without CRM access gets a quiet bell even when they own no CRM work.
        var (cashierClient, _) = await SignInAsNewUserAsync("Quiet Cashier", AppRoles.Cashier);
        using var cashier = cashierClient;

        var (cashierStatus, cashierHtml) = await GetHtmlAsync(cashier, "/Modules");
        Assert.Equal(HttpStatusCode.OK, cashierStatus);
        Assert.Contains("erp-bell", cashierHtml);
        Assert.DoesNotContain("erp-bell__badge", cashierHtml);
        Assert.DoesNotContain("See all my follow-ups", cashierHtml);
        Assert.DoesNotContain(overdueNotes, cashierHtml);
        Assert.DoesNotContain(dueNotes, cashierHtml);
    }

    [Fact]
    public async Task Bell_Caps_The_Badge_At_Nine_Plus_And_Lists_Only_The_Five_Oldest()
    {
        var (client, rep) = await SignInAsNewUserAsync("Busy Rep", AppRoles.CrmUser);
        using var _ = client;

        var token = Guid.NewGuid().ToString("N");

        Db.ChangeTracker.Clear();
        for (var index = 0; index < 10; index++)
        {
            Db.FollowUps.Add(FollowUp.CreateHistorical(
                BusinessTime.Today.AddDays(-(index + 1)),
                $"Busy bell {token} #{index}",
                assignedTo: rep.Id));
        }

        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (status, html) = await GetHtmlAsync(client, "/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("erp-bell__badge is-overdue", html);
        Assert.Contains(">9+</span>", WebUtility.HtmlDecode(html));
        Assert.Contains("and 5 more", html);
        Assert.Equal(5, Regex.Matches(html, "erp-bell__title").Count);
        Assert.Contains($"Busy bell {token} #9", html);
        Assert.DoesNotContain($"Busy bell {token} #0", html);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private async Task<(HttpClient Client, ApplicationUser User)> SignInAsNewUserAsync(
        string fullName,
        string role)
    {
        var prefix = role.Replace(" ", "-").ToLowerInvariant();
        var email = $"{prefix}-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync(fullName, email, UserPassword, role);

        var client = CreateClient();
        await SignInAsync(client, email, UserPassword);
        return (client, user);
    }

    private async Task DeactivateAsync(string userId)
    {
        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId);
        Assert.NotNull(user);
        await userManager.SetLockoutEnabledAsync(user!, true);
        await userManager.SetLockoutEndDateAsync(user!, DateTimeOffset.MaxValue);
        Db.ChangeTracker.Clear();
    }

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
            .SingleAsync();
    }

    private async Task<int> LookupIdAsync(Func<ApplicationDbContext, IQueryable<int>> query)
    {
        Db.ChangeTracker.Clear();
        return await query(Db).SingleAsync();
    }

    private async Task<Lead> SingleLeadAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.Leads.SingleAsync(lead => lead.LeadName == name);
    }

    private async Task CreateLeadAsync(HttpClient client, string name, int statusId, string? assignedTo)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/CRM/Leads/Create");
        var response = await PostFormAsync(
            client,
            "/CRM/Leads/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("LeadName", name),
            ("LeadStatusId", statusId.ToString()),
            ("AssignedTo", assignedTo));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task CreateFollowUpAsync(
        HttpClient client,
        string notes,
        string dueDate,
        int customerId,
        string? assignedTo)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/CRM/FollowUps/Create");
        var response = await PostFormAsync(
            client,
            "/CRM/FollowUps/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", dueDate),
            ("Notes", notes),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", assignedTo));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task CreateOpportunityAsync(
        HttpClient client,
        string name,
        int customerId,
        int stageId,
        string? assignedTo)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/CRM/Opportunities/Create");
        var response = await PostFormAsync(
            client,
            "/CRM/Opportunities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", name),
            ("OpportunityStageId", stageId.ToString()),
            ("EstimatedValue", "12345"),
            ("AssignedTo", assignedTo));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task CreateActivityAsync(
        HttpClient client,
        string subject,
        int typeId,
        int customerId,
        string? assignedTo)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/CRM/Activities/Create");
        var response = await PostFormAsync(
            client,
            "/CRM/Activities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", typeId.ToString()),
            ("Subject", subject),
            ("ActivityDate", "2027-03-01T10:30"),
            ("IsCompleted", "false"),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", assignedTo));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static string SelectHtml(string html, string name)
    {
        var match = Regex.Match(
            html,
            $"<select[^>]*\\bname=\"{Regex.Escape(name)}\"[^>]*>(?<body>.*?)</select>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"No <select name=\"{name}\"> rendered.");
        return match.Groups["body"].Value;
    }

    private static string SelectedOptionValue(string selectHtml)
    {
        var option = Regex.Match(
            selectHtml,
            "<option\\b[^>]*\\bselected\\b[^>]*>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);

        Assert.True(option.Success, "No selected <option> rendered.");

        var value = Regex.Match(option.Value, "value=\"(?<value>[^\"]*)\"", RegexOptions.IgnoreCase);
        Assert.True(value.Success, "The selected <option> has no value.");
        return WebUtility.HtmlDecode(value.Groups["value"].Value);
    }

    private static int PillCount(string html, string label)
    {
        var match = Regex.Match(
            html,
            $"{Regex.Escape(label)}\\s*<span class=\"filter-pill__count\">(?<count>\\d+)</span>",
            RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"No filter pill for \"{label}\".");
        return int.Parse(match.Groups["count"].Value);
    }

    private static bool MineCheckboxIsChecked(string html) =>
        Regex.IsMatch(
            html,
            "<input[^>]*\\bname=\"mine\"[^>]*\\bchecked\\b",
            RegexOptions.IgnoreCase);
}
