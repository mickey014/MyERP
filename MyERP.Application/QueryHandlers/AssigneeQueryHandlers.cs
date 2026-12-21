using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Crm;
using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.QueryHandlers;

public sealed class AssigneeQueryHandlers(IAssigneeQueryRepository queries)
    : IQueryHandler<GetAssigneeOptionsQuery, AssigneeOptionsReadModel>
{
    public Task<AssigneeOptionsReadModel> Handle(
        GetAssigneeOptionsQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetOptionsAsync(query.SelectedId, cancellationToken);
    }
}
