using MyERP.Application.ReadModels.Activities;

namespace MyERP.Application.Queries.Activities;

/// <summary>
/// Read side of Activities. The list, the edit form and the type dropdown read
/// through this; writes never go through it.
/// </summary>
public interface IActivityQueryRepository
{
    Task<ActivityListReadModel> GetListAsync(
        string? search = null,
        int? activityTypeId = null,
        bool? isCompleted = null,
        string? assignedTo = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the activity does not exist.</summary>
    Task<ActivityReadModel?> GetByIdAsync(
        long activityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActivityTypeOptionReadModel>> GetTypesAsync(
        CancellationToken cancellationToken = default);
}
