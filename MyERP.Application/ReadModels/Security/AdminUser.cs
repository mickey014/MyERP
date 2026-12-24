namespace MyERP.Application.ReadModels.Security;

/// <summary>One account row for the Admin Users screen.</summary>
public sealed class AdminUser
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSuperAdmin { get; set; }
    public DateTime? AccessExpiresAtUtc { get; set; }
}
