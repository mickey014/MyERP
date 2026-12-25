using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Dashboard;
using MyERP.Application.ReadModels.Dashboard;

namespace MyERP.Application.QueryHandlers;

public sealed class CrmDashboardQueryHandlers(ICrmDashboardQueryRepository queries)
    : IQueryHandler<GetCrmDashboardQuery, CrmDashboardReadModel>
{
    public Task<CrmDashboardReadModel> Handle(
        GetCrmDashboardQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetAsync(cancellationToken);
    }
}
