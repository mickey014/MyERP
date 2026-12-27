using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Enums;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase5;

/// <summary>Phase 5: invoice lookup and processing returns.</summary>
public class ReturnsTests : IntegrationTestBase
{
    private const string DemoInvoice = "INV-DEMO-0001";

    public ReturnsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Returns_Page_Renders()
    {
        var (status, html) = await GetHtmlAsync("/POS/Returns");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Invoice number", html);
    }

    [Fact]
    public async Task Looking_Up_A_Missing_Invoice_Shows_A_Message()
    {
        var token = await GetAntiforgeryTokenAsync("/POS/Returns");

        var response = await PostFormAsync(
            "/POS/Returns/Lookup",
            token,
            ("invoiceNumber", "INV-DOES-NOT-EXIST"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var location = response.Headers.Location?.ToString();
        Assert.NotNull(location);
        Assert.StartsWith("/POS/Returns?notFound=", location);
    }

    [Fact]
    public async Task Looking_Up_A_Sale_Opens_The_Return_Form()
    {
        var saleId = await DemoSaleIdAsync();
        var token = await GetAntiforgeryTokenAsync("/POS/Returns");

        var response = await PostFormAsync(
            "/POS/Returns/Lookup",
            token,
            ("invoiceNumber", DemoInvoice));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/POS/Returns/Process/{saleId}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Processing_A_Return_Records_The_Refund()
    {
        var sale = await DemoSaleAsync();
        var line = sale.SaleItems.Single(i => i.Product.SKU == "BEV-002");

        var token = await GetAntiforgeryTokenAsync($"/POS/Returns/Process/{sale.SaleID}");

        var response = await PostFormAsync(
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

        var saleReturn = await Db.SaleReturns
            .Include(r => r.SaleReturnItems)
            .SingleAsync(r => r.SaleID == sale.SaleID);

        Assert.Equal(65.00m, saleReturn.TotalRefundAmount); // one Cola at 65.00
        Assert.Single(saleReturn.SaleReturnItems);
        Assert.Equal(1, saleReturn.SaleReturnItems.Single().Quantity);
    }

    [Fact]
    public async Task Returning_More_Than_Was_Sold_Is_Rejected()
    {
        var sale = await DemoSaleAsync();
        var line = sale.SaleItems.Single(i => i.Product.SKU == "BEV-002");

        // Return the full two units first.
        var token = await GetAntiforgeryTokenAsync($"/POS/Returns/Process/{sale.SaleID}");
        var first = await PostFormAsync(
            $"/POS/Returns/Process/{sale.SaleID}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SaleID", sale.SaleID.ToString()),
            ("InvoiceNumber", DemoInvoice),
            ("Items[0].SaleItemID", line.SaleItemID.ToString()),
            ("Items[0].QuantityToReturn", "2"),
            ("Reason", "All of them"));
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);

        // A third unit is not returnable.
        var secondToken = await GetAntiforgeryTokenAsync($"/POS/Returns/Process/{sale.SaleID}");
        var second = await PostFormAsync(
            $"/POS/Returns/Process/{sale.SaleID}",
            secondToken,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SaleID", sale.SaleID.ToString()),
            ("InvoiceNumber", DemoInvoice),
            ("Items[0].SaleItemID", line.SaleItemID.ToString()),
            ("Items[0].QuantityToReturn", "1"),
            ("Reason", "One too many"));
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        var (_, html) = await GetHtmlAsync($"/POS/Returns/Process/{sale.SaleID}");
        Assert.Contains("Can&#x27;t return", html);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.SaleReturns.CountAsync(r => r.SaleID == sale.SaleID));
    }

    [Fact]
    public async Task Voiding_A_Sale_That_Has_Returns_Is_Blocked()
    {
        var sale = await DemoSaleAsync();
        var line = sale.SaleItems.Single(i => i.Product.SKU == "BEV-002");

        var returnToken = await GetAntiforgeryTokenAsync($"/POS/Returns/Process/{sale.SaleID}");
        var returned = await PostFormAsync(
            $"/POS/Returns/Process/{sale.SaleID}",
            returnToken,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SaleID", sale.SaleID.ToString()),
            ("InvoiceNumber", DemoInvoice),
            ("Items[0].SaleItemID", line.SaleItemID.ToString()),
            ("Items[0].QuantityToReturn", "1"),
            ("Reason", "Defective"));
        Assert.Equal(HttpStatusCode.Redirect, returned.StatusCode);

        var colaAfterReturn = await QuantityAsync("BEV-002");
        var chipsAfterReturn = await QuantityAsync("SNK-001");

        var (_, detailsHtml) = await GetHtmlAsync($"/POS/Sales/Details/{sale.SaleID}");
        Assert.Contains("Has returns", detailsHtml);
        Assert.DoesNotContain("Void Sale", detailsHtml);

        var voidToken = ExtractAntiforgeryToken(detailsHtml);
        var voidResponse = await PostFormAsync($"/POS/Sales/Void/{sale.SaleID}", voidToken);
        Assert.Equal(HttpStatusCode.Redirect, voidResponse.StatusCode);

        var (_, afterHtml) = await GetHtmlAsync($"/POS/Sales/Details/{sale.SaleID}");
        Assert.Contains("has returns on it", afterHtml);

        Db.ChangeTracker.Clear();
        var reloaded = await Db.Sales.SingleAsync(s => s.SaleID == sale.SaleID);
        Assert.Equal(SaleStatus.Completed, reloaded.Status);
        Assert.Equal(colaAfterReturn, await QuantityAsync("BEV-002"));
        Assert.Equal(chipsAfterReturn, await QuantityAsync("SNK-001"));
    }

    // ------------------------------------------------------------------

    private async Task<int> QuantityAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Inventory
            .Where(i => i.Product.SKU == sku)
            .Select(i => i.QuantityOnHand)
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

    private async Task<MyERP.Domain.Entities.Sale> DemoSaleAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Sales
            .Include(s => s.SaleItems)
                .ThenInclude(i => i.Product)
            .SingleAsync(s => s.InvoiceNumber == DemoInvoice);
    }
}
