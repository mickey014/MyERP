using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.FollowUps;
using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Follow-up query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class FollowUpQueryHandlers(
    IFollowUpQueryRepository queries,
    ICrmLinkQueryRepository links)
    : IQueryHandler<GetFollowUpListQuery, FollowUpListReadModel>,
      IQueryHandler<GetFollowUpByIdQuery, FollowUpReadModel?>,
      IQueryHandler<GetFollowUpFormOptionsQuery, FollowUpFormOptionsReadModel>
{
    public Task<FollowUpListReadModel> Handle(
        GetFollowUpListQuery query,
        CancellationToken cancellationToken)
    {
        var status = query.Status?.ToLowerInvariant() switch
        {
            "overdue" => "overdue",
            "completed" => "completed",
            "all" => "all",
            _ => "pending"
        };

        return queries.GetListAsync(status, query.Search, cancellationToken);
    }

    /// <summary>Returns null when the follow-up does not exist.</summary>
    public Task<FollowUpReadModel?> Handle(
        GetFollowUpByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.FollowUpId, cancellationToken);
    }

    public async Task<FollowUpFormOptionsReadModel> Handle(
        GetFollowUpFormOptionsQuery query,
        CancellationToken cancellationToken)
    {
        var options = await links.GetOptionsAsync(
            query.CustomerId,
            query.LeadId,
            query.OpportunityId,
            cancellationToken);

        return new FollowUpFormOptionsReadModel { Links = options };
    }
}
