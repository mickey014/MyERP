using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Return rules that need both the sale and everything already returned
    /// against it.
    /// </summary>
    public class SaleReturnDomainService(ISaleReturnRepository returns)
    {
        /// <summary>
        /// Verifies each requested line belongs to the sale and that no line is
        /// returned beyond what was sold minus what already came back.
        /// </summary>
        /// <returns>SaleItemID -> quantity to return.</returns>
        /// <exception cref="DomainException">
        /// The sale is voided, the selection is empty, or a line exceeds its
        /// returnable quantity.
        /// </exception>
        public async Task<IReadOnlyDictionary<long, decimal>> EnsureQuantitiesAreReturnableAsync(
            Sale sale,
            IEnumerable<(long SaleItemId, decimal Quantity)> lines,
            CancellationToken cancellationToken = default)
        {
            if (sale.Status == SaleStatus.Voided)
            {
                throw new DomainException(
                    ErrorKind.Conflict,
                    "This sale was voided — there's nothing to return.");
            }

            var lineList = lines?
                .Where(line => line.Quantity > 0)
                .ToList() ?? [];

            if (lineList.Count == 0)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Select at least one item, with a quantity, to return.");
            }

            var alreadyReturned = await returns.GetReturnedQuantitiesAsync(
                sale.SaleID,
                cancellationToken);

            var approved = new Dictionary<long, decimal>();

            foreach (var line in lineList)
            {
                var saleItem = sale.SaleItems
                    .FirstOrDefault(item => item.SaleItemID == line.SaleItemId);

                if (saleItem is null)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "An item in the return does not belong to this sale.");
                }

                if (line.Quantity != decimal.Truncate(line.Quantity))
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "Return quantities must be whole numbers.");
                }

                var maxReturnable = saleItem.Quantity
                    - alreadyReturned.GetValueOrDefault(saleItem.SaleItemID);

                if (line.Quantity > maxReturnable)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        $"Can't return {line.Quantity:N0} of \"{saleItem.Product.Name}\" — only {maxReturnable:N0} can still be returned.");
                }

                approved[saleItem.SaleItemID] = line.Quantity;
            }

            return approved;
        }
    }
}
