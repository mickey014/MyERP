using Microsoft.AspNetCore.Identity;

namespace MyERP.Infrastructure.Persistence;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// When set, the account is signed out and automatically deactivated at
    /// this UTC instant. Null means no fixed access expiry.
    /// </summary>
    public DateTime? AccessExpiresAtUtc { get; set; }

    public bool IsAccessExpired(DateTime utcNow)
        => AccessExpiresAtUtc.HasValue && AccessExpiresAtUtc.Value <= utcNow;
}