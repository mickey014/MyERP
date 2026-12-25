using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Activity rules that need the database: the chosen type must be a real
    /// lookup row. Everything else about an activity is decided by the entity.
    /// </summary>
    public class ActivityDomainService(IActivityRepository activities)
    {
        /// <exception cref="DomainException">The type does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureTypeExistsAsync(
            int activityTypeId,
            CancellationToken cancellationToken = default)
        {
            if (!await activities.ActivityTypeExistsAsync(activityTypeId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected activity type does not exist.");
            }
        }
    }
}
