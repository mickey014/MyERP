using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.Queries.Opportunities;

/// <summary>
/// Read side of Opportunities. The board, the edit form and the form lookups
/// read through this; writes never go through it.
/// </summary>
public interface IOpportunityQueryRepository
{
    Task<OpportunityBoardReadModel> GetBoardAsync(
        string? search = null,
        string? assignedTo = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the opportunity does not exist.</summary>
    Task<OpportunityReadModel?> GetByIdAsync(
        int opportunityId,
        CancellationToken cancellationToken = default);

    Task<OpportunityFormOptionsReadModel> GetFormOptionsAsync(
        int? includeCustomerId = null,
        CancellationToken cancellationToken = default);
}
