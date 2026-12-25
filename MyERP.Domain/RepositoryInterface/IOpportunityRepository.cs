using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Write side of Opportunities, plus the small lookup questions the
    /// opportunity rules ask (does the stage/customer exist?). Board and edit
    /// reads go through the read side instead.
    /// </summary>
    public interface IOpportunityRepository : IGenericRepository<Opportunity>
    {
        Task<bool> StageExistsAsync(
            int opportunityStageId,
            CancellationToken cancellationToken = default);

        /// <summary>Answers "does this deal exist?" for the slices that link to one.</summary>
        Task<bool> OpportunityExistsAsync(
            int opportunityId,
            CancellationToken cancellationToken = default);

        /// <summary>The customer that owns the deal; null when the deal does not exist.</summary>
        Task<int?> FindCustomerIdAsync(
            int opportunityId,
            CancellationToken cancellationToken = default);
    }
}
