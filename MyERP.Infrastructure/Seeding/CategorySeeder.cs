using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

public sealed class CategorySeeder(ILogger<CategorySeeder> logger) : ISeeder
{
    public string Feature => SeederFeatures.Categories;

    public int Order => 10;

    private static readonly (string Name, string Description)[] Categories =
    [
        ("Beverages", "Soft drinks, juices, water and other drinks."),
        ("Snacks", "Chips, biscuits, candies and quick bites."),
        ("Household", "Cleaning and everyday household supplies.")
    ];

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var existing = await db.Categories
            .Select(c => c.Name)
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var (name, description) in Categories)
        {
            if (existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            db.Categories.Add(Category.Create(name, description));
            added++;
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Category seeder added {Added} categor(ies).", added);
    }
}
