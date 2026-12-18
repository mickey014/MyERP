using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Sales;

namespace MyERP.Application.Commands.Sales
{
    /// <summary>
    /// Checkout is not naturally repeat-safe, so it carries the key the
    /// Terminal generated for this sale. A replayed submit answers with success
    /// and the controller reads the original sale back by the same key.
    /// </summary>
    public sealed record CheckoutCommand(
        CheckoutRequestDto Request,
        string? CashierUserId = null)
        : ICommand, IIdempotentCommand
    {
        public Guid IdempotencyKey => Request.IdempotencyKey;
    }
}
