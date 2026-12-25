namespace MyERP.Infrastructure.Persistence;

/// <summary>
/// Database schemas, one per module. Every entity table must be mapped to one
/// of these schemas; <see cref="ApplicationDbContext"/> enforces this at model
/// build time so a new entity cannot silently fall back to dbo.
/// </summary>
public static class Schemas
{
    // Cross-module master data.
    public const string Shared = "shared";

    // Administration: Identity and audit.
    public const string Admin = "admin";

    // POS System.
    public const string Pos = "pos";

    // CRM System.
    public const string Crm = "crm";

    // Inventory.
    public const string Inventory = "inventory";

    // Technical/infrastructure tables.
    public const string Platform = "platform";

    // Reserved for future modules.
    public const string Reports = "reports";
    public const string Purchasing = "purchasing";
    public const string Accounting = "accounting";
    public const string Hr = "hr";
    public const string Payroll = "payroll";
    public const string Portal = "portal";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Shared,
        Admin,
        Pos,
        Crm,
        Inventory,
        Platform,
        Reports,
        Purchasing,
        Accounting,
        Hr,
        Payroll,
        Portal
    };
}
