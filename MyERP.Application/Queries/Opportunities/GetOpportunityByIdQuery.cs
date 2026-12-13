using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.Queries.Opportunities;

public sealed record GetOpportunityByIdQuery(int OpportunityId)
    : IQuery<OpportunityReadModel?>;
