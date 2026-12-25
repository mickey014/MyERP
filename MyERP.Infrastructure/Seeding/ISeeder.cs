using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// One seedable feature. Each implementation is gated by a matching
/// <see cref="SeederFlag"/> row and must be safe to run more than once.
/// </summary>
public interface ISeeder
{
    /// <summary>Feature name; matches <see cref="SeederFlag.Feature"/>.</summary>
    string Feature { get; }

    /// <summary>Lower runs first (e.g. Categories before Products).</summary>
    int Order { get; }

    Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken);
}
