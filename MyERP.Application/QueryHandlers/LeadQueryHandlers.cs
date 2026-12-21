using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.Leads;
using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Lead query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class LeadQueryHandlers(
    ILeadQueryRepository queries,
    IAssigneeQueryRepository assignees)
    : IQueryHandler<GetLeadsQuery, LeadListReadModel>,
      IQueryHandler<GetLeadByIdQuery, LeadReadModel?>,
      IQueryHandler<GetLeadFormOptionsQuery, LeadFormOptionsReadModel>
{
    public async Task<LeadListReadModel> Handle(
        GetLeadsQuery query,
        CancellationToken cancellationToken)
    {
        var list = await queries.GetListAsync(
            query.Search,
            query.LeadStatusId,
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

    /// <summary>Returns null when the lead does not exist.</summary>
    public Task<LeadReadModel?> Handle(
        GetLeadByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.LeadId, cancellationToken);
    }

    public Task<LeadFormOptionsReadModel> Handle(
        GetLeadFormOptionsQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetFormOptionsAsync(cancellationToken);
    }
}
