using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.FollowUps;

/// <summary>
/// Completes or reopens a follow-up from its row on the list. The form posts
/// the state it wants, so a double submit converges instead of flipping twice.
/// </summary>
public sealed record SetFollowUpCompletedCommand(
    int FollowUpId,
    bool IsCompleted)
    : ICommand;
