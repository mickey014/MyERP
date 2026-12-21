using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase13;

/// <summary>
/// Phase 13: the validation sweep across checkout, returns, follow-ups and the
/// query-string filters that used to overflow into 500s.
/// </summary>
public class ValidationSweepTests : IntegrationTestBase
{
    private const string DemoInvoice = "INV-DEMO-0001";
    private const string DemoCustomerCode = "CUST-DEMO-001";
    private const string SeededOverdueFollowUp = "Confirm renewal quantities with Maria.";

    public ValidationSweepTests(MyERPWebFactory factory) : base(factory)
    {
    }

    // ------------------------------------------------------------------
    // Checkout JSON validation
    // ------------------------------------------------------------------

    [Fact]
    public async Task Checkout_Empty_Cart_Is_Rejected()
    {
        var (success, error) = await CheckoutAsync(new
        {
            items = Array.Empty<object>(),
            payments = new[] { new { paymentMethodID = 1, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("The cart is empty.", error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Fact]
    public async Task Checkout_Fractional_Quantity_Is_Rejected_Without_Touching_Stock()
    {
        var productId = await AddStockAsync("BEV-001", 10);

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = productId, quantity = 1.5m } },
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("Every quantity must be a whole number from 1 to 1,000,000.", error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_000_001)]
    public async Task Checkout_Out_Of_Range_Quantity_Is_Rejected(int quantity)
    {
        var productId = await AddStockAsync("BEV-001", 10);

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = productId, quantity = (decimal)quantity } },
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("Every quantity must be a whole number from 1 to 1,000,000.", error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Checkout_Too_Many_Lines_Is_Rejected()
    {
        var lines = Enumerable.Range(0, 201)
            .Select(_ => new { productID = 1, quantity = 1m })
            .ToArray();

        var (success, error) = await CheckoutAsync(new
        {
            items = lines,
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("A sale can have at most 200 lines.", error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Fact]
    public async Task Checkout_Too_Many_Payments_Is_Rejected()
    {
        var payments = Enumerable.Range(0, 21)
            .Select(_ => new { paymentMethodID = 1, amount = 1m, referenceNumber = (string?)null })
            .ToArray();

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = 1, quantity = 1m } },
            payments,
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("A sale can have at most 20 payments.", error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(1.234, 0)]
    [InlineData(0, 1.234)]
    public async Task Checkout_Invalid_Discount_Or_Tax_Is_Rejected(decimal discount, decimal tax)
    {
        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = 1, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount = 100m, referenceNumber = (string?)null } },
            discountAmount = discount,
            taxAmount = tax,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal(
            "Discount and tax must be amounts of zero or more, with at most 2 decimal places.",
            error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Fact]
    public async Task Checkout_Discount_Greater_Than_Subtotal_Is_Rejected()
    {
        var productId = await AddStockAsync("BEV-001", 10);

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 13m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Contains("can't be more than the subtotal", error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(12.345)]
    public async Task Checkout_Invalid_Payment_Amount_Is_Rejected(decimal amount)
    {
        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = 1, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal(
            "Each payment must be an amount of zero or more, with at most 2 decimal places.",
            error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Fact]
    public async Task Checkout_Overlong_Payment_Reference_Is_Rejected()
    {
        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = 1, quantity = 1m } },
            payments = new[]
            {
                new { paymentMethodID = 1, amount = 100m, referenceNumber = new string('R', 101) }
            },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("Payment reference numbers can be at most 100 characters.", error);
        Assert.Equal(1, await SaleCountAsync());
    }

    [Fact]
    public async Task Checkout_Inactive_Customer_Is_Rejected()
    {
        var productId = await AddStockAsync("BEV-001", 10);
        var customerId = await CustomerIdAsync(DemoCustomerCode);

        Db.ChangeTracker.Clear();
        var customer = await Db.Customers.SingleAsync(c => c.CustomerID == customerId);
        customer.Deactivate();
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (success, error) = await CheckoutAsync(new
        {
            customerID = customerId,
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 1, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal(
            "That customer is no longer available. Pick another, or sell to a walk-in.",
            error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Checkout_Unknown_Payment_Method_Is_Rejected()
    {
        var productId = await AddStockAsync("BEV-001", 10);

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 99, amount = 50m, referenceNumber = (string?)null } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("Choose a valid payment method for each payment.", error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Checkout_Inactive_Payment_Method_Is_Rejected()
    {
        var productId = await AddStockAsync("BEV-001", 10);

        Db.ChangeTracker.Clear();
        var method = await Db.PaymentMethods.SingleAsync(m => m.PaymentMethodID == 2);
        method.Deactivate();
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (success, error) = await CheckoutAsync(new
        {
            items = new[] { new { productID = productId, quantity = 1m } },
            payments = new[] { new { paymentMethodID = 2, amount = 50m, referenceNumber = "GC-1" } },
            discountAmount = 0m,
            taxAmount = 0m,
            idempotencyKey = Guid.NewGuid()
        });

        Assert.False(success);
        Assert.Equal("Choose a valid payment method for each payment.", error);
        Assert.Equal(1, await SaleCountAsync());
        Assert.Equal(10, await QuantityAsync(productId));
    }

    // ------------------------------------------------------------------
    // Returns
    // ------------------------------------------------------------------

    [Fact]
    public async Task Return_With_Fractional_Quantity_Is_Rejected_With_The_Quantity_Message()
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
            ("Items[0].QuantityToReturn", "1.5"),
            ("Reason", "Defective"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            $"/POS/Returns/Process/{sale.SaleID}",
            response.Headers.Location?.OriginalString);

        var (status, html) = await GetHtmlAsync($"/POS/Returns/Process/{sale.SaleID}");
        Assert.Equal(HttpStatusCode.OK, status);

        var decoded = WebUtility.HtmlDecode(html);
        Assert.Contains("Return quantities must be whole numbers.", decoded);
        Assert.DoesNotContain("reason is too long", decoded, StringComparison.OrdinalIgnoreCase);

        Db.ChangeTracker.Clear();
        Assert.Equal(0, await Db.SaleReturns.CountAsync(r => r.SaleID == sale.SaleID));
    }

    // ------------------------------------------------------------------
    // Follow-ups
    // ------------------------------------------------------------------

    [Fact]
    public async Task FollowUp_Create_With_Past_DueDate_Is_Rejected()
    {
        var customerId = await CustomerIdAsync(DemoCustomerCode);
        var token = await GetAntiforgeryTokenAsync("/CRM/FollowUps/Create");
        var before = await Db.FollowUps.CountAsync();
        var notes = $"Past reminder {Guid.NewGuid():N}";

        var response = await PostFormAsync(
            "/CRM/FollowUps/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("DueDate", "2020-01-01"),
            ("Notes", notes),
            ("CustomerId", customerId.ToString()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("A follow-up can't be due in the past.", html);

        Db.ChangeTracker.Clear();
        Assert.Equal(before, await Db.FollowUps.CountAsync());
        Assert.False(await Db.FollowUps.AnyAsync(f => f.Notes == notes));
    }

    [Fact]
    public async Task FollowUp_Edit_Can_Keep_An_Overdue_Date_But_Not_Move_To_Another_Past_Date()
    {
        Db.ChangeTracker.Clear();
        var overdue = await Db.FollowUps.SingleAsync(f => f.Notes == SeededOverdueFollowUp);
        var id = overdue.FollowUpID;
        var originalDate = overdue.DueDate.Date;

        var token = await GetAntiforgeryTokenAsync($"/CRM/FollowUps/Edit/{id}");
        var saved = await PostFormAsync(
            $"/CRM/FollowUps/Edit/{id}",
            token,
            ("DueDate", originalDate.ToString("yyyy-MM-dd")),
            ("Notes", "Overdue note edited"));

        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.Equal("/CRM/FollowUps", saved.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var updated = await Db.FollowUps.SingleAsync(f => f.FollowUpID == id);
        Assert.Equal(originalDate, updated.DueDate);
        Assert.Equal("Overdue note edited", updated.Notes);

        var secondToken = await GetAntiforgeryTokenAsync($"/CRM/FollowUps/Edit/{id}");
        var moved = await PostFormAsync(
            $"/CRM/FollowUps/Edit/{id}",
            secondToken,
            ("DueDate", originalDate.AddDays(-1).ToString("yyyy-MM-dd")),
            ("Notes", "Should not save"));

        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);

        var html = WebUtility.HtmlDecode(await moved.Content.ReadAsStringAsync());
        Assert.Contains("A follow-up can't be moved to a date in the past.", html);

        Db.ChangeTracker.Clear();
        var unchanged = await Db.FollowUps.SingleAsync(f => f.FollowUpID == id);
        Assert.Equal(originalDate, unchanged.DueDate);
        Assert.Equal("Overdue note edited", unchanged.Notes);
    }

    // ------------------------------------------------------------------
    // Query-string guards
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("/POS/Sales?toDate=9999-12-31")]
    [InlineData("/POS/Sales?fromDate=9999-12-31&toDate=9999-12-31")]
    [InlineData("/POS/Payments?toDate=9999-12-31")]
    [InlineData("/Admin/AuditLog?page=2147483647&toDate=9999-12-31")]
    [InlineData("/Admin/AuditLog?page=-5")]
    [InlineData("/Reports/Sales?toDate=9999-12-31")]
    [InlineData("/Reports/Pipeline?fromDate=9999-01-01&toDate=9999-12-31")]
    [InlineData("/Reports/Customers?toDate=9999-12-31")]
    public async Task Out_Of_Range_Query_Filters_Return_200_Not_500(string path)
    {
        var (status, _) = await GetHtmlAsync(path);

        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Theory]
    [InlineData("/Reports/Sales/Export?toDate=9999-12-31")]
    [InlineData("/Reports/Pipeline/Export?fromDate=9999-01-01&toDate=9999-12-31")]
    [InlineData("/Reports/Customers/Export?toDate=9999-12-31")]
    public async Task Out_Of_Range_Export_Filters_Return_200_Not_500(string path)
    {
        var response = await Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private async Task<(bool Success, string? Error)> CheckoutAsync(object body)
    {
        var token = await GetAntiforgeryTokenAsync("/POS/Terminal");
        var response = await PostJsonAsync("/POS/Terminal/Checkout", body, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (
            json.GetProperty("success").GetBoolean(),
            json.TryGetProperty("errorMessage", out var error) ? error.GetString() : null);
    }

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

    private async Task<int> SaleCountAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Sales.CountAsync();
    }

    private async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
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
