using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Activities;

namespace MyERP.Application.Commands.Activities;

/// <summary>Changes an existing activity's type, subject, details and date.</summary>
public sealed record UpdateActivityCommand(
    long ActivityId,
    ActivityRequestDto Request)
    : ICommand;
