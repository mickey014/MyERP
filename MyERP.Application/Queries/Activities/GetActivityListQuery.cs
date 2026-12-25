using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Activities;

namespace MyERP.Application.Queries.Activities;

/// <summary>
/// The activity list. <paramref name="Status"/> is "open", "completed", or
/// null to show both.
/// </summary>
public sealed record GetActivityListQuery(
    string? Search = null,
    int? ActivityTypeId = null,
    string? Status = null,
    bool Mine = false,
    string? CurrentUserId = null)
    : IQuery<ActivityListReadModel>;
