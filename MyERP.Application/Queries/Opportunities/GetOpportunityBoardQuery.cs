using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Application.Queries.Opportunities;

/// <summary>The pipeline board: stages as columns, newest deals first.</summary>
public sealed record GetOpportunityBoardQuery(
    string? Search = null,
    bool Mine = false,
    string? CurrentUserId = null)
    : IQuery<OpportunityBoardReadModel>;
