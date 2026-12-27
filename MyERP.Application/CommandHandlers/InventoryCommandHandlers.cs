using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Inventory;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Application.CommandHandlers
{
    /// <summary>
    /// Applies a stock movement and writes its inventory transaction in the
    /// same commit, so the balance and the ledger cannot drift apart.
    /// </summary>
    public sealed class InventoryCommandHandlers(
        IInventoryRepository inventories,
        IProductRepository products,
        IGenericRepository<InventoryTransaction> transactions)
        : ICommandHandler<AdjustStockCommand>
    {
        public async Task<Result> Handle(
            AdjustStockCommand command,
            CancellationToken cancellationToken)
        {
            var product = await products.GetByIdAsync(command.ProductId);
            if (product is null)
            {
                return Result.NotFound("Product not found.");
            }

            try
            {
                var inventory = await inventories.GetByProductIdAsync(
                    command.ProductId,
                    cancellationToken);

                if (inventory is null)
                {
                    // Products created before the Inventory feature existed may
                    // not have a stock row yet. Create one on first adjustment.
                    inventory = Inventory.CreateForProduct(product.ProductID);
                    await inventories.AddAsync(inventory);
                }

                int appliedDelta;

                if (command.Mode == StockAdjustmentMode.Set)
                {
                    var before = inventory.QuantityOnHand;
                    inventory.SetQuantity(command.Quantity);
                    appliedDelta = inventory.QuantityOnHand - before;
                }
                else
                {
                    Inventory.EnsureQuantityIsValid(command.Quantity);

                    appliedDelta = command.Mode switch
                    {
                        StockAdjustmentMode.Remove => -command.Quantity,
                        _ => command.Quantity
                    };

                    inventory.ApplyDelta(appliedDelta);
                }

                await inventories.UpdateAsync(inventory);

                var remarks = string.IsNullOrWhiteSpace(command.Remarks)
                    ? command.Mode.ToString()
                    : $"{command.Mode}: {command.Remarks.Trim()}";

                await transactions.AddAsync(
                    InventoryTransaction.CreateAdjustment(
                        product.ProductID,
                        appliedDelta,
                        remarks,
                        command.CreatedBy));

                await inventories.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
            catch (ConcurrencyConflictException)
            {
                return Result.Conflict(
                    "Stock changed while you were editing. Refresh and try again.");
            }
        }
    }
}
