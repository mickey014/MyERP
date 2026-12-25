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
        string? assignedTo = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the follow-up does not exist.</summary>
    Task<FollowUpReadModel?> GetByIdAsync(
        int followUpId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The signed-in user's open follow-ups due today or overdue: two counts
    /// and, only when Count is above zero, the oldest <paramref name="maxItems"/>.
    /// </summary>
    Task<DueFollowUpsReadModel> GetDueForUserAsync(
        string userId,
        int maxItems,
        CancellationToken cancellationToken = default);
}
