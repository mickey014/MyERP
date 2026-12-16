using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace MyERP.Web.Configuration;

public static class SessionPolicy
{
    /// <summary>
    /// How long the current user may be inactive before being signed out, in
    /// seconds — or 0 when no timeout applies (nobody signed in, or a remembered
    /// session on an installation that exempts those). The layout hands this
    /// number to the browser script.
    /// </summary>
    public static async Task<int> GetIdleTimeoutSecondsAsync(HttpContext context, AuthSettings settings)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return 0;
        }

        if (settings.RememberedSessionsSkipIdleTimeout)
        {
            var result = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            if (result.Succeeded && result.Properties?.IsPersistent == true)
            {
                return 0;
            }
        }

        return settings.IdleTimeoutMinutesClamped * 60;
    }
}
