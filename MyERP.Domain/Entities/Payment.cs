using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Payment
    {
        private Payment()
        {
        }

        public long PaymentID { get; private set; }

        public long SaleID { get; private set; }
        public Sale Sale { get; set; } = null!;

        public int PaymentMethodID { get; private set; }
        public PaymentMethod PaymentMethod { get; set; } = null!;

        public decimal Amount { get; private set; }

        /// <summary>GCash/card reference number, if applicable.</summary>
        public string? ReferenceNumber { get; private set; }

        public DateTime PaidAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Builds one tender against a sale.</summary>
        /// <exception cref="DomainException">The method or amount is not acceptable.</exception>
        public static Payment Create(int paymentMethodId, decimal amount, string? referenceNumber)
        {
            if (paymentMethodId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a payment method.");
            }

            if (amount <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Payment amount must be greater than zero.");
            }

            return new Payment
            {
                PaymentMethodID = paymentMethodId,
                Amount = amount,
                ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber)
                    ? null
                    : referenceNumber.Trim(),
                PaidAt = DateTime.UtcNow
            };
        }
    }
}
