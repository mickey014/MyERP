using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;

namespace MyERP.Application.Abstractions.Security;

/// <summary>
/// Identity-backed storage contract for user administration. The Application
/// layer decides the rules (valid role, last active administrator); the
/// Infrastructure implementation talks to UserManager/RoleManager.
/// </summary>
public interface IUserAdminRepository
{
    Task<IReadOnlyList<AdminUser>> ListAsync(CancellationToken cancellationToken);

    Task<AdminUser?> GetAsync(string id, CancellationToken cancellationToken);

    /// <summary>True when an active Administrator other than <paramref name="userId"/> exists.</summary>
    Task<bool> HasOtherActiveAdministratorAsync(string userId, CancellationToken cancellationToken);

    Task<Result<string>> CreateAsync(
        string fullName,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken);

    /// <summary>
    /// Updates name, optionally the role, optionally the password, then rotates
    /// the security stamp so existing sessions pick up the change.
    /// </summary>
    Task<Result> UpdateAsync(
        string id,
        string fullName,
        string? newRole,
        string? newPassword,
        CancellationToken cancellationToken);

    /// <summary>Deactivation is a permanent lockout; activation clears it.</summary>
    Task<Result> SetActiveAsync(string id, bool active, CancellationToken cancellationToken);
}
