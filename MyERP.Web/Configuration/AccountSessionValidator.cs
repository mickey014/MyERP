using Microsoft.EntityFrameworkCore;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Web.Configuration;

/// <summary>
/// Authoritative check that a signed-in account is still allowed to use the
/// application: not locked/deactivated and not past its fixed access expiry.
/// </summary>
public sealed class AccountSessionValidator(ApplicationDbContext db)
{
    public async Task<bool> IsSessionValidAsync(string userId, CancellationToken cancellationToken)
    {
        var state = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new { user.LockoutEnd, user.AccessExpiresAtUtc })
            .SingleOrDefaultAsync(cancellationToken);

        if (state is null)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        if (state.LockoutEnd.HasValue && state.LockoutEnd.Value > now)
        {
            return false;
        }

        return !state.AccessExpiresAtUtc.HasValue || state.AccessExpiresAtUtc.Value > DateTime.UtcNow;
    }
}
