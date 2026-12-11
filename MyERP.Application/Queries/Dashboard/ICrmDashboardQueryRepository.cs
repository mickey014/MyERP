using MyERP.Application.ReadModels.Dashboard;

namespace MyERP.Application.Queries.Dashboard;

public interface ICrmDashboardQueryRepository
{
    Task<CrmDashboardReadModel> GetAsync(CancellationToken cancellationToken = default);
}
