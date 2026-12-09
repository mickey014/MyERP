using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Enums;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase5;

/// <summary>Phase 5: sales history, sale details/void, and payment history.</summary>
public class SalesAndPaymentsTests : IntegrationTestBase
{
    private const string DemoInvoice = "INV-DEMO-0001";

    public SalesAndPaymentsTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Sales_Page_Lists_The_Seeded_Sale()
    {
        var (status, html) = await GetHtmlAsync("/POS/Sales");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(DemoInvoice, html);
    }

    [Fact]
    public async Task Sale_Details_Renders_The_Receipt()
    {
        var saleId = await DemoSaleIdAsync();

        var (status, html) = await GetHtmlAsync($"/POS/Sales/Details/{saleId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(DemoInvoice, html);
        Assert.Contains("Cola 1.5L", html);
    }

    [Fact]
    public async Task Voiding_A_Sale_Restores_Stock()
    {
        var saleId = await DemoSaleIdAsync();
        var token = await SaleDetailsTokenAsync(saleId);

        var response = await PostFormAsync($"/POS/Sales/Void/{saleId}", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/POS/Sales/Details/{saleId}", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();

        var sale = await Db.Sales.SingleAsync(s => s.SaleID == saleId);
        Assert.Equal(SaleStatus.Voided, sale.Status);

        // The seeded sale took 2 Cola and 3 chips; voiding puts them back.
        Assert.Equal(2, await QuantityAsync("BEV-002"));
        Assert.Equal(3, await QuantityAsync("SNK-001"));
    }

    [Fact]
    public async Task Voiding_Twice_Does_Not_Restore_Stock_Again()
    {
        var saleId = await DemoSaleIdAsync();
        var token = await SaleDetailsTokenAsync(saleId);

        await PostFormAsync($"/POS/Sales/Void/{saleId}", token);
        var second = await PostFormAsync($"/POS/Sales/Void/{saleId}", token);

        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(2, await QuantityAsync("BEV-002"));
        Assert.Equal(3, await QuantityAsync("SNK-001"));
    }

    [Fact]
    public async Task Payments_Page_Lists_The_Seeded_Payment()
    {
        var (status, html) = await GetHtmlAsync("/POS/Payments");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(DemoInvoice, html);
        Assert.Contains("Cash", html);
    }

    // ------------------------------------------------------------------

    private async Task<long> DemoSaleIdAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Sales
            .Where(s => s.InvoiceNumber == DemoInvoice)
            .Select(s => s.SaleID)
            .SingleAsync();
    }

    private async Task<string> SaleDetailsTokenAsync(long saleId)
    {
        var (status, html) = await GetHtmlAsync($"/POS/Sales/Details/{saleId}");
        Assert.Equal(HttpStatusCode.OK, status);
        return ExtractAntiforgeryToken(html);
    }

    private async Task<int> QuantityAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Inventory
            .Where(i => i.Product.SKU == sku)
            .Select(i => i.QuantityOnHand)
            .SingleAsync();
    }
}
