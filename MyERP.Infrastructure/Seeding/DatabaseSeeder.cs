using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Runs the registered seeders in order. A seeder only runs when its
/// <see cref="SeederFlag"/> row exists and is enabled; missing flags are
/// created enabled so a new feature is seeded by default.
/// </summary>
public sealed class DatabaseSeeder
{
    private readonly ApplicationDbContext db;
    private readonly IReadOnlyList<ISeeder> seeders;
    private readonly ILogger<DatabaseSeeder> logger;

    public DatabaseSeeder(
        ApplicationDbContext db,
        IEnumerable<ISeeder> seeders,
        ILogger<DatabaseSeeder> logger)
    {
        this.db = db;
        this.seeders = seeders.OrderBy(s => s.Order).ToList();
        this.logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var flags = await db.SeederFlags
            .ToDictionaryAsync(f => f.Feature, cancellationToken);

        foreach (var seeder in seeders)
        {
            if (flags.ContainsKey(seeder.Feature))
            {
                continue;
            }

            var flag = new SeederFlag
            {
                Feature = seeder.Feature,
                IsEnabled = true
            };

            db.SeederFlags.Add(flag);
            flags[seeder.Feature] = flag;
        }

        await db.SaveChangesAsync(cancellationToken);

        foreach (var seeder in seeders)
        {
            var flag = flags[seeder.Feature];

            if (!flag.IsEnabled)
            {
                logger.LogInformation(
                    "Seeder '{Feature}' is disabled; skipping.",
                    seeder.Feature);

                continue;
            }

            logger.LogInformation("Running seeder '{Feature}'.", seeder.Feature);

            await seeder.SeedAsync(db, cancellationToken);

            flag.LastRunAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("Seeding finished.");
    }
}
