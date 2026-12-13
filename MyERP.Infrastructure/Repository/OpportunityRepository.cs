using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Opportunities, plus the lookup question the opportunity
    /// rules ask. Entities loaded here are tracked, so changing one and calling
    /// <see cref="GenericRepository{TEntity}.CommitAsync"/> saves it.
    /// </summary>
    public class OpportunityRepository :
        GenericRepository<Opportunity>,
        IOpportunityRepository
    {
        public OpportunityRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public Task<bool> StageExistsAsync(
            int opportunityStageId,
            CancellationToken cancellationToken = default)
        {
            return applicationDbContext.OpportunityStages
                .AsNoTracking()
                .AnyAsync(
                    stage => stage.OpportunityStageID == opportunityStageId,
                    cancellationToken);
        }
    }
}
