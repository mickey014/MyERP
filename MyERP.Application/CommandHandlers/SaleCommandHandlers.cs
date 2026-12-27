using MyERP.Application.Abstractions;
using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Common;
using MyERP.Application.Dtos.Sales;
using MyERP.Domain.Entities;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers
{
    /// <summary>
    /// Every checkout/return command in one class. The entities and domain
    /// services decide whether a change is allowed; each handler saves once, so
    /// the sale (or return), its lines and the stock ledger land together.
    /// </summary>
    public sealed class SaleCommandHandlers(
        ISaleRepository sales,
        ISaleReturnRepository saleReturns,
        ICustomerRepository customers,
        IGenericRepository<InventoryTransaction> transactions,
        SaleDomainService saleRules,
        SaleReturnDomainService returnRules,
        IChangeTrackerResetter changeTracker)
        : ICommandHandler<CheckoutCommand>,
          ICommandHandler<QuickAddCustomerCommand>,
          ICommandHandler<ProcessReturnCommand>,
          ICommandHandler<VoidSaleCommand>
    {
        private const int MaxConcurrencyAttempts = 3;
        private const string StockConflictMessage =
            "Stock changed while you were working. Refresh and try again.";

        public async Task<Result> Handle(
            CheckoutCommand command,
            CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await AttemptCheckoutAsync(command, cancellationToken);
                }
                catch (ConcurrencyConflictException)
                {
                    if (attempt >= MaxConcurrencyAttempts)
                    {
                        return Result.Conflict(StockConflictMessage);
                    }

                    changeTracker.ResetForRetry();
                }
            }
        }

        private async Task<Result> AttemptCheckoutAsync(
            CheckoutCommand command,
            CancellationToken cancellationToken)
        {
            var request = command.Request;
            var rawItems = request.Items ?? new List<CheckoutLineItemDto>();
            var rawPayments = request.Payments ?? new List<CheckoutPaymentDto>();

            try
            {
                // Validate everything the client sent before touching stock or money.
                Sale.EnsureCartShapeIsValid(rawItems.Count, rawPayments.Count);

                foreach (var item in rawItems)
                {
                    Sale.EnsureQuantityIsValid(item.Quantity);
                }

                Sale.EnsureDiscountAndTaxAreValid(request.DiscountAmount, request.TaxAmount);

                foreach (var payment in rawPayments)
                {
                    Payment.EnsureRequestIsValid(payment.Amount, payment.ReferenceNumber);
                }

                await saleRules.EnsureCustomerIsActiveAsync(request.CustomerID, cancellationToken);

                var payable = rawPayments
                    .Where(payment => payment.Amount > 0)
                    .ToList();

                await saleRules.EnsurePaymentMethodsAreActiveAsync(
                    payable.Select(payment => payment.PaymentMethodID),
                    cancellationToken);

                var lines = rawItems.ToList();

                var products = await saleRules.EnsureLinesAreSaleableAsync(
                    lines.Select(line => (line.ProductID, line.Quantity)),
                    cancellationToken);

                var saleItems = lines
                    .Select(line => SaleItem.Create(products[line.ProductID], line.Quantity))
                    .ToList();

                var payments = payable
                    .Select(payment => Payment.Create(
                        payment.PaymentMethodID,
                        payment.Amount,
                        payment.ReferenceNumber))
                    .ToList();

                var sale = Sale.Create(
                    request.CustomerID,
                    command.CashierUserId,
                    request.DiscountAmount,
                    request.TaxAmount,
                    saleItems,
                    payments,
                    command.IdempotencyKey);

                await sales.AddAsync(sale);

                // The ledger row is written in the same commit, before the sale
                // id exists, so it carries the invoice number rather than a FK.
                foreach (var item in saleItems)
                {
                    var product = products[item.ProductID];
                    var quantity = (int)item.Quantity;

                    product.Inventory!.ApplyDelta(-quantity);

                    await transactions.AddAsync(
                        InventoryTransaction.CreateSale(
                            product.ProductID,
                            quantity,
                            sale.InvoiceNumber,
                            command.CashierUserId));
                }

                await sales.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }

        public async Task<Result> Handle(
            QuickAddCustomerCommand command,
            CancellationToken cancellationToken)
        {
            var request = command.Request;

            try
            {
                var customer = Customer.Create(
                    request.FirstName,
                    request.LastName,
                    request.Phone,
                    command.IdempotencyKey);

                await customers.AddAsync(customer);
                await customers.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }

        public async Task<Result> Handle(
            ProcessReturnCommand command,
            CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await AttemptReturnAsync(command, cancellationToken);
                }
                catch (ConcurrencyConflictException)
                {
                    if (attempt >= MaxConcurrencyAttempts)
                    {
                        return Result.Conflict(StockConflictMessage);
                    }

                    changeTracker.ResetForRetry();
                }
            }
        }

        private async Task<Result> AttemptReturnAsync(
            ProcessReturnCommand command,
            CancellationToken cancellationToken)
        {
            var request = command.Request;

            var sale = await sales.GetWithItemsAsync(request.SaleID, cancellationToken);
            if (sale is null)
            {
                return Result.NotFound("Sale not found.");
            }

            try
            {
                var approved = await returnRules.EnsureQuantitiesAreReturnableAsync(
                    sale,
                    request.Items.Select(item => (item.SaleItemID, item.Quantity)),
                    cancellationToken);

                var returnItems = approved
                    .Select(pair => SaleReturnItem.Create(
                        sale.SaleItems.First(item => item.SaleItemID == pair.Key),
                        pair.Value))
                    .ToList();

                var saleReturn = SaleReturn.Create(
                    sale.SaleID,
                    request.Reason,
                    command.CreatedBy,
                    returnItems,
                    command.IdempotencyKey);

                await saleReturns.AddAsync(saleReturn);

                foreach (var item in returnItems)
                {
                    var saleItem = sale.SaleItems
                        .First(saleLine => saleLine.SaleItemID == item.SaleItemID);

                    var quantity = (int)item.Quantity;

                    saleItem.Product.Inventory!.ApplyDelta(quantity);

                    await transactions.AddAsync(
                        InventoryTransaction.CreateReturn(
                            saleItem.ProductID,
                            quantity,
                            sale.InvoiceNumber,
                            command.CreatedBy));
                }

                await saleReturns.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }

        public async Task<Result> Handle(
            VoidSaleCommand command,
            CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await AttemptVoidAsync(command, cancellationToken);
                }
                catch (ConcurrencyConflictException)
                {
                    if (attempt >= MaxConcurrencyAttempts)
                    {
                        return Result.Conflict(StockConflictMessage);
                    }

                    changeTracker.ResetForRetry();
                }
            }
        }

        private async Task<Result> AttemptVoidAsync(
            VoidSaleCommand command,
            CancellationToken cancellationToken)
        {
            var sale = await sales.GetWithItemsAsync(command.SaleId, cancellationToken);
            if (sale is null)
            {
                return Result.NotFound("Sale not found.");
            }

            try
            {
                await saleRules.EnsureSaleCanBeVoidedAsync(sale, cancellationToken);
                sale.Void();

                foreach (var item in sale.SaleItems)
                {
                    var quantity = (int)item.Quantity;

                    item.Product.Inventory?.ApplyDelta(quantity);

                    await transactions.AddAsync(
                        InventoryTransaction.CreateVoidRestore(
                            item.ProductID,
                            quantity,
                            sale.InvoiceNumber,
                            command.VoidedBy));
                }

                await sales.UpdateAsync(sale);
                await sales.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }
    }
}
