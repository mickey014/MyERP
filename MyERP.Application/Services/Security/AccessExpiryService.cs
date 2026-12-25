using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Security;

namespace MyERP.Application.Services.Security;

/// <summary>
/// Applies the expiry rule: once an account's access time has passed, it is
/// deactivated permanently (until an administrator reactivates it) and its
/// open sessions are told to end.
/// </summary>
public sealed class AccessExpiryService(
    IUserAdminRepository users,
    IAuditTrail audit,
    ISessionNotifier notifier) : IAccessExpiryService
{
    public async Task<int> DeactivateExpiredAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var expired = await users.ListExpiredActiveAsync(now, cancellationToken);
        var deactivated = 0;

        foreach (var target in expired)
        {
            if (target.IsSuperAdmin)
            {
                continue;
            }

            var changed = await users.SetActiveAsync(target.Id, active: false, cancellationToken);
            if (!changed.Succeeded)
            {
                continue;
            }

            await audit.LogAsync(
                "Deactivated user (access expired)",
                "User",
                target.Id,
                newValues: new { target.Email, target.FullName, target.AccessExpiresAtUtc },
                cancellationToken: cancellationToken);

            await notifier.NotifySessionEndedAsync(target.Id, "expired", cancellationToken);
            deactivated++;
        }

        return deactivated;
    }
}
