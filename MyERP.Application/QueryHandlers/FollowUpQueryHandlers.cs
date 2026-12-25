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
    ICrmLinkQueryRepository links,
    IAssigneeQueryRepository assignees)
    : IQueryHandler<GetFollowUpListQuery, FollowUpListReadModel>,
      IQueryHandler<GetFollowUpByIdQuery, FollowUpReadModel?>,
      IQueryHandler<GetFollowUpFormOptionsQuery, FollowUpFormOptionsReadModel>,
      IQueryHandler<GetDueFollowUpsForUserQuery, DueFollowUpsReadModel>
{
    public async Task<FollowUpListReadModel> Handle(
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

        var list = await queries.GetListAsync(
            status,
            query.Search,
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

    /// <summary>The signed-in user's due-today and overdue follow-ups for the navbar bell.</summary>
    public Task<DueFollowUpsReadModel> Handle(
        GetDueFollowUpsForUserQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetDueForUserAsync(query.UserId, query.MaxItems, cancellationToken);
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
