using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Leads;
using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Lead query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class LeadQueryHandlers(ILeadQueryRepository queries)
    : IQueryHandler<GetLeadsQuery, LeadListReadModel>,
      IQueryHandler<GetLeadByIdQuery, LeadReadModel?>,
      IQueryHandler<GetLeadFormOptionsQuery, LeadFormOptionsReadModel>
{
    public Task<LeadListReadModel> Handle(
        GetLeadsQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetListAsync(query.Search, query.LeadStatusId, cancellationToken);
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
