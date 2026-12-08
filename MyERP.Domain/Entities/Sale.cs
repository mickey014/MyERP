using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Sale
    {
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

            if (itemList.Count == 0)
            {
                throw new DomainException(ErrorKind.Validation, "The cart is empty.");
            }

            if (discountAmount < 0)
            {
                throw new DomainException(ErrorKind.Validation, "Discount must be zero or more.");
            }

            if (taxAmount < 0)
            {
                throw new DomainException(ErrorKind.Validation, "Tax must be zero or more.");
            }

            var subTotal = itemList.Sum(item => item.LineTotal);
            var total = Math.Max(0, subTotal - discountAmount + taxAmount);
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
