using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Activities;
using MyERP.Application.Queries.Crm;
using MyERP.Application.ReadModels.Activities;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Activity query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class ActivityQueryHandlers(
    IActivityQueryRepository queries,
    ICrmLinkQueryRepository links)
    : IQueryHandler<GetActivityListQuery, ActivityListReadModel>,
      IQueryHandler<GetActivityByIdQuery, ActivityReadModel?>,
      IQueryHandler<GetActivityFormOptionsQuery, ActivityFormOptionsReadModel>
{
    public Task<ActivityListReadModel> Handle(
        GetActivityListQuery query,
        CancellationToken cancellationToken)
    {
        bool? isCompleted = query.Status?.ToLowerInvariant() switch
        {
            "completed" => true,
            "open" => false,
            _ => null
        };

        return queries.GetListAsync(
            query.Search,
            query.ActivityTypeId,
            isCompleted,
            cancellationToken);
    }

    /// <summary>Returns null when the activity does not exist.</summary>
    public Task<ActivityReadModel?> Handle(
        GetActivityByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.ActivityId, cancellationToken);
    }

    public async Task<ActivityFormOptionsReadModel> Handle(
        GetActivityFormOptionsQuery query,
        CancellationToken cancellationToken)
    {
        // Both repositories share the request-scoped DbContext, so the two
        // reads run one after the other; Task.WhenAll would race on it.
        var types = await queries.GetTypesAsync(cancellationToken);

        var linkOptions = await links.GetOptionsAsync(
            query.CustomerId,
            query.LeadId,
            query.OpportunityId,
            cancellationToken);

        return new ActivityFormOptionsReadModel
        {
            Types = types,
            Links = linkOptions
        };
    }
}
