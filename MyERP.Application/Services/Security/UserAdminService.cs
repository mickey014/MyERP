using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;
using MyERP.Domain.Security;

namespace MyERP.Application.Services.Security;

/// <summary>
/// Account administration rules: valid roles, protecting the last active
/// administrator, self-deactivation, and delegating Identity mechanics to the
/// repository. Lives in Application so handlers and controllers stay thin.
/// </summary>
public sealed class UserAdminService(
    IUserAdminRepository users,
    IAuditTrail audit) : IUserAdminService
{
    public Task<IReadOnlyList<AdminUser>> ListAsync(CancellationToken cancellationToken)
        => users.ListAsync(cancellationToken);

    public Task<AdminUser?> GetAsync(string id, CancellationToken cancellationToken)
        => users.GetAsync(id, cancellationToken);

    public async Task<Result> CreateAsync(
        string fullName,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        if (!AppRoles.All.Contains(role))
        {
            return Result.Failure("Choose a valid role.");
        }

        var created = await users.CreateAsync(fullName, email, password, role, cancellationToken);
        if (!created.Succeeded)
        {
            return new Result(false, created.Error, created.Kind);
        }

        await audit.LogAsync(
            "Created user",
            "User",
            created.Value,
            newValues: new { Email = email.Trim(), FullName = fullName.Trim(), Role = role },
            cancellationToken: cancellationToken);

        return Result.Success();
    }

    public async Task<Result> UpdateAsync(
        string id,
        string fullName,
        string role,
        string? newPassword,
        string? actorId,
        CancellationToken cancellationToken)
    {
        if (!AppRoles.All.Contains(role))
        {
            return Result.Failure("Choose a valid role.");
        }

        var target = await users.GetAsync(id, cancellationToken);
        if (target is null)
        {
            return Result.NotFound("That user no longer exists.");
        }

        if (target.IsSuperAdmin && !string.Equals(target.Id, actorId, StringComparison.Ordinal))
        {
            return Result.Failure("The super admin account can only be edited by itself.");
        }

        var roleChanged = !(string.Equals(target.Role, role, StringComparison.Ordinal));

        if (roleChanged
            && target.Role == AppRoles.Administrator
            && !await users.HasOtherActiveAdministratorAsync(id, cancellationToken))
        {
            return Result.Failure(
                "This is the only active administrator — make someone else an administrator first.");
        }

        var updated = await users.UpdateAsync(
            id,
            fullName,
            roleChanged ? role : null,
            newPassword,
            cancellationToken);

        if (!updated.Succeeded)
        {
            return updated;
        }

        if (!string.Equals(target.FullName, fullName.Trim(), StringComparison.Ordinal) || roleChanged)
        {
            await audit.LogAsync(
                "Updated user",
                "User",
                id,
                oldValues: new { FullName = target.FullName, Role = target.Role },
                newValues: new { FullName = fullName.Trim(), Role = role },
                cancellationToken: cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            // Just the fact of it — never the password.
            await audit.LogAsync(
                "Reset user password",
                "User",
                id,
                cancellationToken: cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> SetActiveAsync(
        string id,
        bool active,
        string? actorId,
        CancellationToken cancellationToken)
    {
        if (!active && !string.IsNullOrEmpty(actorId) && id == actorId)
        {
            return Result.Failure("You can't deactivate your own account.");
        }

        var target = await users.GetAsync(id, cancellationToken);
        if (target is null)
        {
            return Result.NotFound("That user no longer exists.");
        }

        if (target.IsSuperAdmin)
        {
            return Result.Failure("The super admin account can't be deactivated or reactivated.");
        }

        if (!active
            && target.Role == AppRoles.Administrator
            && !await users.HasOtherActiveAdministratorAsync(id, cancellationToken))
        {
            return Result.Failure(
                "This is the only active administrator — it can't be deactivated.");
        }

        var changed = await users.SetActiveAsync(id, active, cancellationToken);
        if (!changed.Succeeded)
        {
            return changed;
        }

        await audit.LogAsync(
            active ? "Reactivated user" : "Deactivated user",
            "User",
            id,
            newValues: new { target.Email, target.FullName },
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
