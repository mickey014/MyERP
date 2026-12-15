using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.FollowUps;

namespace MyERP.Application.Queries.FollowUps;

/// <summary>
/// The link dropdowns the Create form needs. Pass whichever link the form
/// was opened with so it starts pre-selected.
/// </summary>
public sealed record GetFollowUpFormOptionsQuery(
    int? CustomerId = null,
    int? LeadId = null,
    int? OpportunityId = null)
    : IQuery<FollowUpFormOptionsReadModel>;
