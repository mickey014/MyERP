using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Web.Configuration;

public enum EntraIdSignInOutcome
{
    Succeeded,
    TenantMismatch,
    NoMatchingAccount,
    AdminLoginRequired,
    AccountUnavailable,
    LinkFailed,
    SignInFailed
}

public sealed record EntraIdSignInResult(
    EntraIdSignInOutcome Outcome,
    ApplicationUser? User = null,
    string? Email = null)
{
    public bool Succeeded => Outcome == EntraIdSignInOutcome.Succeeded;
}

/// <summary>
/// Maps an authenticated Microsoft Entra ID identity onto an existing local
/// MyERP user. It never creates a user and never takes roles from Entra:
/// the user must already exist locally, and the normal Identity cookie is
/// issued with the local user's roles by SignInManager.
/// </summary>
public sealed class EntraIdAccountLinker(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IOptions<EntraIdSettings> settings)
{
    public async Task<EntraIdSignInResult> SignInAsync(ExternalLoginInfo info)
    {
        var email = FindEmail(info.Principal);

        var tenantId = info.Principal.FindFirstValue("tid");
        if (!string.Equals(tenantId, settings.Value.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return new EntraIdSignInResult(EntraIdSignInOutcome.TenantMismatch, Email: email);
        }

        var user = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return new EntraIdSignInResult(EntraIdSignInOutcome.NoMatchingAccount, Email: email);
            }

            // Only a pre-existing local account can be linked; unknown directory
            // users are refused rather than silently provisioned into the ERP.
            user = await userManager.FindByEmailAsync(email.Trim());
            if (user is null)
            {
                return new EntraIdSignInResult(EntraIdSignInOutcome.NoMatchingAccount, Email: email);
            }

            var added = await userManager.AddLoginAsync(user, info);
            if (!added.Succeeded)
            {
                // Another request may have linked the same login concurrently.
                user = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
                if (user is null)
                {
                    return new EntraIdSignInResult(EntraIdSignInOutcome.LinkFailed, Email: email);
                }
            }
        }

        var knownEmail = user.Email ?? email;

        if (await userManager.IsLockedOutAsync(user)
            || user.IsAccessExpired(DateTime.UtcNow)
            || !await signInManager.CanSignInAsync(user))
        {
            return new EntraIdSignInResult(EntraIdSignInOutcome.AccountUnavailable, user, knownEmail);
        }

        var signIn = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: false);

        if (signIn.Succeeded)
        {
            return new EntraIdSignInResult(EntraIdSignInOutcome.Succeeded, user, knownEmail);
        }

        var outcome = signIn.IsLockedOut || signIn.IsNotAllowed || signIn.RequiresTwoFactor
            ? EntraIdSignInOutcome.AccountUnavailable
            : EntraIdSignInOutcome.SignInFailed;

        return new EntraIdSignInResult(outcome, user, knownEmail);
    }

    private static string? FindEmail(ClaimsPrincipal principal)
    {
        var email = principal.FindFirstValue("email")
            ?? principal.FindFirstValue("preferred_username");

        return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }
}
