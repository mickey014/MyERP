using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>
/// Phase 10 follow-up: the signed-in user's ID is persisted as attribution
/// on POS sales, returns, stock movements, customer notes, and new CRM records.
/// </summary>
public class CurrentUserAttributionTests : Phase10TestBase
{
    private const string DemoInvoice = "INV-DEMO-0001";

    public CurrentUserAttributionTests(MyERPWebFactory factory) : base(factory)
    {
    }

    // ------------------------------------------------------------------
    // POS: checkout, returns, void, inventory adjustment
    // ------------------------------------------------------------------

    [Fact]
    public async Task Checkout_Stamps_CashierUserId_OnSale_And_SaleLedger()
    {
        var productId = await ProductIdAsync("BEV-001");
        await AddStockAsync(productId, 10);

        var (cashierClient, cashierId) = await SignInWithIdAsync(AppRoles.Cashier);
        using var cashier = cashierClient;

        var key = Guid.NewGuid();
        var body = new
        {
            items = new[] { new { productID = productId, quantity = 2m } },
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = key
        };

        var token = await GetAntiforgeryTokenAsync(cashier, "/POS/Terminal");
        var response = await PostJsonAsync(cashier, "/POS/Terminal/Checkout", body, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("success").GetBoolean());
        var saleId = json.GetProperty("saleId").GetInt64();
        var invoiceNumber = json.GetProperty("invoiceNumber").GetString();

        Db.ChangeTracker.Clear();
        var sale = await Db.Sales.SingleAsync(s => s.SaleID == saleId);
        Assert.Equal(cashierId, sale.CashierUserID);

        var ledger = await Db.InventoryTransactions.SingleAsync(t =>
            t.ReferenceNumber == invoiceNumber &&
            t.TransactionType == InventoryTransactionType.Sale);
        Assert.Equal(cashierId, ledger.CreatedBy);
    }

    [Fact]
    public async Task ProcessReturn_Stamps_CreatedBy_OnReturn_And_ReturnLedger()
    {
        var sale = await DemoSaleAsync();
        var line = sale.SaleItems.Single(i => i.Product.SKU == "BEV-002");

        var (managerClient, managerId) = await SignInWithIdAsync(AppRoles.Manager);
        using var manager = managerClient;

        var token = await GetAntiforgeryTokenAsync(manager, $"/POS/Returns/Process/{sale.SaleID}");
        var response = await PostFormAsync(
            manager,
            $"/POS/Returns/Process/{sale.SaleID}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SaleID", sale.SaleID.ToString()),
            ("InvoiceNumber", DemoInvoice),
            ("Items[0].SaleItemID", line.SaleItemID.ToString()),
            ("Items[0].QuantityToReturn", "1"),
            ("Reason", "Defective"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/POS/Returns", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var saleReturn = await Db.SaleReturns.SingleAsync(r => r.SaleID == sale.SaleID);
        Assert.Equal(managerId, saleReturn.CreatedBy);

        var ledger = await Db.InventoryTransactions.SingleAsync(t =>
            t.ReferenceNumber == DemoInvoice &&
            t.TransactionType == InventoryTransactionType.Return);
        Assert.Equal(managerId, ledger.CreatedBy);
    }

    [Fact]
    public async Task VoidSale_Stamps_CreatedBy_OnRestoreLedger()
    {
        var saleId = await DemoSaleIdAsync();

        var (managerClient, managerId) = await SignInWithIdAsync(AppRoles.Manager);
        using var manager = managerClient;

        var token = await GetAntiforgeryTokenAsync(manager, $"/POS/Sales/Details/{saleId}");
        var response = await PostFormAsync(manager, $"/POS/Sales/Void/{saleId}", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var restored = await Db.InventoryTransactions
            .Where(t => t.ReferenceNumber == DemoInvoice &&
                        t.Remarks != null &&
                        t.Remarks.StartsWith("Sale voided"))
            .ToListAsync();
        Assert.NotEmpty(restored);
        Assert.All(restored, t => Assert.Equal(managerId, t.CreatedBy));
    }

    [Fact]
    public async Task AdjustStock_Stamps_CreatedBy_OnAdjustmentLedger()
    {
        var productId = await ProductIdAsync("BEV-001");

        var (managerClient, managerId) = await SignInWithIdAsync(AppRoles.Manager);
        using var manager = managerClient;

        var token = await GetAntiforgeryTokenAsync(manager, $"/POS/Inventory/Adjust/{productId}");
        var response = await PostFormAsync(
            manager,
            $"/POS/Inventory/Adjust/{productId}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Mode", "Add"),
            ("Quantity", "5"),
            ("Remarks", "Attribution check"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var ledger = await Db.InventoryTransactions.SingleAsync(t =>
            t.ProductID == productId && t.Remarks == "Add: Attribution check");
        Assert.Equal(managerId, ledger.CreatedBy);
        Assert.Equal(InventoryTransactionType.Adjustment, ledger.TransactionType);
    }

    // ------------------------------------------------------------------
    // CRM: customer note and pipeline creates
    // ------------------------------------------------------------------

    [Fact]
    public async Task AddCustomerNote_Stamps_CreatedBy_OnNote()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        var (cashierClient, cashierId) = await SignInWithIdAsync(AppRoles.Cashier);
        using var cashier = cashierClient;

        var token = await GetAntiforgeryTokenAsync(cashier, $"/CRM/Customers/Details/{customerId}");
        var response = await PostFormAsync(
            cashier,
            $"/CRM/Customers/AddNote/{customerId}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Note", "Attribution note"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var note = await Db.CustomerNotes.SingleAsync(n =>
            n.CustomerID == customerId && n.Note == "Attribution note");
        Assert.Equal(cashierId, note.CreatedBy);
    }

    [Fact]
    public async Task CreateLead_Stamps_AssignedTo_WithSignedInUserId()
    {
        Db.ChangeTracker.Clear();
        var statusId = await Db.LeadStatuses
            .Where(s => s.Name == "New")
            .Select(s => s.LeadStatusID)
            .SingleAsync();
        var sourceId = await Db.LeadSources
            .Where(s => s.Name == "Website")
            .Select(s => s.LeadSourceID)
            .SingleAsync();

        var (crmClient, crmUserId) = await SignInWithIdAsync(AppRoles.CrmUser);
        using var crm = crmClient;

        var token = await GetAntiforgeryTokenAsync(crm, "/CRM/Leads/Create");
        var response = await PostFormAsync(
            crm,
            "/CRM/Leads/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("LeadName", "Attribution Lead"),
            ("Email", "lead@example.com"),
            ("Phone", "0917-555-0000"),
            ("LeadStatusId", statusId.ToString()),
            ("LeadSourceId", sourceId.ToString()),
            ("EstimatedValue", "42000"),
            ("AssignedTo", crmUserId));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var lead = await Db.Leads.SingleAsync(l => l.LeadName == "Attribution Lead");
        Assert.Equal(crmUserId, lead.AssignedTo);
    }

    [Fact]
    public async Task CreateOpportunity_Stamps_AssignedTo_WithSignedInUserId()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        Db.ChangeTracker.Clear();
        var stageId = await Db.OpportunityStages
            .Where(s => s.Name == "New")
            .Select(s => s.OpportunityStageID)
            .SingleAsync();

        var (crmClient, crmUserId) = await SignInWithIdAsync(AppRoles.CrmUser);
        using var crm = crmClient;

        var token = await GetAntiforgeryTokenAsync(crm, "/CRM/Opportunities/Create");
        var response = await PostFormAsync(
            crm,
            "/CRM/Opportunities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("CustomerId", customerId.ToString()),
            ("Name", "Attribution Opportunity"),
            ("OpportunityStageId", stageId.ToString()),
            ("EstimatedValue", "5000"),
            ("ExpectedCloseDate", "2027-02-15"),
            ("Description", "Attribution check"),
            ("AssignedTo", crmUserId));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var opportunity = await Db.Opportunities
            .SingleAsync(o => o.Name == "Attribution Opportunity");
        Assert.Equal(crmUserId, opportunity.AssignedTo);
    }

    [Fact]
    public async Task CreateActivity_Stamps_AssignedTo_WithSignedInUserId()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        Db.ChangeTracker.Clear();
        var typeId = await Db.ActivityTypes
            .Where(t => t.Name == "Call")
            .Select(t => t.ActivityTypeID)
            .SingleAsync();

        var (crmClient, crmUserId) = await SignInWithIdAsync(AppRoles.CrmUser);
        using var crm = crmClient;

        var token = await GetAntiforgeryTokenAsync(crm, "/CRM/Activities/Create");
        var response = await PostFormAsync(
            crm,
            "/CRM/Activities/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("ActivityTypeId", typeId.ToString()),
            ("Subject", "Attribution Activity"),
            ("Description", "Attribution check"),
            ("ActivityDate", "2027-03-01T10:30"),
            ("IsCompleted", "false"),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", crmUserId));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var activity = await Db.Activities
            .SingleAsync(a => a.Subject == "Attribution Activity");
        Assert.Equal(crmUserId, activity.AssignedTo);
    }

    [Fact]
    public async Task CreateFollowUp_Stamps_AssignedTo_WithSignedInUserId()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        var (crmClient, crmUserId) = await SignInWithIdAsync(AppRoles.CrmUser);
        using var crm = crmClient;

        var token = await GetAntiforgeryTokenAsync(crm, "/CRM/FollowUps/Create");
        var response = await PostFormAsync(
            crm,
            "/CRM/FollowUps/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", "2027-04-01"),
            ("Notes", "Attribution follow-up"),
            ("CustomerID", customerId.ToString()),
            ("AssignedTo", crmUserId));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Db.ChangeTracker.Clear();
        var followUp = await Db.FollowUps
            .SingleAsync(f => f.Notes == "Attribution follow-up");
        Assert.Equal(crmUserId, followUp.AssignedTo);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private async Task<(HttpClient Client, string UserId)> SignInWithIdAsync(string role)
    {
        var prefix = role.Replace(" ", "-").ToLowerInvariant();
        var email = $"{prefix}-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync($"Test {role}", email, UserPassword, role);

        var client = CreateClient();
        await SignInAsync(client, email, UserPassword);
        return (client, user.Id);
    }

    private async Task AddStockAsync(int productId, int quantity)
    {
        var token = await GetAntiforgeryTokenAsync($"/POS/Inventory/Adjust/{productId}");
        var response = await PostFormAsync(
            $"/POS/Inventory/Adjust/{productId}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Mode", "Add"),
            ("Quantity", quantity.ToString()),
            ("Remarks", "Test stock"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<int> ProductIdAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Products
            .Where(p => p.SKU == sku)
            .Select(p => p.ProductID)
            .SingleAsync();
    }

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(c => c.CustomerCode == code)
            .Select(c => c.CustomerID)
            .SingleAsync();
    }

    private async Task<long> DemoSaleIdAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Sales
            .Where(s => s.InvoiceNumber == DemoInvoice)
            .Select(s => s.SaleID)
            .SingleAsync();
    }

    private async Task<Sale> DemoSaleAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Sales
            .Include(s => s.SaleItems)
                .ThenInclude(i => i.Product)
            .SingleAsync(s => s.InvoiceNumber == DemoInvoice);
    }
}
