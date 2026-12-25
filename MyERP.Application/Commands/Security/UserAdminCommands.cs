using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Security;

namespace MyERP.Application.Commands.Security;

public sealed record CreateUserCommand(
    CreateUserRequestDto Request,
    Guid IdempotencyKey) : ICommand, IIdempotentCommand;

public sealed record UpdateUserCommand(
    string UserId,
    UpdateUserRequestDto Request,
    string? ActorId) : ICommand;

public sealed record SetUserActiveCommand(
    string UserId,
    bool Active,
    string? ActorId) : ICommand;
