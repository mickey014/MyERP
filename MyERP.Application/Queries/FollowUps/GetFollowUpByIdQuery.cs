using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.Queries.FollowUps;

public sealed record GetFollowUpByIdQuery(int FollowUpId)
    : IQuery<FollowUpReadModel?>;
