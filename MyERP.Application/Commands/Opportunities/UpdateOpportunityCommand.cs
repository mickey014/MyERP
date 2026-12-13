using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Opportunities;

namespace MyERP.Application.Commands.Opportunities;

/// <summary>Changes an existing deal's customer, stage and details.</summary>
public sealed record UpdateOpportunityCommand(
    int OpportunityId,
    OpportunityRequestDto Request)
    : ICommand;
