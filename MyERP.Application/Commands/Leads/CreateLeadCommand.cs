using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Leads;

namespace MyERP.Application.Commands.Leads;

/// <summary>
/// Creating a lead adds a row, so it is only ever meant to run once per form
/// submission and carries an idempotency key.
/// </summary>
public sealed record CreateLeadCommand(
    LeadRequestDto Request,
    Guid IdempotencyKey,
    string? AssignedTo = null)
    : ICommand, IIdempotentCommand;
