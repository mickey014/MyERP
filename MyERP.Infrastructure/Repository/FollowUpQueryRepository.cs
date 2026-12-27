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
            string? assignedTo = null,
            CancellationToken cancellationToken = default)
        {
            var today = Domain.Common.BusinessTime.Today;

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

            if (!string.IsNullOrWhiteSpace(assignedTo))
            {
                var ownerId = assignedTo.Trim();
                query = query.Where(followUp => followUp.AssignedTo == ownerId);
            }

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
                        : followUp.Opportunity.Name,
                    AssignedTo = followUp.AssignedTo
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
                        : followUp.Opportunity.Name,
                    AssignedTo = followUp.AssignedTo
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (followUp is not null)
            {
                followUp.CustomerName = followUp.CustomerName?.Trim();
            }

            return followUp;
        }

        public async Task<DueFollowUpsReadModel> GetDueForUserAsync(
            string userId,
            int maxItems,
            CancellationToken cancellationToken = default)
        {
            var today = Domain.Common.BusinessTime.Today;

            var due = applicationDbContext.FollowUps
                .AsNoTracking()
                .Where(followUp =>
                    !followUp.IsCompleted &&
                    followUp.AssignedTo == userId &&
                    followUp.DueDate <= today);

            var count = await due.CountAsync(cancellationToken);
            var overdue = await due.CountAsync(
                followUp => followUp.DueDate < today,
                cancellationToken);

            var items = new List<DueFollowUpReadModel>();

            // Only pay for the list query when the bell actually has something to show.
            if (count > 0 && maxItems > 0)
            {
                var rows = await due
                    .OrderBy(followUp => followUp.DueDate)
                    .ThenBy(followUp => followUp.FollowUpID)
                    .Take(maxItems)
                    .Select(followUp => new
                    {
                        followUp.FollowUpID,
                        followUp.DueDate,
                        followUp.Notes,
                        CustomerName = followUp.Customer == null
                            ? null
                            : followUp.Customer.FirstName + " " + followUp.Customer.LastName,
                        LeadName = followUp.Lead == null ? null : followUp.Lead.LeadName,
                        OpportunityName = followUp.Opportunity == null
                            ? null
                            : followUp.Opportunity.Name
                    })
                    .ToListAsync(cancellationToken);

                items = rows
                    .Select(row => new DueFollowUpReadModel
                    {
                        FollowUpID = row.FollowUpID,
                        DueDate = row.DueDate,
                        Notes = row.Notes,
                        Context = BuildContext(
                            row.CustomerName?.Trim(),
                            row.LeadName,
                            row.OpportunityName)
                    })
                    .ToList();
            }

            return new DueFollowUpsReadModel
            {
                Count = count,
                OverdueCount = overdue,
                Items = items
            };
        }

        private static string BuildContext(
            string? customerName,
            string? leadName,
            string? opportunityName)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(customerName))
            {
                parts.Add($"Customer: {customerName}");
            }

            if (!string.IsNullOrWhiteSpace(leadName))
            {
                parts.Add($"Lead: {leadName}");
            }

            if (!string.IsNullOrWhiteSpace(opportunityName))
            {
                parts.Add($"Opportunity: {opportunityName}");
            }

            return parts.Count == 0
                ? "Not linked to anything"
                : string.Join(" · ", parts);
        }
    }
}
