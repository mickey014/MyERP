using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    /// <summary>High-volume transactional table — bigint key (Section 41).</summary>
    public class SaleItem
    {
        private SaleItem()
        {
        }

        public long SaleItemID { get; private set; }

        public long SaleID { get; private set; }
        public Sale Sale { get; set; } = null!;

        public int ProductID { get; private set; }
        public Product Product { get; set; } = null!;

        public decimal Quantity { get; private set; }

        public decimal UnitPrice { get; private set; }

        public decimal DiscountAmount { get; private set; }

        public decimal TaxAmount { get; private set; }

        public decimal LineTotal { get; private set; }

        public ICollection<SaleReturnItem> SaleReturnItems { get; set; } = new List<SaleReturnItem>();

        /// <summary>
        /// Builds a sale line from the stored product. The unit price always
        /// comes from the product, never from the client.
        /// </summary>
        /// <exception cref="DomainException">The quantity is not positive.</exception>
        public static SaleItem Create(Product product, decimal quantity)
        {
            if (product is null)
            {
                throw new DomainException(ErrorKind.Validation, "A product is required.");
            }

            if (quantity <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Quantity must be greater than zero.");
            }

            return new SaleItem
            {
                ProductID = product.ProductID,
                Quantity = quantity,
                UnitPrice = product.SellingPrice,
                DiscountAmount = 0,
                TaxAmount = 0,
                LineTotal = product.SellingPrice * quantity
            };
        }
    }
}
