namespace MyERP.Infrastructure.Persistence;

/// <summary>
/// Per-feature switch for development/staging seeders. Stored in the database so
/// each feature can be enabled or disabled without a code change.
/// </summary>
public class SeederFlag
{
    /// <summary>Seeder feature name, e.g. "Categories" or "Products" (primary key).</summary>
    public string Feature { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTime? LastRunAtUtc { get; set; }
}
