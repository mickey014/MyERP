using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Leads;

namespace MyERP.Application.Commands.Leads;

/// <summary>Editing a lead ends in the same state however often it runs.</summary>
public sealed record UpdateLeadCommand(int LeadId, LeadRequestDto Request) : ICommand;
