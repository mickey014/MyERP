using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Sale rules that need more than one aggregate: the products in a cart,
    /// their stock, the customer and the payment methods.
    /// </summary>
    public class SaleDomainService(
        IProductRepository products,
        ICustomerRepository customers,
        IPaymentMethodRepository paymentMethods,
        ISaleReturnRepository returns)
    {
        /// <summary>
        /// A sale that already has returns cannot be voided: the returned items
        /// are already back in stock and refunded, so voiding it would restore
        /// stock twice and leave the refund records behind.
        /// </summary>
        /// <exception cref="DomainException">The sale has returns (<see cref="ErrorKind.Conflict"/>).</exception>
        public async Task EnsureSaleCanBeVoidedAsync(
            Sale sale,
            CancellationToken cancellationToken = default)
        {
            if (await returns.HasReturnsAsync(sale.SaleID, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Conflict,
                    "This sale has returns on it, so it can't be voided. " +
                    "The returned items are already back in stock and refunded.");
            }
        }

        /// <summary>
        /// Verifies the cart shape, every requested line exists, is active and
        /// has enough stock. Returns the tracked products (with their inventory)
        /// so the caller can build the sale lines from the stored prices.
        /// </summary>
        /// <exception cref="DomainException">A line is empty, unavailable or exceeds stock.</exception>
        public async Task<IReadOnlyDictionary<int, Product>> EnsureLinesAreSaleableAsync(
            IEnumerable<(int ProductId, decimal Quantity)> lines,
            CancellationToken cancellationToken = default)
        {
            var lineList = lines?.ToList() ?? [];

            if (lineList.Count == 0)
            {
                throw new DomainException(ErrorKind.Validation, "The cart is empty.");
            }

            if (lineList.Count > Sale.MaxLines)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"A sale can have at most {Sale.MaxLines} lines.");
            }

            foreach (var line in lineList)
            {
                Sale.EnsureQuantityIsValid(line.Quantity);
            }

            // Sum repeated lines for the same product, so a split cart can't
            // slip past the stock check.
            var requestedQuantities = lineList
                .GroupBy(line => line.ProductId)
                .ToDictionary(group => group.Key, group => group.Sum(line => line.Quantity));

            var loaded = await products.GetByIdsWithInventoryAsync(
                requestedQuantities.Keys,
                cancellationToken);

            var productMap = loaded.ToDictionary(product => product.ProductID);

            foreach (var (productId, quantity) in requestedQuantities)
            {
                if (!productMap.TryGetValue(productId, out var product) || !product.IsActive)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "A product in the cart is no longer available. Refresh and try again.");
                }

                var onHand = product.Inventory?.QuantityOnHand ?? 0;

                if (onHand < quantity)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        $"Not enough stock for \"{product.Name}\" — only {onHand} left.");
                }
            }

            return productMap;
        }

        /// <summary>Verifies a supplied customer exists and is still active.</summary>
        /// <exception cref="DomainException">The customer is inactive or missing.</exception>
        public async Task EnsureCustomerIsActiveAsync(
            int? customerId,
            CancellationToken cancellationToken = default)
        {
            if (!customerId.HasValue)
            {
                return;
            }

            if (!await customers.IsActiveAsync(customerId.Value, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "That customer is no longer available. Pick another, or sell to a walk-in.");
            }
        }

        /// <summary>Verifies every payment method used is active and exists.</summary>
        /// <exception cref="DomainException">A payment method is invalid or inactive.</exception>
        public async Task EnsurePaymentMethodsAreActiveAsync(
            IEnumerable<int> paymentMethodIds,
            CancellationToken cancellationToken = default)
        {
            var ids = paymentMethodIds.Distinct().ToList();

            if (ids.Count == 0)
            {
                return;
            }

            if (!await paymentMethods.AreAllActiveAsync(ids, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Choose a valid payment method for each payment.");
            }
        }
    }
}
