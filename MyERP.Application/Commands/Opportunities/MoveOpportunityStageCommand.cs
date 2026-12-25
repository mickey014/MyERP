using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Opportunities;

/// <summary>Moves a deal to another stage when its card is dragged across the board.</summary>
public sealed record MoveOpportunityStageCommand(
    int OpportunityId,
    int OpportunityStageId)
    : ICommand;
