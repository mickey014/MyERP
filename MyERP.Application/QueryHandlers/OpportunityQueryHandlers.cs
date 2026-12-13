using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Opportunities;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Opportunity query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class OpportunityQueryHandlers(IOpportunityQueryRepository queries)
    : IQueryHandler<GetOpportunityBoardQuery, OpportunityBoardReadModel>,
      IQueryHandler<GetOpportunityByIdQuery, OpportunityReadModel?>,
      IQueryHandler<GetOpportunityFormOptionsQuery, OpportunityFormOptionsReadModel>
{
    public Task<OpportunityBoardReadModel> Handle(
        GetOpportunityBoardQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetBoardAsync(query.Search, cancellationToken);
    }

    /// <summary>Returns null when the opportunity does not exist.</summary>
    public Task<OpportunityReadModel?> Handle(
        GetOpportunityByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.OpportunityId, cancellationToken);
    }

    public Task<OpportunityFormOptionsReadModel> Handle(
        GetOpportunityFormOptionsQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetFormOptionsAsync(query.IncludeCustomerId, cancellationToken);
    }
}
