using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Leads;

/// <summary>
/// Converting a lead can create a Customer row, so the key stops a double
/// submit from creating two customers. It returns plain <c>Result</c> (not
/// <c>Result&lt;T&gt;</c>) so <c>IdempotencyBehavior</c> actually intercepts it;
/// the caller reads the lead back to find the customer it points at.
/// </summary>
public sealed record ConvertLeadCommand(int LeadId, Guid IdempotencyKey)
    : ICommand, IIdempotentCommand;
