using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.Queries.Opportunities;

/// <summary>
/// The stage and customer lookups the form needs. Pass the deal's current
/// customer when editing so an inactive customer is not dropped from the list.
/// </summary>
public sealed record GetOpportunityFormOptionsQuery(int? IncludeCustomerId = null)
    : IQuery<OpportunityFormOptionsReadModel>;
