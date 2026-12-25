using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Activities;
using MyERP.Application.ReadModels.Activities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Activities. No domain objects, no change tracking: rows are
    /// projected by EF straight into the read models the list and form ask for.
    /// Writes go through <see cref="ActivityRepository"/>.
    /// </summary>
    public class ActivityQueryRepository : IActivityQueryRepository
    {
        /// <summary>Same simplification as the other CRM lists: newest 200 rows.</summary>
        private const int ListLimit = 200;

        private readonly ApplicationDbContext applicationDbContext;

        public ActivityQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<ActivityListReadModel> GetListAsync(
            string? search = null,
            int? activityTypeId = null,
            bool? isCompleted = null,
            string? assignedTo = null,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Activities
                .AsNoTracking();

            if (activityTypeId.HasValue)
            {
                query = query.Where(activity => activity.ActivityTypeID == activityTypeId.Value);
            }

            if (isCompleted.HasValue)
            {
                query = query.Where(activity => activity.IsCompleted == isCompleted.Value);
            }

            if (!string.IsNullOrWhiteSpace(assignedTo))
            {
                var ownerId = assignedTo.Trim();
                query = query.Where(activity => activity.AssignedTo == ownerId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(activity =>
                    activity.Subject.Contains(term) ||
                    (activity.Description != null && activity.Description.Contains(term)));
            }

            var items = await query
                .OrderByDescending(activity => activity.ActivityDate)
                .Take(ListLimit)
                .Select(activity => new ActivityRowReadModel
                {
                    ActivityID = activity.ActivityID,
                    Subject = activity.Subject,
                    TypeName = activity.ActivityType.Name,
                    ActivityDate = activity.ActivityDate,
                    IsCompleted = activity.IsCompleted,
                    CustomerID = activity.CustomerID,
                    CustomerName = activity.Customer == null
                        ? null
                        : activity.Customer.FirstName + " " + activity.Customer.LastName,
                    LeadID = activity.LeadID,
                    LeadName = activity.Lead == null ? null : activity.Lead.LeadName,
                    OpportunityID = activity.OpportunityID,
                    OpportunityName = activity.Opportunity == null ? null : activity.Opportunity.Name,
                    AssignedTo = activity.AssignedTo
                })
                .ToListAsync(cancellationToken);

            foreach (var item in items)
            {
                item.CustomerName = item.CustomerName?.Trim();
            }

            return new ActivityListReadModel
            {
                Search = search,
                ActivityTypeId = activityTypeId,
                Status = isCompleted switch
                {
                    true => "completed",
                    false => "open",
                    _ => null
                },
                Types = await GetTypesAsync(cancellationToken),
                Items = items
            };
        }

        public async Task<ActivityReadModel?> GetByIdAsync(
            long activityId,
            CancellationToken cancellationToken = default)
        {
            var activity = await applicationDbContext.Activities
                .AsNoTracking()
                .Where(activity => activity.ActivityID == activityId)
                .Select(activity => new ActivityReadModel
                {
                    ActivityID = activity.ActivityID,
                    ActivityTypeID = activity.ActivityTypeID,
                    Subject = activity.Subject,
                    Description = activity.Description,
                    TypeName = activity.ActivityType.Name,
                    ActivityDate = activity.ActivityDate,
                    IsCompleted = activity.IsCompleted,
                    CustomerID = activity.CustomerID,
                    CustomerName = activity.Customer == null
                        ? null
                        : activity.Customer.FirstName + " " + activity.Customer.LastName,
                    LeadID = activity.LeadID,
                    LeadName = activity.Lead == null ? null : activity.Lead.LeadName,
                    OpportunityID = activity.OpportunityID,
                    OpportunityName = activity.Opportunity == null ? null : activity.Opportunity.Name,
                    AssignedTo = activity.AssignedTo
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (activity is not null)
            {
                activity.CustomerName = activity.CustomerName?.Trim();
            }

            return activity;
        }

        public async Task<IReadOnlyList<ActivityTypeOptionReadModel>> GetTypesAsync(
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.ActivityTypes
                .AsNoTracking()
                .OrderBy(type => type.ActivityTypeID)
                .Select(type => new ActivityTypeOptionReadModel
                {
                    Id = type.ActivityTypeID,
                    Name = type.Name
                })
                .ToListAsync(cancellationToken);
        }
    }
}
