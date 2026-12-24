using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;

namespace MyERP.Application.Abstractions.Security;

public interface IUserAdminService
{
    Task<IReadOnlyList<AdminUser>> ListAsync(CancellationToken cancellationToken);

    Task<AdminUser?> GetAsync(string id, CancellationToken cancellationToken);

    Task<Result> CreateAsync(
        string fullName,
        string email,
        string password,
        string role,
        DateTime? accessExpiresAtUtc,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        string id,
        string fullName,
        string role,
        string? newPassword,
        DateTime? accessExpiresAtUtc,
        string? actorId,
        CancellationToken cancellationToken);

    Task<Result> SetActiveAsync(
        string id,
        bool active,
        string? actorId,
        CancellationToken cancellationToken);
}
