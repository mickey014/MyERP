using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.Queries.FollowUps;

/// <summary>
/// Read side of Follow-ups. The list, the counts and the edit form read
/// through this; writes never go through it.
/// </summary>
public interface IFollowUpQueryRepository
{
    /// <summary>
    /// <paramref name="status"/> is "pending", "overdue", "completed", or
    /// "all". The returned model repeats it so the page can highlight the pill.
    /// </summary>
    Task<FollowUpListReadModel> GetListAsync(
        string status,
        string? search = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the follow-up does not exist.</summary>
    Task<FollowUpReadModel?> GetByIdAsync(
        int followUpId,
        CancellationToken cancellationToken = default);
}
