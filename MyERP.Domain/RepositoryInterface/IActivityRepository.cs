using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Write side of Activities, plus the lookup question the activity rules
    /// ask. Lists and edit reads go through the read side instead.
    /// </summary>
    public interface IActivityRepository : IGenericRepository<Activity>
    {
        Task<bool> ActivityTypeExistsAsync(
            int activityTypeId,
            CancellationToken cancellationToken = default);
    }
}
