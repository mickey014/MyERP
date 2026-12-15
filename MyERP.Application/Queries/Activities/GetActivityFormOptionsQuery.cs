using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Activities;

namespace MyERP.Application.Queries.Activities;

/// <summary>
/// The type dropdown and the link dropdowns the Create form needs. Pass
/// whichever link the form was opened with so it starts pre-selected.
/// </summary>
public sealed record GetActivityFormOptionsQuery(
    int? CustomerId = null,
    int? LeadId = null,
    int? OpportunityId = null)
    : IQuery<ActivityFormOptionsReadModel>;
