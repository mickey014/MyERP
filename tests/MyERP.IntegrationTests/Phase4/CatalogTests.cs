using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase4;

/// <summary>Phase 4: the POS catalog — categories and products.</summary>
public class CatalogTests : IntegrationTestBase
{
    public CatalogTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Category_Page_Lists_Seeded_Categories()
    {
        var (status, html) = await GetHtmlAsync("/POS/Categories");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Beverages", html);
    }

    [Fact]
    public async Task Creating_A_Category_Persists_It()
    {
        var token = await GetAntiforgeryTokenAsync("/POS/Categories/Create");
        var key = Guid.NewGuid();

        var response = await PostFormAsync(
            "/POS/Categories/Create",
            token,
            ("IdempotencyKey", key.ToString()),
            ("Name", "Frozen Goods"),
            ("Description", "Freezer aisle."));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/POS/Categories", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var created = await Db.Categories.SingleOrDefaultAsync(c => c.Name == "Frozen Goods");

        Assert.NotNull(created);
        Assert.Equal("Freezer aisle.", created!.Description);
    }

    [Fact]
    public async Task Duplicate_Category_Name_Is_Rejected()
    {
        var token = await GetAntiforgeryTokenAsync("/POS/Categories/Create");

        var response = await PostFormAsync(
            "/POS/Categories/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Name", "Beverages"),
            ("Description", "Already taken."));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("already exists", html);

        Db.ChangeTracker.Clear();
        Assert.Equal(3, await Db.Categories.CountAsync());
    }

    [Fact]
    public async Task Replayed_Category_Create_Adds_Only_One_Row()
    {
        var token = await GetAntiforgeryTokenAsync("/POS/Categories/Create");
        var key = Guid.NewGuid();

        var first = await PostFormAsync(
            "/POS/Categories/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("Name", "Replay Category"),
            ("Description", "One only."));

        var second = await PostFormAsync(
            "/POS/Categories/Create", token,
            ("IdempotencyKey", key.ToString()),
            ("Name", "Replay Category"),
            ("Description", "One only."));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Categories.CountAsync(c => c.Name == "Replay Category"));
    }

    [Fact]
    public async Task Creating_A_Product_Persists_It_With_A_Stock_Row()
    {
        Db.ChangeTracker.Clear();
        var categoryId = await Db.Categories
            .Where(c => c.Name == "Beverages")
            .Select(c => c.CategoryID)
            .SingleAsync();

        var token = await GetAntiforgeryTokenAsync("/POS/Products/Create");

        var response = await PostFormAsync(
            "/POS/Products/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SKU", "BEV-900"),
            ("Barcode", "900000000001"),
            ("Name", "Sparkling Water"),
            ("CategoryID", categoryId.ToString()),
            ("Description", "A test product."),
            ("CostPrice", "10.00"),
            ("SellingPrice", "15.00"),
            ("ReorderLevel", "5"),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/POS/Products", response.Headers.Location?.OriginalString);

        Db.ChangeTracker.Clear();
        var product = await Db.Products.SingleOrDefaultAsync(p => p.SKU == "BEV-900");

        Assert.NotNull(product);
        Assert.Equal(15.00m, product!.SellingPrice);
        Assert.Equal(categoryId, product.CategoryID);

        var stock = await Db.Inventory.SingleOrDefaultAsync(i => i.ProductID == product.ProductID);
        Assert.NotNull(stock);
        Assert.Equal(0, stock!.QuantityOnHand);
    }

    [Fact]
    public async Task Duplicate_Product_Sku_Is_Rejected()
    {
        Db.ChangeTracker.Clear();
        var categoryId = await Db.Categories
            .Where(c => c.Name == "Beverages")
            .Select(c => c.CategoryID)
            .SingleAsync();

        var token = await GetAntiforgeryTokenAsync("/POS/Products/Create");

        var response = await PostFormAsync(
            "/POS/Products/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("SKU", "BEV-001"),
            ("Barcode", string.Empty),
            ("Name", "Cloned Water"),
            ("CategoryID", categoryId.ToString()),
            ("Description", string.Empty),
            ("CostPrice", "1.00"),
            ("SellingPrice", "2.00"),
            ("ReorderLevel", "1"),
            ("IsActive", "true"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("already uses the SKU", html);

        Db.ChangeTracker.Clear();
        Assert.Equal(8, await Db.Products.CountAsync());
    }
}
