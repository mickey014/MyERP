using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Activities;

namespace MyERP.Application.Commands.Activities;

/// <summary>
/// Logging an activity adds a row, so it is only ever meant to run once per
/// form submission and carries an idempotency key.
/// </summary>
public sealed record CreateActivityCommand(
    ActivityRequestDto Request,
    Guid IdempotencyKey,
    string? AssignedTo = null)
    : ICommand, IIdempotentCommand;
