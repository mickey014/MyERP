using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Opportunities;

namespace MyERP.Application.Commands.Opportunities;

/// <summary>
/// Creating an opportunity adds a row, so it is only ever meant to run once per
/// form submission and carries an idempotency key.
/// </summary>
public sealed record CreateOpportunityCommand(
    OpportunityRequestDto Request,
    Guid IdempotencyKey,
    string? AssignedTo = null)
    : ICommand, IIdempotentCommand;
