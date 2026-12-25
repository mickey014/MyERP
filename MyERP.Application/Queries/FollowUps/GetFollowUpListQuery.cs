using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.Queries.FollowUps;

/// <summary>
/// The follow-up list. <paramref name="Status"/> is "pending", "overdue",
/// "completed", or "all"; anything else falls back to "pending".
/// </summary>
public sealed record GetFollowUpListQuery(
    string? Status = null,
    string? Search = null,
    bool Mine = false,
    string? CurrentUserId = null)
    : IQuery<FollowUpListReadModel>;
