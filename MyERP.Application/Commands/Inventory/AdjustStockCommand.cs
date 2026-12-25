using MyERP.Application.Abstractions.Messaging;
using MyERP.Domain.Enums;

namespace MyERP.Application.Commands.Inventory
{
    /// <summary>
    /// A stock adjustment changes a balance, so repeating it would double-count.
    /// The form carries an idempotency key, exactly like product creation.
    /// </summary>
    public sealed record AdjustStockCommand(
        int ProductId,
        StockAdjustmentMode Mode,
        int Quantity,
        string? Remarks,
        Guid IdempotencyKey,
        string? CreatedBy = null)
        : ICommand, IIdempotentCommand;
}
