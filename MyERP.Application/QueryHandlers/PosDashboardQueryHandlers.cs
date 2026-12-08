using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Dashboard;
using MyERP.Application.ReadModels.Dashboard;

namespace MyERP.Application.QueryHandlers
{
    public sealed class PosDashboardQueryHandlers(IPosDashboardQueryRepository queries)
        : IQueryHandler<GetPosDashboardQuery, PosDashboardReadModel>
    {
        public Task<PosDashboardReadModel> Handle(
            GetPosDashboardQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetAsync(cancellationToken);
        }
    }
}
