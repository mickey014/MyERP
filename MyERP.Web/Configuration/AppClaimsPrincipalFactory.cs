using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Web.Configuration;

/// <summary>
/// Adds the user's full name to their sign-in claims so the navbar can show it
/// on every page without a database lookup per request.
/// </summary>
public sealed class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(UserExtensions.FullNameClaim, user.FullName ?? string.Empty));
        return identity;
    }
}
