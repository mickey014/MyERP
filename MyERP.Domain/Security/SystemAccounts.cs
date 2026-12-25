namespace MyERP.Domain.Security;

/// <summary>
/// Built-in accounts with special protection. The seeded administrator uses
/// <see cref="SuperAdminEmail"/>; it is recognised as the super admin and can't
/// be deactivated or reactivated.
/// </summary>
public static class SystemAccounts
{
    public const string SuperAdminEmail = "admin@businesserp.local";

    public static bool IsSuperAdmin(string? email)
        => string.Equals(email?.Trim(), SuperAdminEmail, StringComparison.OrdinalIgnoreCase);
}
