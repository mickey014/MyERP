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

    /// <summary>Active accounts whose fixed access expiry is at or before <paramref name="utcNow"/>.</summary>
    Task<IReadOnlyList<AdminUser>> ListExpiredActiveAsync(DateTime utcNow, CancellationToken cancellationToken);

    Task<Result<string>> CreateAsync(
        string fullName,
        string email,
        string password,
        string role,
        DateTime? accessExpiresAtUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Updates name, optionally the role, optionally the password and expiry,
    /// then rotates the security stamp so existing sessions pick up the change.
    /// </summary>
    Task<Result> UpdateAsync(
        string id,
        string fullName,
        string? newRole,
        string? newPassword,
        DateTime? accessExpiresAtUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deactivation is a permanent lockout; activation clears it and clears
    /// any expired access window so the reactivated user can sign in again.
    /// </summary>
    Task<Result> SetActiveAsync(string id, bool active, CancellationToken cancellationToken);
}
