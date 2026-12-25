using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.Opportunities;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Opportunity query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class OpportunityQueryHandlers(
    IOpportunityQueryRepository queries,
    IAssigneeQueryRepository assignees)
    : IQueryHandler<GetOpportunityBoardQuery, OpportunityBoardReadModel>,
      IQueryHandler<GetOpportunityByIdQuery, OpportunityReadModel?>,
      IQueryHandler<GetOpportunityFormOptionsQuery, OpportunityFormOptionsReadModel>
{
    public async Task<OpportunityBoardReadModel> Handle(
        GetOpportunityBoardQuery query,
        CancellationToken cancellationToken)
    {
        var board = await queries.GetBoardAsync(
            query.Search,
            query.Mine ? query.CurrentUserId : null,
            cancellationToken);

        board.Mine = query.Mine;

        var cards = board.Columns.SelectMany(column => column.Cards).ToList();
        var names = await assignees.GetNamesAsync(
            cards.Select(card => card.AssignedTo),
            cancellationToken);

        foreach (var card in cards)
        {
            card.OwnerName = card.AssignedTo is not null && names.TryGetValue(card.AssignedTo, out var name)
                ? name
                : null;
        }

        return board;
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
