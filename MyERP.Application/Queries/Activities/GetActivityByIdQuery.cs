using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Activities;

namespace MyERP.Application.Queries.Activities;

public sealed record GetActivityByIdQuery(long ActivityId)
    : IQuery<ActivityReadModel?>;
