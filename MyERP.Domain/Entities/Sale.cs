using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Sale
    {
        public const int MaxLines = 200;
        public const int MaxPayments = 20;
        public const decimal MaxSaleSubtotal = 1_000_000_000_000m;

        private Sale()
        {
        }

        public long SaleID { get; private set; }

        public string InvoiceNumber { get; private set; } = string.Empty;

        /// <summary>Nullable — POS supports walk-in sales with no customer selected.</summary>
        public int? CustomerID { get; private set; }
        public Customer? Customer { get; set; }

        /// <summary>
        /// ApplicationUser.Id of the cashier. Plain string, not a
        /// navigation-backed FK — see ApplicationDbContext.
        /// </summary>
        public string? CashierUserID { get; private set; }

        public DateTime SaleDate { get; private set; } = DateTime.UtcNow;

        public decimal SubTotal { get; private set; }

        public decimal DiscountAmount { get; private set; }

        public decimal TaxAmount { get; private set; }

        public decimal TotalAmount { get; private set; }

        public SaleStatus Status { get; private set; } = SaleStatus.Completed;

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>
        /// The key the checkout command was sent with. The Terminal reads the
        /// sale back by this key after a (possibly replayed) checkout so a
        /// double-submit shows the original receipt instead of a second sale.
        /// </summary>
        public Guid? IdempotencyKey { get; private set; }

        // Navigation
        public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<SaleReturn> SaleReturns { get; set; } = new List<SaleReturn>();

        /// <summary>Checks the cart's line/payment counts against the sale limits.</summary>
        /// <exception cref="DomainException">The cart is empty or too large.</exception>
        public static void EnsureCartShapeIsValid(int lineCount, int paymentCount)
        {
            if (lineCount == 0)
            {
                throw new DomainException(ErrorKind.Validation, "The cart is empty.");
            }

            if (lineCount > MaxLines)
            {
                throw new DomainException(ErrorKind.Validation, $"A sale can have at most {MaxLines} lines.");
            }

            if (paymentCount > MaxPayments)
            {
                throw new DomainException(ErrorKind.Validation, $"A sale can have at most {MaxPayments} payments.");
            }
        }

        /// <summary>A sale line quantity must be a whole number from 1 to 1,000,000.</summary>
        /// <exception cref="DomainException">The quantity is outside the accepted range.</exception>
        public static void EnsureQuantityIsValid(decimal quantity)
        {
            if (quantity < 1m || quantity > ValidationLimits.MaxQuantity || quantity != decimal.Truncate(quantity))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Every quantity must be a whole number from 1 to 1,000,000.");
            }
        }

        /// <summary>Discount and tax must be zero-or-more money amounts with at most 2 decimals.</summary>
        /// <exception cref="DomainException">Either amount is not acceptable.</exception>
        public static void EnsureDiscountAndTaxAreValid(decimal discountAmount, decimal taxAmount)
        {
            if (!ValidationLimits.IsValidMoney(discountAmount) || !ValidationLimits.IsValidMoney(taxAmount))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Discount and tax must be amounts of zero or more, with at most 2 decimal places.");
            }
        }

        /// <summary>
        /// Builds a completed sale: totals are computed from the line items and
        /// the payments must cover the total. Prices live on <see cref="SaleItem"/>,
        /// which the caller creates from the stored product price.
        /// </summary>
        /// <exception cref="DomainException">The cart, discount, tax or payment is not acceptable.</exception>
        public static Sale Create(
            int? customerId,
            string? cashierUserId,
            decimal discountAmount,
            decimal taxAmount,
            IEnumerable<SaleItem> items,
            IEnumerable<Payment> payments,
            Guid? idempotencyKey = null,
            string? invoiceNumber = null)
        {
            var itemList = items?.ToList() ?? new List<SaleItem>();
            var paymentList = payments?.ToList() ?? new List<Payment>();

            EnsureCartShapeIsValid(itemList.Count, paymentList.Count);

            foreach (var item in itemList)
            {
                EnsureQuantityIsValid(item.Quantity);
            }

            EnsureDiscountAndTaxAreValid(discountAmount, taxAmount);

            foreach (var payment in paymentList)
            {
                Payment.EnsureAmountIsValid(payment.Amount);
                Payment.EnsureReferenceIsValid(payment.ReferenceNumber);
            }

            var subTotal = itemList.Sum(item => item.LineTotal);

            if (subTotal > MaxSaleSubtotal)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "That sale is larger than the system supports. Split it into smaller sales.");
            }

            if (discountAmount > subTotal)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"The discount (\u20b1{discountAmount:N2}) can't be more than the subtotal (\u20b1{subTotal:N2}).");
            }

            var total = subTotal - discountAmount + taxAmount;
            var tendered = paymentList.Sum(payment => payment.Amount);

            if (paymentList.Count == 0 || tendered < total)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Payment of \u20b1{tendered:N2} doesn't cover the total of \u20b1{total:N2}.");
            }

            return new Sale
            {
                InvoiceNumber = string.IsNullOrWhiteSpace(invoiceNumber)
                    ? GenerateInvoiceNumber()
                    : invoiceNumber.Trim(),
                CustomerID = customerId,
                CashierUserID = cashierUserId,
                SaleDate = DateTime.UtcNow,
                SubTotal = subTotal,
                DiscountAmount = discountAmount,
                TaxAmount = taxAmount,
                TotalAmount = total,
                Status = SaleStatus.Completed,
                CreatedAt = DateTime.UtcNow,
                IdempotencyKey = idempotencyKey,
                SaleItems = itemList,
                Payments = paymentList
            };
        }

        public static string GenerateInvoiceNumber()
        {
            return $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        /// <summary>Marks the sale voided. A sale can only be voided once.</summary>
        /// <exception cref="DomainException">The sale is already voided (<see cref="ErrorKind.Conflict"/>).</exception>
        public void Void()
        {
            if (Status == SaleStatus.Voided)
            {
                throw new DomainException(ErrorKind.Conflict, "That sale is already voided.");
            }

            Status = SaleStatus.Voided;
        }
    }
}
