using MyERP.Application.ReadModels.Dashboard;

namespace MyERP.Application.Queries.Dashboard
{
    public interface IPosDashboardQueryRepository
    {
        Task<PosDashboardReadModel> GetAsync(CancellationToken cancellationToken = default);
    }
}
