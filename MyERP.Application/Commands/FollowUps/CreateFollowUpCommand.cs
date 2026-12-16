using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.FollowUps;

namespace MyERP.Application.Commands.FollowUps;

/// <summary>
/// Scheduling a follow-up adds a row, so it is only ever meant to run once per
/// form submission and carries an idempotency key.
/// </summary>
public sealed record CreateFollowUpCommand(
    FollowUpRequestDto Request,
    Guid IdempotencyKey,
    string? AssignedTo = null)
    : ICommand, IIdempotentCommand;
