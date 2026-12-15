using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.FollowUps;

namespace MyERP.Application.Commands.FollowUps;

/// <summary>Changes an existing follow-up's due date and notes.</summary>
public sealed record UpdateFollowUpCommand(
    int FollowUpId,
    FollowUpRequestDto Request)
    : ICommand;
