using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class SaleReturnItem
    {
        private SaleReturnItem()
        {
        }

        public int SaleReturnItemID { get; private set; }

        public int SaleReturnID { get; private set; }
        public SaleReturn SaleReturn { get; set; } = null!;

        public long SaleItemID { get; private set; }
        public SaleItem SaleItem { get; set; } = null!;

        public decimal Quantity { get; private set; }

        public decimal RefundAmount { get; private set; }

        /// <summary>
        /// Builds one returned line. The refund uses the price the item was
        /// actually sold at, not the product's current price.
        /// </summary>
        /// <exception cref="DomainException">The quantity is not acceptable.</exception>
        public static SaleReturnItem Create(SaleItem saleItem, decimal quantity)
        {
            if (saleItem is null)
            {
                throw new DomainException(ErrorKind.Validation, "A sale item is required.");
            }

            if (quantity <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Return quantity must be greater than zero.");
            }

            if (quantity != decimal.Truncate(quantity))
            {
                throw new DomainException(ErrorKind.Validation, "Return quantities must be whole numbers.");
            }

            return new SaleReturnItem
            {
                SaleItemID = saleItem.SaleItemID,
                Quantity = quantity,
                RefundAmount = saleItem.UnitPrice * quantity
            };
        }
    }
}
