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
public sealed class UserAdminService(IUserAdminRepository users) : IUserAdminService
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

        return await users.CreateAsync(fullName, email, password, role, cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        string id,
        string fullName,
        string role,
        string? newPassword,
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

        var roleChanged = !(string.Equals(target.Role, role, StringComparison.Ordinal));

        if (roleChanged
            && target.Role == AppRoles.Administrator
            && !await users.HasOtherActiveAdministratorAsync(id, cancellationToken))
        {
            return Result.Failure(
                "This is the only active administrator — make someone else an administrator first.");
        }

        return await users.UpdateAsync(
            id,
            fullName,
            roleChanged ? role : null,
            newPassword,
            cancellationToken);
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

        if (!active
            && target.Role == AppRoles.Administrator
            && !await users.HasOtherActiveAdministratorAsync(id, cancellationToken))
        {
            return Result.Failure(
                "This is the only active administrator — it can't be deactivated.");
        }

        return await users.SetActiveAsync(id, active, cancellationToken);
    }
}
