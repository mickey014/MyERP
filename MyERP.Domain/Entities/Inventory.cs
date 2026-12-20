using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Inventory
    {
        private Inventory()
        {
        }

        public int InventoryID { get; set; }

        public int ProductID { get; private set; }
        public Product Product { get; set; } = null!;

        public int QuantityOnHand { get; private set; }

        public int ReservedQuantity { get; private set; }

        public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Creates the companion stock row for a new product.</summary>
        public static Inventory CreateFor(Product product)
        {
            return new Inventory
            {
                Product = product,
                ProductID = product.ProductID,
                QuantityOnHand = 0,
                ReservedQuantity = 0,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>Creates a stock row for a product that does not have one yet.</summary>
        public static Inventory CreateForProduct(int productId)
        {
            return new Inventory
            {
                ProductID = productId,
                QuantityOnHand = 0,
                ReservedQuantity = 0,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>Stock quantities must be between 0 and 1,000,000.</summary>
        /// <exception cref="DomainException">The quantity is outside the accepted range.</exception>
        public static void EnsureQuantityIsValid(int quantity)
        {
            if (quantity < 0 || quantity > ValidationLimits.MaxQuantity)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Quantity must be between 0 and 1,000,000.");
            }
        }

        /// <summary>
        /// Applies a signed stock movement. Stock can never fall below zero or
        /// exceed the system's quantity limit.
        /// </summary>
        /// <exception cref="DomainException">The movement would make stock invalid.</exception>
        public void ApplyDelta(int delta)
        {
            var nextQuantity = (long)QuantityOnHand + delta;

            if (nextQuantity < 0)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Cannot remove {Math.Abs((long)delta)} unit(s); only {QuantityOnHand} on hand.");
            }

            if (nextQuantity > ValidationLimits.MaxQuantity)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Quantity must be between 0 and 1,000,000.");
            }

            QuantityOnHand = (int)nextQuantity;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>Sets stock to an exact count.</summary>
        /// <exception cref="DomainException">The count is outside the accepted range.</exception>
        public void SetQuantity(int quantity)
        {
            EnsureQuantityIsValid(quantity);

            QuantityOnHand = quantity;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
