using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.FollowUps;
using MyERP.Application.ReadModels.FollowUps;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Follow-ups. No domain objects, no change tracking: rows are
    /// projected by EF straight into the read models the list and form ask for.
    /// Writes go through <see cref="FollowUpRepository"/>.
    /// </summary>
    public class FollowUpQueryRepository : IFollowUpQueryRepository
    {
        /// <summary>Same simplification as the other CRM lists: newest 200 rows.</summary>
        private const int ListLimit = 200;

        private readonly ApplicationDbContext applicationDbContext;

        public FollowUpQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<FollowUpListReadModel> GetListAsync(
            string status,
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;

            var query = applicationDbContext.FollowUps
                .AsNoTracking();

            query = status switch
            {
                "completed" => query.Where(followUp => followUp.IsCompleted),
                "overdue" => query.Where(followUp =>
                    !followUp.IsCompleted && followUp.DueDate < today),
                "all" => query,
                _ => query.Where(followUp => !followUp.IsCompleted)
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(followUp =>
                    (followUp.Notes != null && followUp.Notes.Contains(term)) ||
                    (followUp.Customer != null &&
                     (followUp.Customer.FirstName.Contains(term) ||
                      followUp.Customer.LastName.Contains(term))) ||
                    (followUp.Lead != null && followUp.Lead.LeadName.Contains(term)) ||
                    (followUp.Opportunity != null && followUp.Opportunity.Name.Contains(term)));
            }

            // Most urgent first; the Completed view shows the latest finished first.
            var ordered = status == "completed"
                ? query.OrderByDescending(followUp => followUp.CompletedAt)
                : query.OrderBy(followUp => followUp.IsCompleted).ThenBy(followUp => followUp.DueDate);

            var items = await ordered
                .Take(ListLimit)
                .Select(followUp => new FollowUpRowReadModel
                {
                    FollowUpID = followUp.FollowUpID,
                    DueDate = followUp.DueDate,
                    Notes = followUp.Notes,
                    IsCompleted = followUp.IsCompleted,
                    CompletedAt = followUp.CompletedAt,
                    IsOverdue = !followUp.IsCompleted && followUp.DueDate < today,
                    CustomerID = followUp.CustomerID,
                    CustomerName = followUp.Customer == null
                        ? null
                        : followUp.Customer.FirstName + " " + followUp.Customer.LastName,
                    LeadID = followUp.LeadID,
                    LeadName = followUp.Lead == null ? null : followUp.Lead.LeadName,
                    OpportunityID = followUp.OpportunityID,
                    OpportunityName = followUp.Opportunity == null
                        ? null
                        : followUp.Opportunity.Name
                })
                .ToListAsync(cancellationToken);

            foreach (var item in items)
            {
                item.CustomerName = item.CustomerName?.Trim();
            }

            // The pills describe every follow-up, not just the filtered list.
            var pending = await applicationDbContext.FollowUps
                .AsNoTracking()
                .CountAsync(followUp => !followUp.IsCompleted, cancellationToken);

            var overdue = await applicationDbContext.FollowUps
                .AsNoTracking()
                .CountAsync(
                    followUp => !followUp.IsCompleted && followUp.DueDate < today,
                    cancellationToken);

            var completed = await applicationDbContext.FollowUps
                .AsNoTracking()
                .CountAsync(followUp => followUp.IsCompleted, cancellationToken);

            return new FollowUpListReadModel
            {
                Status = status,
                Search = search,
                PendingCount = pending,
                OverdueCount = overdue,
                CompletedCount = completed,
                TotalCount = pending + completed,
                Items = items
            };
        }

        public async Task<FollowUpReadModel?> GetByIdAsync(
            int followUpId,
            CancellationToken cancellationToken = default)
        {
            var followUp = await applicationDbContext.FollowUps
                .AsNoTracking()
                .Where(followUp => followUp.FollowUpID == followUpId)
                .Select(followUp => new FollowUpReadModel
                {
                    FollowUpID = followUp.FollowUpID,
                    DueDate = followUp.DueDate,
                    Notes = followUp.Notes,
                    CustomerID = followUp.CustomerID,
                    CustomerName = followUp.Customer == null
                        ? null
                        : followUp.Customer.FirstName + " " + followUp.Customer.LastName,
                    LeadID = followUp.LeadID,
                    LeadName = followUp.Lead == null ? null : followUp.Lead.LeadName,
                    OpportunityID = followUp.OpportunityID,
                    OpportunityName = followUp.Opportunity == null
                        ? null
                        : followUp.Opportunity.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (followUp is not null)
            {
                followUp.CustomerName = followUp.CustomerName?.Trim();
            }

            return followUp;
        }
    }
}
