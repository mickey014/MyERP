using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.Queries.FollowUps;

/// <summary>The signed-in user's due-today and overdue follow-ups for the navbar bell.</summary>
public sealed record GetDueFollowUpsForUserQuery(string UserId, int MaxItems = 5)
    : IQuery<DueFollowUpsReadModel>;
