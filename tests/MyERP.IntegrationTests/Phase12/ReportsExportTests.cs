using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase12;

/// <summary>
/// Phase 12: CSV download content, Excel-safe formatting/injection protection,
/// filenames, and the persisted audit row written for every export.
/// </summary>
public class ReportsExportTests : Phase12TestBase
{
    public ReportsExportTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task<int> CategoryIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.Categories
            .Where(category => category.Name == name)
            .Select(category => category.CategoryID)
            .SingleAsync();
    }

    [Fact]
    public async Task Sales_Export_Writes_Daily_Rows_With_Filename_And_Audits_Period()
    {
        await ClearAuditLogAsync();
        var adminId = await AdminUserIdAsync();

        var (response, _, body) = await GetExportAsync(
            "/Reports/Sales/Export?fromDate=2025-06-01&toDate=2025-06-03");

        Assert.Equal("sales-2025-06-01_to_2025-06-03.csv", ExportFileName(response));
        Assert.Equal(
            "Date,Transactions,Net sales\r\n" +
            "2025-06-01,0,0.00\r\n" +
            "2025-06-02,0,0.00\r\n" +
            "2025-06-03,0,0.00\r\n",
            body);

        var log = Assert.Single(await AuditLogsAsync());
        Assert.Equal("Exported report", log.Action);
        Assert.Equal("Report", log.EntityName);
        Assert.Equal("Sales", log.EntityID);
        Assert.Null(log.OldValues);
        Assert.Equal("{\"From\":\"2025-06-01\",\"To\":\"2025-06-03\"}", log.NewValues);
        Assert.Equal(adminId, log.UserID);
        Assert.Equal(MyERPWebFactory.AdminEmail, log.UserName);
    }

    [Fact]
    public async Task Inventory_Export_Protects_Csv_Injection_Quotes_And_Audits_Null_Dates()
    {
        var snacksId = await CategoryIdAsync("Snacks");
        var evil = Product.Create(
            "=EVIL", null, "Widget, \"Deluxe\"", snacksId, null, 3.5m, 7m, 5);
        var inactive = Product.Create(
            "INACTIVE-RPT", null, "Inactive Export Product", snacksId, null, 1m, 2m, 1,
            isActive: false);
        Db.Products.AddRange(evil, inactive);
        await Db.SaveChangesAsync();

        await ClearAuditLogAsync();

        var (response, _, body) = await GetExportAsync("/Reports/Inventory/Export");

        var today = BusinessTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal($"stock-{today}.csv", ExportFileName(response));
        Assert.StartsWith(
            "SKU,Product,Category,On hand,Reorder level,Cost price,Selling price,Cost value,Retail value\r\n",
            body);
        Assert.Contains(
            "'=EVIL,\"Widget, \"\"Deluxe\"\"\",Snacks,0,5,3.50,7.00,0.00,0.00\r\n",
            body);
        Assert.DoesNotContain("INACTIVE-RPT", body);
        Assert.DoesNotContain("Inactive Export Product", body);

        var log = Assert.Single(await AuditLogsAsync());
        Assert.Equal("Exported report", log.Action);
        Assert.Equal("Report", log.EntityName);
        Assert.Equal("Inventory", log.EntityID);
        Assert.Null(log.OldValues);
        Assert.Equal("{\"From\":null,\"To\":null}", log.NewValues);
        Assert.Equal(MyERPWebFactory.AdminEmail, log.UserName);
    }

    [Fact]
    public async Task Pipeline_Export_Protects_Csv_Injection_And_Audits_Null_Dates()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");
        var newStageId = await OpportunityStageIdAsync("New");
        var deal = Opportunity.Create(
            customerId,
            "=Deal, \"Big\"",
            newStageId,
            1234.5m,
            new DateTime(2027, 1, 15));
        Db.Opportunities.Add(deal);
        await Db.SaveChangesAsync();
        SetOpportunityCreatedAt(Db, deal, new DateTime(2025, 5, 1, 12, 0, 0, DateTimeKind.Utc));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        await ClearAuditLogAsync();

        var (response, _, body) = await GetExportAsync("/Reports/Pipeline/Export");

        var today = BusinessTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal($"opportunities-{today}.csv", ExportFileName(response));
        Assert.StartsWith(
            "Opportunity,Customer,Stage,Estimated value,Expected close,Created\r\n",
            body);
        Assert.Contains(
            "\"'=Deal, \"\"Big\"\"\",Maria Santos,New,1234.50,2027-01-15,2025-05-01\r\n",
            body);
        Assert.Contains("Bayanihan Foods", body);

        var log = Assert.Single(await AuditLogsAsync());
        Assert.Equal("Exported report", log.Action);
        Assert.Equal("Report", log.EntityName);
        Assert.Equal("Pipeline", log.EntityID);
        Assert.Null(log.OldValues);
        Assert.Equal("{\"From\":null,\"To\":null}", log.NewValues);
    }

    [Fact]
    public async Task Customers_Export_Lists_All_Customers_While_Page_Shows_Top_Fifteen_And_Audits_Period()
    {
        var water = await ProductAsync("BEV-001"); // 12.00

        var customers = new List<Customer>();
        for (var i = 1; i <= 16; i++)
        {
            var customer = i == 1
                ? Customer.Create("+Evil,", "Inc.", null, customerCode: $"RPT-TOP-{i:00}")
                : Customer.Create($"Top{i:00}", "Buyer", null, customerCode: $"RPT-TOP-{i:00}");
            customers.Add(customer);
        }

        Db.Customers.AddRange(customers);
        await Db.SaveChangesAsync();

        for (var i = 0; i < customers.Count; i++)
        {
            var quantity = i + 1;
            var total = water.SellingPrice * quantity;
            var sale = Sale.Create(
                customers[i].CustomerID,
                null,
                0m,
                0m,
                [SaleItem.Create(water, quantity)],
                [Payment.Create(1, total, null)],
                invoiceNumber: $"RPT-TOP-SALE-{i + 1:00}");

            SetSaleDate(Db, sale, LocalNoonToUtc(new DateTime(2025, 9, 1)));
            Db.Sales.Add(sale);
        }

        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        await ClearAuditLogAsync();

        // The page shows the top 15 only: the lowest spender (+Evil, Inc.) is excluded.
        var (pageStatus, pageHtml) = await GetHtmlAsync(
            "/Reports/Customers?fromDate=2025-09-01&toDate=2025-09-01");
        Assert.Equal(HttpStatusCode.OK, pageStatus);
        var pageDecoded = Decode(pageHtml);
        Assert.Contains("Top16 Buyer", pageDecoded);
        Assert.Contains("Top02 Buyer", pageDecoded);
        Assert.DoesNotContain("+Evil, Inc.", pageDecoded);
        Assert.DoesNotContain("+Evil", pageDecoded);

        // The CSV export lists all 16 buyers, including one whose name is
        // injection-protected and quoted for its comma.
        var (response, _, body) = await GetExportAsync(
            "/Reports/Customers/Export?fromDate=2025-09-01&toDate=2025-09-01");
        Assert.Equal("customers-2025-09-01_to_2025-09-01.csv", ExportFileName(response));
        Assert.StartsWith("Customer,Orders,Total spent,Last purchase\r\n", body);

        var lines = body.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(17, lines.Length); // header + 16 customers
        Assert.Contains("Top16 Buyer,1,192.00,2025-09-01", lines);
        Assert.Contains("\"'+Evil, Inc.\",1,12.00,2025-09-01", lines);
        for (var i = 2; i <= 16; i++)
        {
            Assert.Contains(lines, line => line.StartsWith($"Top{i:00} Buyer,", StringComparison.Ordinal));
        }

        var log = Assert.Single(await AuditLogsAsync());
        Assert.Equal("Exported report", log.Action);
        Assert.Equal("Report", log.EntityName);
        Assert.Equal("Customers", log.EntityID);
        Assert.Null(log.OldValues);
        Assert.Equal("{\"From\":\"2025-09-01\",\"To\":\"2025-09-01\"}", log.NewValues);
    }
}
