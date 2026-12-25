using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Sales
{
    /// <summary>
    /// Voiding ends in the same state however often it runs (the second call
    /// reports a conflict), so it needs no idempotency key.
    /// </summary>
    public sealed record VoidSaleCommand(long SaleId, string? VoidedBy = null) : ICommand;
}
