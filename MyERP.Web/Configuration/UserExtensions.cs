using System.Security.Claims;

namespace MyERP.Web.Configuration;

public static class UserExtensions
{
    public const string FullNameClaim = "FullName";

    /// <summary>The signed-in user's AspNetUsers.Id.</summary>
    public static string? GetUserId(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>Full name if the user has one, otherwise their sign-in name (email).</summary>
    public static string GetDisplayName(this ClaimsPrincipal user)
    {
        var fullName = user.FindFirstValue(FullNameClaim);
        return !string.IsNullOrWhiteSpace(fullName) ? fullName : user.Identity?.Name ?? "User";
    }
}
