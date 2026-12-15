using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Leads, plus the lookup questions the lead rules ask.
    /// Entities loaded here are tracked, so changing one and calling
    /// <see cref="GenericRepository{TEntity}.CommitAsync"/> saves it.
    /// </summary>
    public class LeadRepository :
        GenericRepository<Lead>,
        ILeadRepository
    {
        public LeadRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public Task<bool> StatusExistsAsync(
            int leadStatusId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.LeadStatuses
                .AsNoTracking()
                .AnyAsync(status => status.LeadStatusID == leadStatusId, cancellationToken);
        }

        public Task<bool> SourceExistsAsync(
            int leadSourceId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.LeadSources
                .AsNoTracking()
                .AnyAsync(source => source.LeadSourceID == leadSourceId, cancellationToken);
        }

        public Task<int?> FindStatusIdByNameAsync(
            string name,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.LeadStatuses
                .AsNoTracking()
                .Where(status => status.Name == name)
                .Select(status => (int?)status.LeadStatusID)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public Task<bool> LeadExistsAsync(
            int leadId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.Leads
                .AsNoTracking()
                .AnyAsync(lead => lead.LeadID == leadId, cancellationToken);
        }

        public Task<int?> FindCustomerIdAsync(
            int leadId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.Leads
                .AsNoTracking()
                .Where(lead => lead.LeadID == leadId)
                .Select(lead => lead.CustomerID)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
