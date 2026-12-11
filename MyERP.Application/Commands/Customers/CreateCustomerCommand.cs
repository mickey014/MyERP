using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Customers;

namespace MyERP.Application.Commands.Customers;

/// <summary>
/// Creating is the one customer write that is not naturally repeat-safe
/// (update/activate/deactivate end in the same state however often they run),
/// so it carries an idempotency key.
/// </summary>
public sealed record CreateCustomerCommand(CustomerRequestDto Request, Guid IdempotencyKey)
    : ICommand, IIdempotentCommand;
