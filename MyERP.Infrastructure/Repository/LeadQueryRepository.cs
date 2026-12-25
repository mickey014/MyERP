using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Leads;
using MyERP.Application.ReadModels.Leads;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Leads. No domain objects, no change tracking: rows are
    /// projected by EF straight into the read models the screens ask for.
    /// Writes go through <see cref="LeadRepository"/>.
    /// </summary>
    public class LeadQueryRepository : ILeadQueryRepository
    {
        /// <summary>Same simplification as the POS lists: newest 200 rows.</summary>
        private const int ListLimit = 200;

        private readonly ApplicationDbContext applicationDbContext;

        public LeadQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<LeadListReadModel> GetListAsync(
            string? search = null,
            int? leadStatusId = null,
            string? assignedTo = null,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Leads
                .AsNoTracking();

            if (leadStatusId.HasValue)
            {
                query = query.Where(lead => lead.LeadStatusID == leadStatusId.Value);
            }

            if (!string.IsNullOrWhiteSpace(assignedTo))
            {
                var ownerId = assignedTo.Trim();
                query = query.Where(lead => lead.AssignedTo == ownerId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(lead =>
                    lead.LeadName.Contains(term) ||
                    (lead.Email != null && lead.Email.Contains(term)) ||
                    (lead.Phone != null && lead.Phone.Contains(term)));
            }

            var items = await query
                .OrderByDescending(lead => lead.CreatedAt)
                .Take(ListLimit)
                .Select(lead => new LeadSummaryReadModel
                {
                    LeadID = lead.LeadID,
                    LeadName = lead.LeadName,
                    Email = lead.Email,
                    Phone = lead.Phone,
                    SourceName = lead.LeadSource == null ? null : lead.LeadSource.Name,
                    EstimatedValue = lead.EstimatedValue,
                    StatusName = lead.LeadStatus.Name,
                    CreatedAt = lead.CreatedAt,
                    CustomerID = lead.CustomerID,
                    AssignedTo = lead.AssignedTo
                })
                .ToListAsync(cancellationToken);

            // The chips describe every lead, not just the filtered list, and
            // start from the statuses table so an empty status still shows a 0.
            var statuses = await applicationDbContext.LeadStatuses
                .AsNoTracking()
                .OrderBy(status => status.SortOrder)
                .Select(status => new LeadStatusCountReadModel
                {
                    LeadStatusID = status.LeadStatusID,
                    Name = status.Name,
                    Count = status.Leads.Count
                })
                .ToListAsync(cancellationToken);

            return new LeadListReadModel
            {
                TotalCount = statuses.Sum(status => status.Count),
                Statuses = statuses,
                Items = items
            };
        }

        public async Task<LeadReadModel?> GetByIdAsync(
            int leadId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Leads
                .AsNoTracking()
                .Where(lead => lead.LeadID == leadId)
                .Select(lead => new LeadReadModel
                {
                    LeadID = lead.LeadID,
                    CustomerID = lead.CustomerID,
                    LeadName = lead.LeadName,
                    Email = lead.Email,
                    Phone = lead.Phone,
                    LeadSourceID = lead.LeadSourceID,
                    LeadStatusID = lead.LeadStatusID,
                    EstimatedValue = lead.EstimatedValue,
                    StatusName = lead.LeadStatus.Name,
                    AssignedTo = lead.AssignedTo
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<LeadFormOptionsReadModel> GetFormOptionsAsync(
            CancellationToken cancellationToken = default)
        {
            var statuses = await applicationDbContext.LeadStatuses
                .AsNoTracking()
                .OrderBy(status => status.SortOrder)
                .Select(status => new LeadOptionReadModel
                {
                    Id = status.LeadStatusID,
                    Name = status.Name
                })
                .ToListAsync(cancellationToken);

            var sources = await applicationDbContext.LeadSources
                .AsNoTracking()
                .Where(source => source.IsActive)
                .OrderBy(source => source.Name)
                .Select(source => new LeadOptionReadModel
                {
                    Id = source.LeadSourceID,
                    Name = source.Name
                })
                .ToListAsync(cancellationToken);

            return new LeadFormOptionsReadModel
            {
                Statuses = statuses,
                Sources = sources
            };
        }
    }
}
