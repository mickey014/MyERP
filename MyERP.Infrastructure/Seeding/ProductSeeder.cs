using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

public sealed class ProductSeeder(ILogger<ProductSeeder> logger) : ISeeder
{
    public string Feature => SeederFeatures.Products;

    public int Order => 20;

    private static readonly
        (string Sku, string Name, string CategoryName, decimal CostPrice, decimal SellingPrice, int ReorderLevel)[] Products =
    [
        ("BEV-001", "Bottled Water 500ml", "Beverages", 8.00m, 12.00m, 24),
        ("BEV-002", "Cola 1.5L", "Beverages", 45.00m, 65.00m, 12),
        ("BEV-003", "Orange Juice 1L", "Beverages", 55.00m, 80.00m, 10),
        ("SNK-001", "Potato Chips 50g", "Snacks", 12.00m, 20.00m, 30),
        ("SNK-002", "Chocolate Chip Cookies", "Snacks", 25.00m, 35.00m, 20),
        ("SNK-003", "Salted Peanuts 100g", "Snacks", 18.00m, 28.00m, 25),
        ("HHD-001", "Dishwashing Liquid 500ml", "Household", 40.00m, 60.00m, 15),
        ("HHD-002", "Laundry Powder 1kg", "Household", 90.00m, 130.00m, 10)
    ];

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var categoryIds = (await db.Categories
                .Select(c => new { c.CategoryID, c.Name })
                .ToListAsync(cancellationToken))
            .ToDictionary(c => c.Name, c => c.CategoryID, StringComparer.OrdinalIgnoreCase);

        var existingSkus = await db.Products
            .Select(p => p.SKU)
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var product in Products)
        {
            if (existingSkus.Contains(product.Sku, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!categoryIds.TryGetValue(product.CategoryName, out var categoryId))
            {
                logger.LogWarning(
                    "Skipping product {Sku}: category '{Category}' does not exist.",
                    product.Sku,
                    product.CategoryName);

                continue;
            }

            var now = DateTime.UtcNow;

            db.Products.Add(new Product
            {
                SKU = product.Sku,
                Name = product.Name,
                CategoryID = categoryId,
                CostPrice = product.CostPrice,
                SellingPrice = product.SellingPrice,
                ReorderLevel = product.ReorderLevel,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });

            added++;
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Product seeder added {Added} product(s).", added);
    }
}
