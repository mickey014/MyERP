using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Infrastructure.Seeding;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase3;

/// <summary>Phase 3: EF Core schema, lookup seed data, seeder flags and idempotent seeding.</summary>
public class SeedingTests : IntegrationTestBase
{
    public SeedingTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Seed_Data_Is_Present_In_The_Database()
    {
        Db.ChangeTracker.Clear();

        Assert.Equal(3, await Db.Categories.CountAsync());
        Assert.Equal(8, await Db.Products.CountAsync());
        Assert.Equal(8, await Db.Inventory.CountAsync());
        Assert.Equal(2, await Db.Customers.CountAsync());
        Assert.Equal(1, await Db.Sales.CountAsync());
        Assert.Equal(1, await Db.Payments.CountAsync());
        Assert.Equal(4, await Db.Leads.CountAsync());
    }

    [Fact]
    public async Task Seeder_Flags_Are_Created_Enabled()
    {
        Db.ChangeTracker.Clear();

        var flags = await Db.SeederFlags.ToListAsync();

        Assert.Equal(6, flags.Count);
        Assert.All(flags, flag => Assert.True(flag.IsEnabled));
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.Identity);
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.Categories);
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.Products);
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.Inventory);
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.PosDemo);
        Assert.Contains(flags, flag => flag.Feature == SeederFeatures.CrmDemo);
    }

    [Fact]
    public async Task Seeding_Twice_Does_Not_Duplicate_Data()
    {
        var seeder = Services.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
        await seeder.SeedAsync();

        Db.ChangeTracker.Clear();

        Assert.Equal(3, await Db.Categories.CountAsync());
        Assert.Equal(8, await Db.Products.CountAsync());
        Assert.Equal(8, await Db.Inventory.CountAsync());
        Assert.Equal(2, await Db.Customers.CountAsync());
        Assert.Equal(1, await Db.Sales.CountAsync());
        Assert.Equal(4, await Db.Leads.CountAsync());
    }

    [Fact]
    public async Task Seeded_Categories_Render_On_The_Category_Page()
    {
        var (status, html) = await GetHtmlAsync("/POS/Categories");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Beverages", html);
        Assert.Contains("Snacks", html);
        Assert.Contains("Household", html);
    }

    [Fact]
    public async Task Seeded_Products_Render_On_The_Product_Page()
    {
        var (status, html) = await GetHtmlAsync("/POS/Products");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("BEV-001", html);
        Assert.Contains("SNK-001", html);
        Assert.Contains("HHD-002", html);
    }

    [Fact]
    public async Task Demo_Sale_Is_Seeded_With_A_Receipt()
    {
        Db.ChangeTracker.Clear();

        var sale = await Db.Sales
            .Include(s => s.SaleItems)
            .Include(s => s.Payments)
            .SingleAsync(s => s.InvoiceNumber == "INV-DEMO-0001");

        Assert.Equal(190.00m, sale.TotalAmount);
        Assert.Equal(2, sale.SaleItems.Count);
        Assert.Single(sale.Payments);
        Assert.Equal(200.00m, sale.Payments.Single().Amount);
    }
}
