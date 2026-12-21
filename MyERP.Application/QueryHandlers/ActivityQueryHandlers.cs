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
    ICrmLinkQueryRepository links,
    IAssigneeQueryRepository assignees)
    : IQueryHandler<GetActivityListQuery, ActivityListReadModel>,
      IQueryHandler<GetActivityByIdQuery, ActivityReadModel?>,
      IQueryHandler<GetActivityFormOptionsQuery, ActivityFormOptionsReadModel>
{
    public async Task<ActivityListReadModel> Handle(
        GetActivityListQuery query,
        CancellationToken cancellationToken)
    {
        bool? isCompleted = query.Status?.ToLowerInvariant() switch
        {
            "completed" => true,
            "open" => false,
            _ => null
        };

        var list = await queries.GetListAsync(
            query.Search,
            query.ActivityTypeId,
            isCompleted,
            query.Mine ? query.CurrentUserId : null,
            cancellationToken);

        list.Mine = query.Mine;

        var names = await assignees.GetNamesAsync(
            list.Items.Select(item => item.AssignedTo),
            cancellationToken);

        foreach (var item in list.Items)
        {
            item.OwnerName = item.AssignedTo is not null && names.TryGetValue(item.AssignedTo, out var name)
                ? name
                : null;
        }

        return list;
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
