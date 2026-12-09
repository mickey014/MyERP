using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase5;

/// <summary>Phase 5: the Terminal checkout JSON endpoints.</summary>
public class TerminalCheckoutTests : IntegrationTestBase
{
    public TerminalCheckoutTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Terminal_Page_Renders()
    {
        var (status, html) = await GetHtmlAsync("/POS/Terminal");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Current Sale", html);
    }

    [Fact]
    public async Task Checkout_Creates_A_Sale()
    {
        const string sku = "BEV-001";
        var productId = await AddStockAsync(sku, 10);
        var key = Guid.NewGuid();

        var body = new
        {
            items = new[] { new { productID = productId, quantity = 2m } },
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = key
        };

        var token = await GetAntiforgeryTokenAsync("/POS/Terminal");
        var response = await PostJsonAsync("/POS/Terminal/Checkout", body, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("success").GetBoolean());

        var invoiceNumber = json.GetProperty("invoiceNumber").GetString();
        Assert.StartsWith("INV-", invoiceNumber);

        // BEV-001 sells for 12.00, two units = 24.00, tendered 100.00 -> 76.00 change.
        Assert.Equal(24.00m, json.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(100.00m, json.GetProperty("amountTendered").GetDecimal());
        Assert.Equal(76.00m, json.GetProperty("changeDue").GetDecimal());

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Sales.CountAsync(s => s.IdempotencyKey == key));
        Assert.Equal(8, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Replayed_Checkout_Returns_The_Original_Sale()
    {
        var productId = await AddStockAsync("BEV-001", 10);
        var key = Guid.NewGuid();

        var body = new
        {
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = key
        };

        var token = await GetAntiforgeryTokenAsync("/POS/Terminal");

        var first = await ReadCheckoutAsync(await PostJsonAsync("/POS/Terminal/Checkout", body, token));
        var second = await ReadCheckoutAsync(await PostJsonAsync("/POS/Terminal/Checkout", body, token));

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Equal(first.SaleId, second.SaleId);
        Assert.Equal(first.InvoiceNumber, second.InvoiceNumber);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Sales.CountAsync(s => s.IdempotencyKey == key));
        Assert.Equal(9, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Checkout_With_No_Stock_Is_Rejected()
    {
        Db.ChangeTracker.Clear();
        var productId = await Db.Products
            .Where(p => p.SKU == "BEV-001")
            .Select(p => p.ProductID)
            .SingleAsync();

        var body = new
        {
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        };

        var token = await GetAntiforgeryTokenAsync("/POS/Terminal");
        var response = await PostJsonAsync("/POS/Terminal/Checkout", body, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.GetProperty("success").GetBoolean());

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Sales.CountAsync()); // only the seeded demo sale
    }

    [Fact]
    public async Task Quick_Add_Customer_Creates_A_Customer()
    {
        var (status, html) = await GetHtmlAsync("/POS/Terminal");
        Assert.Equal(HttpStatusCode.OK, status);
        var token = ExtractAntiforgeryToken(html);

        var key = Guid.NewGuid();
        var body = new
        {
            firstName = "Alice",
            lastName = "Reyes",
            phone = "0917-555-0000",
            idempotencyKey = key
        };

        var response = await PostJsonAsync("/POS/Terminal/QuickAddCustomer", body, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("success").GetBoolean());
        Assert.Equal("Alice Reyes", json.GetProperty("displayName").GetString());

        Db.ChangeTracker.Clear();
        Assert.Equal(3, await Db.Customers.CountAsync());
    }

    // ------------------------------------------------------------------

    private async Task<int> AddStockAsync(string sku, int quantity)
    {
        Db.ChangeTracker.Clear();
        var productId = await Db.Products
            .Where(p => p.SKU == sku)
            .Select(p => p.ProductID)
            .SingleAsync();

        var token = await GetAntiforgeryTokenAsync($"/POS/Inventory/Adjust/{productId}");
        var response = await PostFormAsync(
            $"/POS/Inventory/Adjust/{productId}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Mode", "Add"),
            ("Quantity", quantity.ToString()),
            ("Remarks", "Test stock"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return productId;
    }

    private async Task<int> QuantityAsync(int productId)
    {
        Db.ChangeTracker.Clear();
        return await Db.Inventory
            .Where(i => i.ProductID == productId)
            .Select(i => i.QuantityOnHand)
            .SingleAsync();
    }

    private static async Task<(bool Success, long SaleId, string? InvoiceNumber)> ReadCheckoutAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (
            json.GetProperty("success").GetBoolean(),
            json.GetProperty("saleId").GetInt64(),
            json.GetProperty("invoiceNumber").GetString());
    }
}
