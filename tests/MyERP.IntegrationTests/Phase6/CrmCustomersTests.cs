using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase6;

/// <summary>Phase 6: the CRM customers list, profile, notes, and dashboard.</summary>
public class CrmCustomersTests : IntegrationTestBase
{
    public CrmCustomersTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
            .SingleAsync();
    }

    [Fact]
    public async Task Customers_Page_Lists_Seeded_Customers()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Customers");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("Juan Dela Cruz", html);
        Assert.Contains("Add Customer", html);
    }

    [Fact]
    public async Task Creating_A_Customer_Persists_It_And_Redirects_To_The_List()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Customers/Create");
        var key = Guid.NewGuid();

        var response = await PostFormAsync(
            "/CRM/Customers/Create",
            token,
            ("IdempotencyKey", key.ToString()),
            ("FirstName", "Ana"),
            ("LastName", "Reyes"),
            ("CompanyName", "Reyes Trading"),
            ("Email", "ana@example.com"),
            ("Phone", "0922-000-0003"),
            ("Address", "5 Market St"),
            ("City", "Cebu"),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Customers", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Customers.SingleOrDefaultAsync(c => c.FirstName == "Ana");

        Assert.NotNull(created);
        Assert.Equal("Reyes", created!.LastName);
        Assert.Equal("Reyes Trading", created.CompanyName);
        Assert.Equal("ana@example.com", created.Email);
        Assert.Equal("Cebu", created.City);
        Assert.True(created.IsActive);
    }

    [Fact]
    public async Task Creating_A_Customer_Without_A_Name_Shows_The_Form_Again()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Customers/Create");
        var before = await Db.Customers.CountAsync();

        var response = await PostFormAsync(
            "/CRM/Customers/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("FirstName", "Ana"),
            ("LastName", ""),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("required", html, StringComparison.OrdinalIgnoreCase);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.Customers.CountAsync());
    }

    [Fact]
    public async Task Replayed_Customer_Create_Adds_Only_One_Row()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Customers/Create");
        var key = Guid.NewGuid();

        var first = await PostFormAsync(
            "/CRM/Customers/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("FirstName", "Replay"),
            ("LastName", "Customer"),
            ("IsActive", "true"));

        var second = await PostFormAsync(
            "/CRM/Customers/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("FirstName", "Replay"),
            ("LastName", "Customer"),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Customers.CountAsync(c => c.FirstName == "Replay"));
    }

    [Fact]
    public async Task Editing_A_Customer_Persists_The_Changes()
    {
        var id = await CustomerIdAsync("CUST-DEMO-001");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Customers/Edit/{id}");

        var response = await PostFormAsync(
            $"/CRM/Customers/Edit/{id}",
            token,
            ("FirstName", "Maria"),
            ("LastName", "Santos-Cruz"),
            ("CompanyName", "Santos Sari-Sari"),
            ("Email", "maria@example.com"),
            ("Phone", "0917-000-0001"),
            ("Address", "12 Mabini St"),
            ("City", "Manila"),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Customers", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var customer = await Db.Customers.SingleAsync(c => c.CustomerID == id);
        Assert.Equal("Santos-Cruz", customer.LastName);
        Assert.Equal("Santos Sari-Sari", customer.CompanyName);
        Assert.Equal("Manila", customer.City);
    }

    [Fact]
    public async Task Deactivating_And_Activating_A_Customer_Toggles_The_Flag()
    {
        var id = await CustomerIdAsync("CUST-DEMO-002");
        var token = await GetAntiforgeryTokenAsync("/CRM/Customers");

        var deactivated = await PostFormAsync(
            $"/CRM/Customers/Deactivate/{id}", token);

        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.False((await Db.Customers.SingleAsync(c => c.CustomerID == id)).IsActive);

        var activated = await PostFormAsync(
            $"/CRM/Customers/Activate/{id}", token);

        Assert.Equal(HttpStatusCode.Redirect, activated.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.True((await Db.Customers.SingleAsync(c => c.CustomerID == id)).IsActive);
    }

    [Fact]
    public async Task Profile_Shows_Purchase_History_From_The_Shared_Sales_Table()
    {
        var id = await CustomerIdAsync("CUST-DEMO-001");

        var (status, html) = await GetHtmlAsync($"/CRM/Customers/Details/{id}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("INV-DEMO-0001", html);

        // 2 × Cola (65.00) + 3 × Chips (20.00) = 190.00.
        Assert.Contains("190.00", html);
    }

    [Fact]
    public async Task Adding_A_Note_Is_Idempotent()
    {
        var id = await CustomerIdAsync("CUST-DEMO-001");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Customers/Details/{id}");
        var key = Guid.NewGuid();

        var first = await PostFormAsync(
            $"/CRM/Customers/AddNote/{id}", token,
            ("IdempotencyKey", key.ToString()),
            ("Note", "Called about the next delivery"));

        var second = await PostFormAsync(
            $"/CRM/Customers/AddNote/{id}", token,
            ("IdempotencyKey", key.ToString()),
            ("Note", "Called about the next delivery"));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal($"/CRM/Customers/Details/{id}", first.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        var notes = await Db.Set<MyERP.Domain.Entities.CustomerNote>()
            .Where(note => note.CustomerID == id)
            .ToListAsync();

        Assert.Single(notes);
        Assert.Equal("Called about the next delivery", notes[0].Note);
    }

    [Fact]
    public async Task Blank_Note_Does_Not_Add_A_Row()
    {
        var id = await CustomerIdAsync("CUST-DEMO-001");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Customers/Details/{id}");

        var response = await PostFormAsync(
            $"/CRM/Customers/AddNote/{id}", token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Note", "   "));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(0, await Db.Set<MyERP.Domain.Entities.CustomerNote>()
            .CountAsync(note => note.CustomerID == id));
    }

    [Fact]
    public async Task Dashboard_Counts_Active_Customers()
    {
        var (status, html) = await GetHtmlAsync("/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("CRM Dashboard", html);
        Assert.Contains("Total Customers", html);
        Assert.Contains("New Customers (30d)", html);
        Assert.Contains("Open Leads", html);
        Assert.Contains("Open Opportunities", html);
        Assert.Contains("Pending Follow-ups", html);

        Db.ChangeTracker.Clear();
        var active = await Db.Customers.CountAsync(customer => customer.IsActive);
        Assert.Contains(active.ToString("N0"), html);
    }
}
