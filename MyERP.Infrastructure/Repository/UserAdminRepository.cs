using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository;

/// <summary>
/// Identity-backed user administration: UserManager/RoleManager do the actual
/// account writes, including role changes, password resets and permanent lockout.
/// </summary>
public sealed class UserAdminRepository(
    UserManager<ApplicationUser> userManager) : IUserAdminRepository
{
    public async Task<IReadOnlyList<AdminUser>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUser>(users.Count);
        foreach (var user in users)
        {
            result.Add(await ToAdminUserAsync(user));
        }

        return result;
    }

    public async Task<AdminUser?> GetAsync(string id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is null ? null : await ToAdminUserAsync(user);
    }

    public async Task<bool> HasOtherActiveAdministratorAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var administrators = await userManager.GetUsersInRoleAsync(Domain.Security.AppRoles.Administrator);
        return administrators.Any(admin => admin.Id != userId && !IsLocked(admin));
    }

    public async Task<IReadOnlyList<AdminUser>> ListExpiredActiveAsync(
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var nowOffset = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        var users = await userManager.Users
            .Where(user => user.AccessExpiresAtUtc.HasValue
                && user.AccessExpiresAtUtc.Value <= utcNow
                && (user.LockoutEnd == null || user.LockoutEnd <= nowOffset))
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUser>(users.Count);
        foreach (var user in users)
        {
            result.Add(await ToAdminUserAsync(user));
        }

        return result;
    }

    public async Task<Result<string>> CreateAsync(
        string fullName,
        string email,
        string password,
        string role,
        DateTime? accessExpiresAtUtc,
        CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            EmailConfirmed = true,
            FullName = fullName.Trim(),
            AccessExpiresAtUtc = accessExpiresAtUtc
        };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return Result<string>.Failure(Describe(created));
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            // Don't leave a user with no role behind.
            await userManager.DeleteAsync(user);
            return Result<string>.Failure(Describe(roleResult));
        }

        return Result<string>.Success(user.Id);
    }

    public async Task<Result> UpdateAsync(
        string id,
        string fullName,
        string? newRole,
        string? newPassword,
        DateTime? accessExpiresAtUtc,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return Result.NotFound("That user no longer exists.");
        }

        user.FullName = fullName.Trim();
        user.AccessExpiresAtUtc = accessExpiresAtUtc;
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return Fail(updated);
        }

        if (newRole is not null)
        {
            var currentRoles = await userManager.GetRolesAsync(user);
            var removed = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removed.Succeeded)
            {
                return Fail(removed);
            }

            var added = await userManager.AddToRoleAsync(user, newRole);
            if (!added.Succeeded)
            {
                return Fail(added);
            }
        }

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var reset = await userManager.ResetPasswordAsync(user, token, newPassword);
            if (!reset.Succeeded)
            {
                return Fail(reset);
            }
        }

        // Changes the security stamp so existing sessions pick up the new role
        // or password within a minute instead of keeping old permissions.
        await userManager.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    public async Task<Result> SetActiveAsync(
        string id,
        bool active,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return Result.NotFound("That user no longer exists.");
        }

        if (active)
        {
            // Reactivation grants a fresh start; an old expiry would otherwise
            // deactivate the account again on the next sweep.
            user.AccessExpiresAtUtc = null;
        }

        await userManager.SetLockoutEnabledAsync(user, true);

        var result = active
            ? await userManager.SetLockoutEndDateAsync(user, null)
            : await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        if (!result.Succeeded)
        {
            return Fail(result);
        }

        if (active)
        {
            await userManager.ResetAccessFailedCountAsync(user);
        }

        await userManager.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    private static bool IsLocked(ApplicationUser user)
        => user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

    private async Task<AdminUser> ToAdminUserAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new AdminUser
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? string.Empty,
            IsActive = !IsLocked(user),
            IsSuperAdmin = Domain.Security.SystemAccounts.IsSuperAdmin(user.Email),
            AccessExpiresAtUtc = user.AccessExpiresAtUtc
        };
    }

    private static Result Fail(IdentityResult result)
        => Result.Failure(Describe(result));

    private static string Describe(IdentityResult result)
        => string.Join(" ", result.Errors.Select(error => error.Description));
}
