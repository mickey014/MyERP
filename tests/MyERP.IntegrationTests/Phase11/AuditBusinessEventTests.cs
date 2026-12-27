using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase11;

/// <summary>
/// Phase 11: the SaveChanges interceptor records the audited business records
/// with friendly action names and before/after values, while leaving detail
/// rows, stock, and audit metadata alone.
/// </summary>
public class AuditBusinessEventTests : IntegrationTestBase
{
    public AuditBusinessEventTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task ClearAuditLogAsync()
    {
        Db.ChangeTracker.Clear();
        Db.AuditLogs.RemoveRange(await Db.AuditLogs.ToListAsync());
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private async Task<List<AuditLog>> AuditLogsAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.AuditLogs.AsNoTracking().OrderBy(entry => entry.AuditLogID).ToListAsync();
    }

    [Fact]
    public async Task Audited_Business_Entities_Log_Create_Update_And_Friendly_Action_Names()
    {
        await ClearAuditLogAsync();

        var categoryId = await Db.Categories.OrderBy(c => c.CategoryID).Select(c => c.CategoryID).FirstAsync();
        var category = Category.Create("Audit Category", null);
        Db.Categories.Add(category);
        await Db.SaveChangesAsync();
        category.Update("Audit Category 2", "Changed");
        await Db.SaveChangesAsync();
        category.Deactivate();
        await Db.SaveChangesAsync();
        category.Activate();
        await Db.SaveChangesAsync();

        var product = Product.Create(
            "AUD-001", null, "Audit Product", categoryId, null, 5m, 10m, 1);
        Db.Products.Add(product);
        await Db.SaveChangesAsync();
        product.Update("AUD-001", null, "Audit Product 2", categoryId, null, 6m, 12m, 2, true);
        await Db.SaveChangesAsync();
        product.Deactivate();
        await Db.SaveChangesAsync();

        var customer = Customer.Create("Audit", "Customer", "09170000000");
        Db.Customers.Add(customer);
        await Db.SaveChangesAsync();
        customer.Update("Audit", "Customer 2", null, null, "09170000000", null, null, true);
        await Db.SaveChangesAsync();
        customer.Deactivate();
        await Db.SaveChangesAsync();

        var note = CustomerNote.Create(customer.CustomerID, "Audit note");
        Db.CustomerNotes.Add(note);
        await Db.SaveChangesAsync();

        var statusId = await Db.LeadStatuses.Select(status => status.LeadStatusID).FirstAsync();
        var lead = Lead.Create("Audit Lead", statusId);
        Db.Leads.Add(lead);
        await Db.SaveChangesAsync();

        var stageId = await Db.OpportunityStages.Select(stage => stage.OpportunityStageID).FirstAsync();
        var opportunity = Opportunity.Create(customer.CustomerID, "Audit Opportunity", stageId, 1000m);
        Db.Opportunities.Add(opportunity);
        await Db.SaveChangesAsync();

        var activityTypeId = await Db.ActivityTypes.Select(type => type.ActivityTypeID).FirstAsync();
        var activity = Activity.Create(
            activityTypeId, "Audit Activity", null, DateTime.UtcNow, customerId: customer.CustomerID);
        Db.Activities.Add(activity);
        await Db.SaveChangesAsync();

        var followUp = FollowUp.Create(BusinessTime.Today, "Audit Follow-up", customerId: customer.CustomerID);
        Db.FollowUps.Add(followUp);
        await Db.SaveChangesAsync();
        followUp.Complete(DateTime.UtcNow);
        await Db.SaveChangesAsync();
        followUp.Reopen();
        await Db.SaveChangesAsync();

        var logs = await AuditLogsAsync();
        var actions = logs.Select(entry => entry.Action).ToList();

        Assert.Contains("Created Category", actions);
        Assert.Contains("Updated Category", actions);
        Assert.Contains("Deactivated Category", actions);
        Assert.Contains("Reactivated Category", actions);

        Assert.Contains("Created Product", actions);
        Assert.Contains("Updated Product", actions);
        Assert.Contains("Deactivated Product", actions);

        Assert.Contains("Created Customer", actions);
        Assert.Contains("Updated Customer", actions);
        Assert.Contains("Deactivated Customer", actions);

        Assert.Contains("Created Customer note", actions);
        Assert.Contains("Created Lead", actions);
        Assert.Contains("Created Opportunity", actions);
        Assert.Contains("Created Activity", actions);
        Assert.Contains("Created Follow-up", actions);
        Assert.Contains("Completed Follow-up", actions);
        Assert.Contains("Reopened Follow-up", actions);

        Assert.Contains(logs, entry =>
            entry.Action == "Created Category"
            && entry.EntityID == category.CategoryID.ToString()
            && entry.NewValues!.Contains("\"Name\":\"Audit Category\""));

        // No login happened in these saves, so the actor is recorded as the system.
        Assert.All(logs, entry => Assert.Null(entry.UserID));
    }

    [Fact]
    public async Task Sale_Void_And_Return_Are_Logged_Without_Line_Item_Or_Stock_Rows()
    {
        await ClearAuditLogAsync();
        Db.ChangeTracker.Clear();

        var product = await Db.Products.OrderBy(p => p.ProductID).FirstAsync();
        var paymentMethodId = await Db.PaymentMethods.Select(method => method.PaymentMethodID).FirstAsync();
        var inventory = await Db.Inventory.SingleAsync(row => row.ProductID == product.ProductID);
        inventory.ApplyDelta(1);

        var item = SaleItem.Create(product, 1);
        var payment = Payment.Create(paymentMethodId, product.SellingPrice, null);
        var sale = Sale.Create(null, "audit-user", 0m, 0m, [item], [payment]);
        Db.Sales.Add(sale);
        Db.InventoryTransactions.Add(
            InventoryTransaction.CreateSale(product.ProductID, 1, sale.InvoiceNumber, "audit-user"));
        await Db.SaveChangesAsync();

        var saleItem = sale.SaleItems.Single();
        var returnItem = SaleReturnItem.Create(saleItem, 1);
        var saleReturn = SaleReturn.Create(sale.SaleID, "Damaged", "audit-user", [returnItem]);
        Db.SaleReturns.Add(saleReturn);
        await Db.SaveChangesAsync();

        sale.Void();
        await Db.SaveChangesAsync();

        var logs = await AuditLogsAsync();

        Assert.Contains(logs, entry =>
            entry.EntityName == "Sale"
            && entry.Action == "Created Sale"
            && entry.EntityID == sale.SaleID.ToString());
        Assert.Contains(logs, entry =>
            entry.EntityName == "Sale"
            && entry.Action == "Voided Sale"
            && entry.EntityID == sale.SaleID.ToString()
            && entry.NewValues!.Contains("Voided"));
        Assert.Contains(logs, entry =>
            entry.EntityName == "SaleReturn"
            && entry.Action == "Created Sale return"
            && entry.EntityID == saleReturn.SaleReturnID.ToString());

        Assert.DoesNotContain(logs, entry => entry.EntityName is
            "SaleItem" or "Payment" or "SaleReturnItem" or "Inventory" or "InventoryTransaction");
    }

    [Fact]
    public async Task Changing_Only_UpdatedAt_Does_Not_Write_An_Audit_Row()
    {
        await ClearAuditLogAsync();
        Db.ChangeTracker.Clear();

        var product = await Db.Products.OrderBy(p => p.ProductID).FirstAsync();
        Db.Entry(product).Property(nameof(Product.UpdatedAt)).CurrentValue = DateTime.UtcNow.AddMinutes(5);
        await Db.SaveChangesAsync();

        Assert.Empty(await AuditLogsAsync());
    }

    [Fact]
    public async Task Inventory_And_Inventory_Ledger_Changes_Are_Not_Audited()
    {
        await ClearAuditLogAsync();
        Db.ChangeTracker.Clear();

        var inventory = await Db.Inventory.OrderBy(row => row.InventoryID).FirstAsync();
        inventory.ApplyDelta(3);
        Db.InventoryTransactions.Add(
            InventoryTransaction.CreateAdjustment(inventory.ProductID, 3, "Ignored by audit", "tester"));
        await Db.SaveChangesAsync();

        Assert.Empty(await AuditLogsAsync());
    }
}
