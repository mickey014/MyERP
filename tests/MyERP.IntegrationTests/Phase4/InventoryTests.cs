using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase4;

/// <summary>Phase 4: stock levels and adjustments.</summary>
public class InventoryTests : IntegrationTestBase
{
    public InventoryTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Inventory_Page_Renders_With_Seeded_Products()
    {
        var (status, html) = await GetHtmlAsync("/POS/Inventory");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("BEV-001", html);
    }

    [Fact]
    public async Task Adjust_Page_Renders_For_A_Product()
    {
        var productId = await ProductIdAsync("BEV-001");

        var (status, html) = await GetHtmlAsync($"/POS/Inventory/Adjust/{productId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Bottled Water 500ml", html);
    }

    [Fact]
    public async Task Adding_Stock_Increases_On_Hand()
    {
        var productId = await ProductIdAsync("BEV-001");

        var response = await AdjustAsync(productId, "Add", 10, "Initial stock");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/POS/Inventory", response.Headers.Location?.OriginalString);
        Assert.Equal(10, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Removing_Stock_Decreases_On_Hand()
    {
        var productId = await ProductIdAsync("BEV-001");

        await AdjustAsync(productId, "Add", 10, "Load");
        var response = await AdjustAsync(productId, "Remove", 4, "Shrinkage");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(6, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Setting_Stock_Overwrites_The_Count()
    {
        var productId = await ProductIdAsync("BEV-001");

        await AdjustAsync(productId, "Add", 10, "Load");
        var response = await AdjustAsync(productId, "Set", 42, "Counted");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(42, await QuantityAsync(productId));
    }

    [Fact]
    public async Task Removing_More_Than_On_Hand_Is_Rejected()
    {
        var productId = await ProductIdAsync("BEV-001");

        var response = await AdjustAsync(productId, "Remove", 5, "Too much");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Cannot remove", html);

        Assert.Equal(0, await QuantityAsync(productId));
    }

    // ------------------------------------------------------------------

    private async Task<int> ProductIdAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Products
            .Where(p => p.SKU == sku)
            .Select(p => p.ProductID)
            .SingleAsync();
    }

    private async Task<int> QuantityAsync(int productId)
    {
        Db.ChangeTracker.Clear();
        return await Db.Inventory
            .Where(i => i.ProductID == productId)
            .Select(i => i.QuantityOnHand)
            .SingleAsync();
    }

    private async Task<HttpResponseMessage> AdjustAsync(
        int productId,
        string mode,
        int quantity,
        string remarks)
    {
        var token = await GetAntiforgeryTokenAsync($"/POS/Inventory/Adjust/{productId}");

        return await PostFormAsync(
            $"/POS/Inventory/Adjust/{productId}",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Mode", mode),
            ("Quantity", quantity.ToString()),
            ("Remarks", remarks));
    }
}
