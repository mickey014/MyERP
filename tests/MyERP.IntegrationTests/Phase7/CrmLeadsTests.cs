using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase7;

/// <summary>Phase 7: the CRM lead pipeline and the customer profile's Leads tab.</summary>
public class CrmLeadsTests : IntegrationTestBase
{
    public CrmLeadsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task<int> LeadIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.Leads
            .Where(lead => lead.LeadName == name)
            .Select(lead => lead.LeadID)
            .SingleAsync();
    }

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
            .SingleAsync();
    }

    private async Task<int> StatusIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.LeadStatuses
            .Where(status => status.Name == name)
            .Select(status => status.LeadStatusID)
            .SingleAsync();
    }

    private async Task<int> SourceIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.LeadSources
            .Where(source => source.Name == name)
            .Select(source => source.LeadSourceID)
            .SingleAsync();
    }

    [Fact]
    public async Task Leads_Page_Lists_Seeded_Leads_And_Pipeline_Chips()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Leads");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Add Lead", html);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("Acme Trading", html);
        Assert.Contains("Carlo Mendoza", html);
        Assert.Contains("Bayanihan Foods", html);

        // The chips come from the statuses table, so every stage is present.
        Assert.Contains("New", html);
        Assert.Contains("Contacted", html);
        Assert.Contains("Qualified", html);
        Assert.Contains("Unqualified", html);
        Assert.Contains("Converted", html);
        Assert.Contains("Lost", html);
        Assert.Contains("filter-pill__count", html);
    }

    [Fact]
    public async Task Search_Narrows_The_List_By_Name_Email_Or_Phone()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Leads?search=acme");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Acme Trading", html);
        Assert.DoesNotContain("Maria Santos", html);
        Assert.DoesNotContain("Carlo Mendoza", html);
    }

    [Fact]
    public async Task Status_Filter_Shows_Only_Leads_In_That_Stage()
    {
        var qualifiedId = await StatusIdAsync("Qualified");

        var (status, html) = await GetHtmlAsync($"/CRM/Leads?statusId={qualifiedId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Maria Santos", html);
        Assert.DoesNotContain("Acme Trading", html);
        Assert.DoesNotContain("Carlo Mendoza", html);
    }

    [Fact]
    public async Task Create_Page_Offers_Statuses_And_Sources()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Leads/Create");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Add Lead", html);
        Assert.Contains("name=\"LeadStatusId\"", html);
        Assert.Contains("New", html);
        Assert.Contains("Website", html);
        Assert.Contains("Referral", html);
        Assert.Contains("IdempotencyKey", html);
    }

    [Fact]
    public async Task Creating_A_Lead_Persists_It_And_Redirects_To_The_List()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads/Create");
        var key = Guid.NewGuid();
        var newStatusId = await StatusIdAsync("New");
        var websiteId = await SourceIdAsync("Website");

        var response = await PostFormAsync(
            "/CRM/Leads/Create",
            token,
            ("IdempotencyKey", key.ToString()),
            ("LeadName", "Dana Lim"),
            ("Email", "dana@example.com"),
            ("Phone", "0917-555-0001"),
            ("LeadStatusId", newStatusId.ToString()),
            ("LeadSourceId", websiteId.ToString()),
            ("EstimatedValue", "42000"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Leads", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Leads.SingleOrDefaultAsync(lead => lead.LeadName == "Dana Lim");

        Assert.NotNull(created);
        Assert.Equal("dana@example.com", created!.Email);
        Assert.Equal("0917-555-0001", created.Phone);
        Assert.Equal(newStatusId, created.LeadStatusID);
        Assert.Equal(websiteId, created.LeadSourceID);
        Assert.Equal(42000m, created.EstimatedValue);
    }

    [Fact]
    public async Task Creating_A_Lead_Without_A_Name_Shows_The_Form_Again()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads/Create");
        var newStatusId = await StatusIdAsync("New");
        var before = await Db.Leads.CountAsync();

        var response = await PostFormAsync(
            "/CRM/Leads/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("LeadName", ""),
            ("LeadStatusId", newStatusId.ToString()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.Leads.CountAsync());
    }

    [Fact]
    public async Task Replayed_Lead_Create_Adds_Only_One_Row()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads/Create");
        var key = Guid.NewGuid();
        var newStatusId = await StatusIdAsync("New");

        var first = await PostFormAsync(
            "/CRM/Leads/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("LeadName", "Replay Lead"),
            ("LeadStatusId", newStatusId.ToString()));

        var second = await PostFormAsync(
            "/CRM/Leads/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("LeadName", "Replay Lead"),
            ("LeadStatusId", newStatusId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Leads.CountAsync(lead => lead.LeadName == "Replay Lead"));
    }

    [Fact]
    public async Task Creating_A_Lead_From_A_Customer_Profile_Links_And_Returns_There()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-002");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Leads/Create?customerId={customerId}");
        var newStatusId = await StatusIdAsync("New");

        var response = await PostFormAsync(
            "/CRM/Leads/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("LeadName", "Profile Lead"),
            ("LeadStatusId", newStatusId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            $"/CRM/Customers/Details/{customerId}",
            response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var lead = await Db.Leads.SingleAsync(l => l.LeadName == "Profile Lead");
        Assert.Equal(customerId, lead.CustomerID);
    }

    [Fact]
    public async Task Editing_A_Lead_Persists_The_Changes()
    {
        var id = await LeadIdAsync("Carlo Mendoza");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Leads/Edit/{id}");
        var qualifiedId = await StatusIdAsync("Qualified");
        var referralId = await SourceIdAsync("Referral");

        var response = await PostFormAsync(
            $"/CRM/Leads/Edit/{id}",
            token,
            ("LeadName", "Carlo Mendoza Jr"),
            ("Email", "carlo@example.com"),
            ("Phone", "0917-222-0002"),
            ("LeadStatusId", qualifiedId.ToString()),
            ("LeadSourceId", referralId.ToString()),
            ("EstimatedValue", "31000"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Leads", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var lead = await Db.Leads.SingleAsync(l => l.LeadID == id);
        Assert.Equal("Carlo Mendoza Jr", lead.LeadName);
        Assert.Equal("carlo@example.com", lead.Email);
        Assert.Equal(qualifiedId, lead.LeadStatusID);
        Assert.Equal(referralId, lead.LeadSourceID);
        Assert.Equal(31000m, lead.EstimatedValue);
    }

    [Fact]
    public async Task Converting_An_Unlinked_Lead_Creates_A_Customer_And_Redirects_To_The_Profile()
    {
        var id = await LeadIdAsync("Acme Trading");
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads");
        var before = await Db.Customers.CountAsync();

        var response = await PostFormAsync(
            $"/CRM/Leads/Convert/{id}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location?.OriginalString ?? string.Empty;
        Assert.StartsWith("/CRM/Customers/Details/", location);

        Db.ChangeTracker.Clear();
        var converted = await Db.Leads.SingleAsync(lead => lead.LeadID == id);
        var convertedStatusId = await StatusIdAsync("Converted");

        Assert.Equal(convertedStatusId, converted.LeadStatusID);
        Assert.NotNull(converted.CustomerID);
        Assert.Equal(before + 1, await Db.Customers.CountAsync());

        var customer = await Db.Customers.SingleAsync(c => c.CustomerID == converted.CustomerID);
        Assert.Equal("Acme", customer.FirstName);
        Assert.Equal("Trading", customer.LastName);
        Assert.Equal(location, $"/CRM/Customers/Details/{customer.CustomerID}");
    }

    [Fact]
    public async Task Converting_A_Profile_Linked_Lead_Reuses_Its_Customer()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");
        var id = await LeadIdAsync("Maria Santos");
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads");
        var before = await Db.Customers.CountAsync();

        var response = await PostFormAsync(
            $"/CRM/Leads/Convert/{id}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            $"/CRM/Customers/Details/{customerId}",
            response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var converted = await Db.Leads.SingleAsync(lead => lead.LeadID == id);
        Assert.Equal(customerId, converted.CustomerID);
        Assert.Equal(await StatusIdAsync("Converted"), converted.LeadStatusID);
        Assert.Equal(before, await Db.Customers.CountAsync());
    }

    [Fact]
    public async Task Replayed_Convert_Does_Not_Create_A_Second_Customer()
    {
        var id = await LeadIdAsync("Acme Trading");
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads");
        var key = Guid.NewGuid();
        var before = await Db.Customers.CountAsync();

        var first = await PostFormAsync(
            $"/CRM/Leads/Convert/{id}", token,
            ("IdempotencyKey", key.ToString()));

        var second = await PostFormAsync(
            $"/CRM/Leads/Convert/{id}", token,
            ("IdempotencyKey", key.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(before + 1, await Db.Customers.CountAsync());
    }

    [Fact]
    public async Task Converting_A_Single_Word_Lead_Is_Refused()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Leads/Create");
        var newStatusId = await StatusIdAsync("New");
        var createKey = Guid.NewGuid();

        await PostFormAsync(
            "/CRM/Leads/Create", token,
            ("IdempotencyKey", createKey.ToString()),
            ("LeadName", "Solo"),
            ("LeadStatusId", newStatusId.ToString()));

        var id = await LeadIdAsync("Solo");
        var before = await Db.Customers.CountAsync();

        var response = await PostFormAsync(
            $"/CRM/Leads/Convert/{id}",
            await GetAntiforgeryTokenAsync("/CRM/Leads"),
            ("IdempotencyKey", Guid.NewGuid().ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Leads", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var lead = await Db.Leads.SingleAsync(l => l.LeadID == id);
        Assert.Equal(newStatusId, lead.LeadStatusID);
        Assert.Null(lead.CustomerID);
        Assert.Equal(before, await Db.Customers.CountAsync());
    }

    [Fact]
    public async Task Customer_Profile_Leads_Tab_Shows_Linked_Leads_And_A_New_Lead_Link()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        var (status, html) = await GetHtmlAsync($"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("tab-leads", html);
        Assert.Contains("New Lead", html);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("Qualified", html);
    }

    [Fact]
    public async Task Customer_Profile_Create_Lead_Page_Prefills_From_The_Customer()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        var (status, html) = await GetHtmlAsync($"/CRM/Leads/Create?customerId={customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("Captured for a customer", html);
        Assert.Contains($"value=\"{customerId}\"", html);
    }

    [Fact]
    public async Task Dashboard_Open_Leads_Counts_Everything_Except_Converted_And_Lost()
    {
        Db.ChangeTracker.Clear();
        var openLeads = await Db.Leads.CountAsync(lead =>
            lead.LeadStatus.Name != "Converted" && lead.LeadStatus.Name != "Lost");

        var (status, html) = await GetHtmlAsync("/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Open Leads", html);
        Assert.Contains(openLeads.ToString("N0"), html);
    }
}
