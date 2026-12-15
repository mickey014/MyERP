using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Activities, plus the lookup question the activity rules
    /// ask. Entities loaded here are tracked, so changing one and calling
    /// <see cref="GenericRepository{TEntity}.CommitAsync"/> saves it.
    /// </summary>
    public class ActivityRepository :
        GenericRepository<Activity>,
        IActivityRepository
    {
        public ActivityRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public Task<bool> ActivityTypeExistsAsync(
            int activityTypeId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.ActivityTypes
                .AsNoTracking()
                .AnyAsync(
                    type => type.ActivityTypeID == activityTypeId,
                    cancellationToken);
        }
    }
}
