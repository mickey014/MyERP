using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Sale rules that need more than one aggregate: the products in a cart and
    /// the stock behind each of them.
    /// </summary>
    public class SaleDomainService(IProductRepository products)
    {
        /// <summary>
        /// Verifies every requested line exists, is active and has enough stock.
        /// Returns the tracked products (with their inventory) so the caller can
        /// build the sale lines from the stored prices.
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

            foreach (var line in lineList)
            {
                if (line.Quantity <= 0)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "Quantity must be greater than zero.");
                }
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
    }
}
