using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Activities;

/// <summary>
/// Marks an activity done or open from its row on the list. The form posts the
/// state it wants rather than "flip it", so a double submit cannot undo itself.
/// </summary>
public sealed record SetActivityCompletedCommand(
    long ActivityId,
    bool IsCompleted)
    : ICommand;
