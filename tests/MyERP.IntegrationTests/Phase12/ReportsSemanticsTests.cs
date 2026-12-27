using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase12;

/// <summary>
/// Phase 12: the business rules behind each report, exercised end-to-end
/// through the HTTP pages with controlled records in explicit past periods.
/// </summary>
public class ReportsSemanticsTests : Phase12TestBase
{
    public ReportsSemanticsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private static string Money(decimal amount)
        => "\u20b1" + amount.ToString("N2");

    private static string Between(string text, string startMarker, string endMarker)
    {
        var start = text.IndexOf(startMarker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Marker \"{startMarker}\" was not found.");
        var contentStart = start + startMarker.Length;
        var end = text.IndexOf(endMarker, contentStart, StringComparison.Ordinal);
        Assert.True(end >= 0, $"Marker \"{endMarker}\" was not found after \"{startMarker}\".");
        return text[contentStart..end];
    }

    [Fact]
    public async Task Sales_Report_Computes_Net_Totals_Voided_Refunds_Payments_Products_And_Daily_Rows()
    {
        var cola = await ProductAsync("BEV-002"); // 65.00
        var water = await ProductAsync("BEV-001"); // 12.00
        var chips = await ProductAsync("SNK-001"); // 20.00
        var mariaId = await CustomerIdAsync("CUST-DEMO-001");
        var adminId = await AdminUserIdAsync();

        var saleA = Sale.Create(
            mariaId,
            adminId,
            0m,
            0m,
            [SaleItem.Create(cola, 2m)],
            [Payment.Create(1, 200m, null)],
            invoiceNumber: "RPT-SALES-A");

        // 3 chips = 60, minus 5 discount + 3 tax = 58 paid exactly by GCash.
        var saleB = Sale.Create(
            null,
            adminId,
            5m,
            3m,
            [SaleItem.Create(chips, 3m)],
            [Payment.Create(2, 58m, "GCASH-RPT")],
            invoiceNumber: "RPT-SALES-B");

        var voidedSale = Sale.Create(
            null,
            adminId,
            0m,
            0m,
            [SaleItem.Create(water, 1m)],
            [Payment.Create(1, 12m, null)],
            invoiceNumber: "RPT-SALES-VOID");
        voidedSale.Void();

        var outsideSale = Sale.Create(
            mariaId,
            adminId,
            0m,
            0m,
            [SaleItem.Create(water, 1m)],
            [Payment.Create(1, 12m, null)],
            invoiceNumber: "RPT-SALES-OUTSIDE");

        Db.Sales.AddRange(saleA, saleB, voidedSale, outsideSale);
        await Db.SaveChangesAsync();

        SetSaleDate(Db, saleA, LocalNoonToUtc(new DateTime(2025, 6, 1)));
        // 16:30 UTC on June 1 is 00:30 on June 2 in the business zone (UTC+8),
        // so this sale must fall on the June 2 row, not June 1.
        SetSaleDate(Db, saleB, new DateTime(2025, 6, 1, 16, 30, 0, DateTimeKind.Utc));
        SetSaleDate(Db, voidedSale, LocalNoonToUtc(new DateTime(2025, 6, 2)));
        SetSaleDate(Db, outsideSale, LocalNoonToUtc(new DateTime(2025, 5, 31)));
        await Db.SaveChangesAsync();

        var itemA = saleA.SaleItems.Single();
        var itemB = saleB.SaleItems.Single();

        var returnA = SaleReturn.Create(
            saleA.SaleID,
            "Damaged",
            adminId,
            [SaleReturnItem.Create(itemA, 1m)],
            Guid.NewGuid());
        var returnB = SaleReturn.Create(
            saleB.SaleID,
            "Wrong item",
            adminId,
            [SaleReturnItem.Create(itemB, 1m)],
            Guid.NewGuid());
        Db.SaleReturns.AddRange(returnA, returnB);
        await Db.SaveChangesAsync();

        // Only returnA falls inside the chosen period.
        SetReturnDate(Db, returnA, LocalNoonToUtc(new DateTime(2025, 6, 2)));
        SetReturnDate(Db, returnB, LocalNoonToUtc(new DateTime(2025, 6, 5)));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (status, html) = await GetHtmlAsync(
            "/Reports/Sales?fromDate=2025-06-01&toDate=2025-06-03");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);

        // Live sales: 130 + 58 = 188; gross 130 + 60 = 190.
        Assert.Equal(Money(188m), StatValue(html, "Net sales"));
        Assert.Equal("2", StatValue(html, "Transactions"));
        Assert.Equal(Money(94m), StatValue(html, "Average sale"));
        Assert.Equal(Money(65m), StatValue(html, "Refunds"));

        Assert.Contains(Money(190m), decoded);
        Assert.Contains(Money(5m), decoded);
        Assert.Contains(Money(3m), decoded);
        Assert.Contains(Money(123m), decoded); // 188 - 65
        Assert.Contains($"1 \u00b7 {Money(12m)}", decoded); // voided sale, kept separate

        var paymentSection = Between(decoded, "By payment method", "Top products by revenue");
        Assert.Contains("Cash", paymentSection);
        Assert.Contains(Money(130m), paymentSection);
        Assert.Contains("GCash", paymentSection);
        Assert.Contains(Money(58m), paymentSection);
        Assert.DoesNotContain(Money(200m), paymentSection);
        Assert.DoesNotContain(Money(12m), paymentSection);

        // Top products are before returns, so the returned units still count.
        var productSection = Between(decoded, "Top products by revenue", "By cashier");
        Assert.Contains("Cola 1.5L", productSection);
        Assert.Contains(Money(130m), productSection);
        Assert.Contains("2 sold", productSection);
        Assert.Contains("Potato Chips 50g", productSection);
        Assert.Contains(Money(60m), productSection);
        Assert.Contains("3 sold", productSection);
        Assert.DoesNotContain("Bottled Water 500ml", productSection);

        var cashierSection = decoded[decoded.IndexOf("By cashier", StringComparison.Ordinal)..];
        Assert.Contains("System Administrator", cashierSection);

        var dailySection = Between(decoded, "Sales by day", "By payment method");
        Assert.Equal(3, Regex.Matches(dailySection, "<tr>\\s*<td>").Count);

        var day1 = new DateTime(2025, 6, 1).ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture);
        var day2 = new DateTime(2025, 6, 2).ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture);
        var day3 = new DateTime(2025, 6, 3).ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture);

        Assert.Matches(
            new Regex(
                Regex.Escape(day1) + ".*?<td class=\"text-end\">1</td>\\s*" +
                "<td class=\"text-end\">" + Regex.Escape(Money(130m)) + "</td>",
                RegexOptions.Singleline),
            dailySection);
        Assert.Matches(
            new Regex(
                Regex.Escape(day2) + ".*?<td class=\"text-end\">1</td>\\s*" +
                "<td class=\"text-end\">" + Regex.Escape(Money(58m)) + "</td>",
                RegexOptions.Singleline),
            dailySection);
        Assert.Matches(
            new Regex(
                Regex.Escape(day3) + ".*?<td class=\"text-end\">0</td>\\s*" +
                "<td class=\"text-end\">" + Regex.Escape(Money(0m)) + "</td>",
                RegexOptions.Singleline),
            dailySection);
    }

    [Fact]
    public async Task Inventory_Report_Includes_Active_Products_Missing_Stock_Zero_Values_And_Low_Stock()
    {
        var category = Category.Create("ReportCat", null);
        Db.Categories.Add(category);
        await Db.SaveChangesAsync();

        var missingStock = Product.Create(
            "RPT-INV-001", null, "Report Widget", category.CategoryID, null, 10m, 15m, 5);
        var stocked = Product.Create(
            "RPT-INV-002", null, "Stocked Widget", category.CategoryID, null, 20m, 30m, 5);
        var inactive = Product.Create(
            "RPT-INACTIVE", null, "Inactive Report Product", category.CategoryID, null, 1m, 2m, 1,
            isActive: false);

        Db.Products.AddRange(missingStock, stocked, inactive);
        await Db.SaveChangesAsync();

        var inventory = Inventory.CreateFor(stocked);
        inventory.ApplyDelta(4);
        Db.Inventory.Add(inventory);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (status, html) = await GetHtmlAsync("/Reports/Inventory");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);

        // Seeded 8 active products + the two new active widgets; the inactive one is hidden.
        Assert.Equal("10", StatValue(html, "Active products"));
        Assert.Equal(Money(80m), StatValue(html, "Stock value at cost"));
        Assert.Equal(Money(120m), StatValue(html, "Stock value at selling price"));
        Assert.Equal("9 out \u00b7 1 low", StatValue(html, "Needs attention"));
        Assert.Contains(Money(40m), decoded); // potential margin

        var categorySection = Between(decoded, "Where the money is tied up", "Reorder list");
        Assert.Contains("ReportCat", categorySection);
        Assert.Matches(
            new Regex(
                "<td class=\"fw-semibold\">ReportCat</td>\\s*" +
                "<td class=\"text-end\">2</td>\\s*" +
                "<td class=\"text-end\">4</td>\\s*" +
                "<td class=\"text-end\">" + Regex.Escape(Money(80m)) + "</td>\\s*" +
                "<td class=\"text-end\">" + Regex.Escape(Money(120m)) + "</td>"),
            categorySection);

        var reorderSection = decoded[decoded.IndexOf("Reorder list", StringComparison.Ordinal)..];
        Assert.Contains("RPT-INV-001", reorderSection);
        Assert.Contains("Report Widget", reorderSection);
        Assert.Contains("RPT-INV-002", reorderSection);
        Assert.Contains("Stocked Widget", reorderSection);
        Assert.Contains("Out", reorderSection);
        Assert.Contains("Low", reorderSection);
        Assert.DoesNotContain("RPT-INACTIVE", reorderSection);
        Assert.DoesNotContain("Inactive Report Product", decoded);
    }

    [Fact]
    public async Task Pipeline_Report_Combines_Right_Now_Snapshot_With_Period_Leads_And_Activities()
    {
        var customerId = await CustomerIdAsync("CUST-DEMO-001");

        // Opportunities are a snapshot: old CreatedAt still counts right now.
        var wonStageId = await OpportunityStageIdAsync("Won");
        var lostStageId = await OpportunityStageIdAsync("Lost");
        var wonDeal = Opportunity.Create(
            customerId, "RPT Won Deal", wonStageId, 8000m, BusinessTime.Today.AddDays(5));
        var lostDeal = Opportunity.Create(
            customerId, "RPT Lost Deal", lostStageId, 1000m, BusinessTime.Today.AddDays(5));
        Db.Opportunities.AddRange(wonDeal, lostDeal);
        await Db.SaveChangesAsync();
        SetOpportunityCreatedAt(Db, wonDeal, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        SetOpportunityCreatedAt(Db, lostDeal, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await Db.SaveChangesAsync();

        // Leads filter by CreatedAt in the local period's UTC range.
        var convertedStatusId = await LeadStatusIdAsync("Converted");
        var newStatusId = await LeadStatusIdAsync("New");
        var websiteSourceId = await LeadSourceIdAsync("Website");
        var referralSourceId = await LeadSourceIdAsync("Referral");

        var convertedLead = Lead.Create("RPT July Converted", convertedStatusId, websiteSourceId);
        var newLead1 = Lead.Create("RPT July New 1", newStatusId, websiteSourceId);
        var newLead2 = Lead.Create("RPT July New 2", newStatusId, referralSourceId);
        var outsideLead = Lead.Create("RPT June Converted", convertedStatusId, websiteSourceId);
        Db.Leads.AddRange(convertedLead, newLead1, newLead2, outsideLead);
        await Db.SaveChangesAsync();

        var (fromUtc, toUtc) = PeriodUtc(new DateTime(2025, 7, 1), new DateTime(2025, 7, 2));
        SetLeadCreatedAt(Db, convertedLead, fromUtc.AddHours(1));
        SetLeadCreatedAt(Db, newLead1, fromUtc.AddHours(25));
        SetLeadCreatedAt(Db, newLead2, toUtc.AddHours(-1));
        SetLeadCreatedAt(Db, outsideLead, fromUtc.AddHours(-1));
        await Db.SaveChangesAsync();

        // Activities compare their local date/time as-is, half-open [From, To + 1).
        var callTypeId = await ActivityTypeIdAsync("Call");
        var meetingTypeId = await ActivityTypeIdAsync("Meeting");
        Db.Activities.AddRange(
            Activity.Create(
                callTypeId, "RPT July call 1", null, new DateTime(2025, 7, 1, 10, 0, 0),
                customerId: customerId, isCompleted: true),
            Activity.Create(
                callTypeId, "RPT July call 2", null, new DateTime(2025, 7, 2, 9, 0, 0),
                customerId: customerId),
            Activity.Create(
                meetingTypeId, "RPT July meeting", null, new DateTime(2025, 7, 2, 15, 0, 0),
                customerId: customerId, isCompleted: true),
            Activity.Create(
                callTypeId, "RPT July outside", null, new DateTime(2025, 7, 3, 9, 0, 0),
                customerId: customerId, isCompleted: true));

        // Follow-ups are also a snapshot.
        Db.FollowUps.Add(FollowUp.Create(
            BusinessTime.Today.AddDays(5), "RPT future follow-up", customerId: customerId));
        Db.FollowUps.Add(FollowUp.CreateHistorical(
            BusinessTime.Today.AddDays(-2), "RPT overdue follow-up", customerId: customerId));
        var done = FollowUp.CreateHistorical(
            BusinessTime.Today.AddDays(-4), "RPT done follow-up", customerId: customerId);
        done.Complete(DateTime.UtcNow);
        Db.FollowUps.Add(done);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (status, html) = await GetHtmlAsync(
            "/Reports/Pipeline?fromDate=2025-07-01&toDate=2025-07-02");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        var normalized = CollapseWhitespace(decoded);

        // Seeded snapshot: open 4 / 436,000, won 92,000, lost 60,000, overdue 1.
        // Added old deals: won +8,000 and lost +1,000.
        Assert.Equal(Money(436000m), StatValue(html, "Open pipeline"));
        Assert.Equal(Money(100000m), StatValue(html, "Won"));
        Assert.Equal("50%", StatValue(html, "Win rate"));
        Assert.Equal("1", StatValue(html, "Open deals past their expected close"));
        Assert.Contains("Win rate \u00b7 2 won, 2 lost", normalized);
        Assert.Contains(Money(61000m), decoded);

        Assert.Equal("3", StatValue(html, "Leads created"));
        Assert.Equal("1", StatValue(html, "Converted to customers"));
        var expectedRate = (1m / 3m * 100m).ToString("0.#", CultureInfo.CurrentCulture) + "%";
        Assert.Equal(expectedRate, StatValue(html, "Conversion rate"));

        var statusSection = Between(decoded, "Where those leads stand now", "Where they came from");
        Assert.Contains("Converted", statusSection);
        Assert.Contains("New", statusSection);
        Assert.Contains("Website", decoded);
        Assert.Contains("Referral", decoded);

        Assert.Contains("3 logged, 2 completed", decoded);
        Assert.Matches(new Regex(@"<td>Pending</td>\s*<td class=""text-end"">\s*4\s*</td>"), decoded);
        Assert.Matches(new Regex(@"<td>Overdue</td>\s*<td class=""text-end[^""]*"">\s*2\s*</td>"), decoded);
    }

    [Fact]
    public async Task Customers_Report_Counts_Live_Sales_In_Period_And_Filters_New_Customers_By_CreatedAt()
    {
        var cola = await ProductAsync("BEV-002"); // 65.00
        var water = await ProductAsync("BEV-001"); // 12.00
        var chips = await ProductAsync("SNK-001"); // 20.00

        var alpha = Customer.Create("Alpha", "Buyer", null, customerCode: "RPT-ALPHA");
        var beta = Customer.Create("Beta", "Buyer", null, customerCode: "RPT-BETA");
        var gamma = Customer.Create("Gamma", "Buyer", null, customerCode: "RPT-GAMMA");
        Db.Customers.AddRange(alpha, beta, gamma);
        await Db.SaveChangesAsync();

        var (fromUtc, toUtc) = PeriodUtc(new DateTime(2025, 8, 1), new DateTime(2025, 8, 2));
        SetCustomerCreatedAt(Db, alpha, fromUtc.AddHours(1));
        SetCustomerCreatedAt(Db, beta, fromUtc.AddHours(25));
        // Gamma is an existing customer from before the period, but still buys inside it.
        SetCustomerCreatedAt(Db, gamma, fromUtc.AddHours(-1));
        await Db.SaveChangesAsync();

        Sale MakeSale(
            int? customerId,
            string invoice,
            decimal discount,
            Product product,
            decimal quantity)
        {
            var subtotal = product.SellingPrice * quantity;
            var total = subtotal - discount;
            return Sale.Create(
                customerId,
                null,
                discount,
                0m,
                [SaleItem.Create(product, quantity)],
                [Payment.Create(1, total, null)],
                invoiceNumber: invoice);
        }

        // Alpha: 2 live sales (100 + 50 = 150) plus one voided sale.
        var alphaSale1 = MakeSale(alpha.CustomerID, "RPT-CUST-A1", 30m, cola, 2m); // 130 - 30 = 100
        var alphaSale2 = MakeSale(alpha.CustomerID, "RPT-CUST-A2", 10m, water, 5m); // 60 - 10 = 50
        var voidedSale = MakeSale(alpha.CustomerID, "RPT-CUST-AVOID", 201m, water, 100m); // 999
        voidedSale.Void();

        // Beta: 1 live sale (200); Gamma: 1 live sale (300).
        var betaSale = MakeSale(beta.CustomerID, "RPT-CUST-B1", 60m, cola, 4m); // 260 - 60 = 200
        var gammaSale = MakeSale(gamma.CustomerID, "RPT-CUST-C1", 25m, cola, 5m); // 325 - 25 = 300

        // Walk-in: 1 live sale (40). Outside period: 500 should be ignored.
        var walkInSale = MakeSale(null, "RPT-CUST-WALKIN", 0m, chips, 2m);
        var outsideSale = MakeSale(alpha.CustomerID, "RPT-CUST-OUTSIDE", 20m, cola, 8m); // 520 - 20 = 500

        Db.Sales.AddRange(
            alphaSale1, alphaSale2, voidedSale, betaSale, gammaSale, walkInSale, outsideSale);
        await Db.SaveChangesAsync();

        SetSaleDate(Db, alphaSale1, LocalNoonToUtc(new DateTime(2025, 8, 1)));
        SetSaleDate(Db, alphaSale2, LocalNoonToUtc(new DateTime(2025, 8, 2)));
        SetSaleDate(Db, voidedSale, LocalNoonToUtc(new DateTime(2025, 8, 1)));
        SetSaleDate(Db, betaSale, LocalNoonToUtc(new DateTime(2025, 8, 1)));
        SetSaleDate(Db, gammaSale, LocalNoonToUtc(new DateTime(2025, 8, 2)));
        SetSaleDate(Db, walkInSale, LocalNoonToUtc(new DateTime(2025, 8, 2)));
        SetSaleDate(Db, outsideSale, LocalNoonToUtc(new DateTime(2025, 7, 31)));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (status, html) = await GetHtmlAsync(
            "/Reports/Customers?fromDate=2025-08-01&toDate=2025-08-02");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        var normalized = CollapseWhitespace(decoded);

        // Known live sales: 150 + 200 + 300 = 650; walk-in 40; new customers alpha + beta only.
        Assert.Equal(Money(650m), StatValue(html, "From known customers"));
        Assert.Contains("From known customers \u00b7 4 sales", normalized);
        Assert.Equal(Money(40m), StatValue(html, "Walk-in"));
        Assert.Contains("Walk-in \u00b7 1 sales", normalized);
        Assert.Equal("2", StatValue(html, "New customers added"));

        Assert.Contains("Gamma Buyer", decoded);
        Assert.Contains("Beta Buyer", decoded);
        Assert.Contains("Alpha Buyer", decoded);
        Assert.Contains(Money(300m), decoded);
        Assert.Contains(Money(200m), decoded);
        Assert.Contains(Money(150m), decoded);
        Assert.DoesNotContain(Money(999m), decoded);
        Assert.DoesNotContain(Money(500m), decoded);

        // Ordered by total spent, highest first.
        Assert.True(
            decoded.IndexOf("Gamma Buyer", StringComparison.Ordinal)
            < decoded.IndexOf("Beta Buyer", StringComparison.Ordinal));
        Assert.True(
            decoded.IndexOf("Beta Buyer", StringComparison.Ordinal)
            < decoded.IndexOf("Alpha Buyer", StringComparison.Ordinal));
    }
}
