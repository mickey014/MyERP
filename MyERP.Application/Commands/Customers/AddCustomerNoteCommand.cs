using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Customers;

namespace MyERP.Application.Commands.Customers;

/// <summary>
/// Adding a note creates a row, so — like a customer create — it carries an
/// idempotency key and a repeated submit adds only one note.
/// </summary>
public sealed record AddCustomerNoteCommand(
    int CustomerId,
    AddCustomerNoteRequestDto Request,
    Guid IdempotencyKey,
    string? CreatedBy = null)
    : ICommand, IIdempotentCommand;
