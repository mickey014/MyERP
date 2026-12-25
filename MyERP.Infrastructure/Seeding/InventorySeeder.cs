using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding
{
    /// <summary>
    /// Backfills a zero stock row for products that existed before the
    /// Inventory feature was implemented. Safe to run repeatedly.
    /// </summary>
    public sealed class InventorySeeder(ILogger<InventorySeeder> logger) : ISeeder
    {
        public string Feature => SeederFeatures.Inventory;

        public int Order => 30;

        public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
        {
            var productsWithoutStock = await db.Products
                .Where(p => !db.Inventory.Any(i => i.ProductID == p.ProductID))
                .ToListAsync(cancellationToken);

            foreach (var product in productsWithoutStock)
            {
                db.Inventory.Add(Inventory.CreateFor(product));
            }

            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Inventory seeder added {Added} stock row(s).",
                productsWithoutStock.Count);
        }
    }
}
