using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Dashboard;

namespace MyERP.Application.Queries.Dashboard
{
    public sealed record GetPosDashboardQuery : IQuery<PosDashboardReadModel>;
}
