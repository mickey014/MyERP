using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase8;

/// <summary>
/// Phase 8: the CRM opportunity pipeline board and the customer profile's
/// Opportunities tab. Activities and Follow-ups are covered by Phase 9.
/// </summary>
public class CrmOpportunitiesTests : IntegrationTestBase
{
    public CrmOpportunitiesTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task<int> OpportunityIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.Opportunities
            .Where(opportunity => opportunity.Name == name)
            .Select(opportunity => opportunity.OpportunityID)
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

    private async Task<int> StageIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.OpportunityStages
            .Where(stage => stage.Name == name)
            .Select(stage => stage.OpportunityStageID)
            .SingleAsync();
    }

    [Fact]
    public async Task Board_Lists_Seeded_Deals_In_Stage_Columns()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Add Opportunity", html);

        // One card per seeded deal (asserting on the ASCII tail: Razor encodes the em dash).
        Assert.Contains("office supplies renewal", html);
        Assert.Contains("annual contract", html);
        Assert.Contains("starter package", html);
        Assert.Contains("restock deal", html);
        Assert.Contains("pilot program", html);
        Assert.Contains("branch rollout", html);

        // Every stage gets a column, even when it ends up empty later.
        Assert.Contains("pipeline__column", html);
        Assert.Contains("pipeline__count", html);
        Assert.Contains("New", html);
        Assert.Contains("Qualified", html);
        Assert.Contains("Proposal", html);
        Assert.Contains("Negotiation", html);
        Assert.Contains("Won", html);
        Assert.Contains("Lost", html);
    }

    [Fact]
    public async Task Board_Summary_Counts_Only_Open_Deals_As_Pipeline()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Open pipeline value", html);
        Assert.Contains("Open opportunities", html);

        // The four seeded deals outside Won/Lost are the open pipeline.
        Assert.Contains(">4<", html);
    }

    [Fact]
    public async Task Board_Marks_Overdue_Open_Deals()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("is-overdue", html);
        Assert.Contains("overdue", html);
    }

    [Fact]
    public async Task Search_Narrows_The_Board_By_Deal_Or_Customer()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities?search=Acme");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("annual contract", html);
        Assert.Contains("branch rollout", html);
        Assert.DoesNotContain("office supplies renewal", html);
        Assert.DoesNotContain("starter package", html);
    }

    [Fact]
    public async Task Create_Page_Offers_Customers_Stages_And_An_Idempotency_Key()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Opportunities/Create");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Add Opportunity", html);
        Assert.Contains("name=\"CustomerId\"", html);
        Assert.Contains("name=\"OpportunityStageId\"", html);
        Assert.Contains("Negotiation", html);
        Assert.Contains("IdempotencyKey", html);
    }

    [Fact]
    public async Task Creating_An_Opportunity_Persists_It_And_Returns_To_The_Board()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Opportunities/Create");
        var customerId = await CustomerIdAsync("CUST-DEMO-002");
        var proposalId = await StageIdAsync("Proposal");

        var response = await PostFormAsync(
            "/CRM/Opportunities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", "Contoso — network upgrade"),
            ("OpportunityStageId", proposalId.ToString()),
            ("EstimatedValue", "75000"),
            ("ExpectedCloseDate", "2027-02-15"),
            ("Description", "Replacement switches and cabling"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Opportunities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Opportunities
            .SingleOrDefaultAsync(opportunity => opportunity.Name == "Contoso — network upgrade");

        Assert.NotNull(created);
        Assert.Equal(customerId, created!.CustomerID);
        Assert.Equal(proposalId, created.OpportunityStageID);
        Assert.Equal(75000m, created.EstimatedValue);
        Assert.Equal(new DateTime(2027, 2, 15), created.ExpectedCloseDate);
        Assert.Equal("Replacement switches and cabling", created.Description);
    }

    [Fact]
    public async Task Creating_An_Opportunity_Without_A_Name_Shows_The_Form_Again()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Opportunities/Create");
        var customerId = await CustomerIdAsync("CUST-DEMO-002");
        var newStageId = await StageIdAsync("New");
        var before = await Db.Opportunities.CountAsync();

        var response = await PostFormAsync(
            "/CRM/Opportunities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", ""),
            ("OpportunityStageId", newStageId.ToString()),
            ("EstimatedValue", "1000"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.Opportunities.CountAsync());
    }

    [Fact]
    public async Task Replayed_Create_Adds_Only_One_Row()
    {
        var token = await GetAntiforgeryTokenAsync("/CRM/Opportunities/Create");
        var customerId = await CustomerIdAsync("CUST-DEMO-002");
        var newStageId = await StageIdAsync("New");
        var key = Guid.NewGuid();

        var first = await PostFormAsync(
            "/CRM/Opportunities/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", "Replay Opportunity"),
            ("OpportunityStageId", newStageId.ToString()),
            ("EstimatedValue", "5000"));

        var second = await PostFormAsync(
            "/CRM/Opportunities/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", "Replay Opportunity"),
            ("OpportunityStageId", newStageId.ToString()),
            ("EstimatedValue", "5000"));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Opportunities.CountAsync(
            opportunity => opportunity.Name == "Replay Opportunity"));
    }

    [Fact]
    public async Task Creating_From_A_Customer_Profile_Prefills_And_returns_To_The_Board()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-002");

        var (status, html) = await GetHtmlAsync(
            $"/CRM/Opportunities/Create?customerId={customerId}");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains($"value=\"{customerId}\"", html);

        var token = await GetAntiforgeryTokenAsync(
            $"/CRM/Opportunities/Create?customerId={customerId}");
        var newStageId = await StageIdAsync("New");

        var response = await PostFormAsync(
            "/CRM/Opportunities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", "Profile Opportunity"),
            ("OpportunityStageId", newStageId.ToString()),
            ("EstimatedValue", "9000"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Opportunities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Opportunities
            .SingleAsync(opportunity => opportunity.Name == "Profile Opportunity");
        Assert.Equal(customerId, created.CustomerID);
    }

    [Fact]
    public async Task Editing_An_Opportunity_Persists_The_Changes()
    {
        var id = await OpportunityIdAsync("Carlo Mendoza — starter package");
        var token = await GetAntiforgeryTokenAsync($"/CRM/Opportunities/Edit/{id}");
        var danielId = await CustomerIdAsync("CUST-DEMO-002");
        var negotiationId = await StageIdAsync("Negotiation");

        var response = await PostFormAsync(
            $"/CRM/Opportunities/Edit/{id}",
            token,
            ("CustomerId", danielId.ToString()),
            ("Name", "Carlo Mendoza — enterprise package"),
            ("OpportunityStageId", negotiationId.ToString()),
            ("EstimatedValue", "41000"),
            ("ExpectedCloseDate", "2027-04-01"),
            ("Description", "Upsell"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Opportunities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var updated = await Db.Opportunities.SingleAsync(o => o.OpportunityID == id);
        Assert.Equal("Carlo Mendoza — enterprise package", updated.Name);
        Assert.Equal(danielId, updated.CustomerID);
        Assert.Equal(negotiationId, updated.OpportunityStageID);
        Assert.Equal(41000m, updated.EstimatedValue);
        Assert.Equal("Upsell", updated.Description);
    }

    [Fact]
    public async Task Editing_A_Missing_Opportunity_Returns_NotFound()
    {
        var response = await GetAsync("/CRM/Opportunities/Edit/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Moving_An_Opportunity_Changes_Its_Stage()
    {
        var id = await OpportunityIdAsync("Acme Trading — annual contract");
        var wonId = await StageIdAsync("Won");
        var token = await GetAntiforgeryTokenAsync("/CRM/Opportunities");

        var response = await PostFormAsync(
            $"/CRM/Opportunities/MoveStage/{id}",
            token,
            ("stageId", wonId.ToString()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Opportunities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var moved = await Db.Opportunities.SingleAsync(o => o.OpportunityID == id);
        Assert.Equal(wonId, moved.OpportunityStageID);
    }

    [Fact]
    public async Task Moving_To_An_Unknown_Stage_Leaves_The_Deal_Alone()
    {
        var id = await OpportunityIdAsync("Acme Trading — annual contract");
        var originalStageId = await StageIdAsync("Proposal");
        var token = await GetAntiforgeryTokenAsync("/CRM/Opportunities");

        var response = await PostFormAsync(
            $"/CRM/Opportunities/MoveStage/{id}",
            token,
            ("stageId", "999"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/CRM/Opportunities", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var unchanged = await Db.Opportunities.SingleAsync(o => o.OpportunityID == id);
        Assert.Equal(originalStageId, unchanged.OpportunityStageID);
    }

    [Fact]
    public async Task Customer_Profile_Opportunities_Tab_Shows_Deals_And_A_New_Opportunity_Link()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        var (status, html) = await GetHtmlAsync($"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("tab-opportunities", html);
        Assert.Contains("New Opportunity", html);
        Assert.Contains("office supplies renewal", html);
        Assert.Contains("Negotiation", html);
    }

    [Fact]
    public async Task Dashboard_Open_Opportunities_Counts_Everything_Except_Won_And_Lost()
    {
        Db.ChangeTracker.Clear();
        var openOpportunities = await Db.Opportunities.CountAsync(opportunity =>
            opportunity.OpportunityStage.Name != "Won" &&
            opportunity.OpportunityStage.Name != "Lost");

        var (status, html) = await GetHtmlAsync("/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Open Opportunities", html);
        Assert.Contains(openOpportunities.ToString("N0"), html);
    }
}
