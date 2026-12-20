using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Payment
    {
        public const int ReferenceMaxLength = 100;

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

        /// <summary>Payment amounts must be zero-or-more money amounts with at most 2 decimals.</summary>
        /// <exception cref="DomainException">The amount is outside the accepted range.</exception>
        public static void EnsureAmountIsValid(decimal amount)
        {
            if (!ValidationLimits.IsValidMoney(amount))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Each payment must be an amount of zero or more, with at most 2 decimal places.");
            }
        }

        /// <summary>Payment references can be at most 100 characters after trimming.</summary>
        /// <exception cref="DomainException">The reference is too long.</exception>
        public static void EnsureReferenceIsValid(string? referenceNumber)
        {
            if (referenceNumber is not null && referenceNumber.Trim().Length > ReferenceMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Payment reference numbers can be at most {ReferenceMaxLength} characters.");
            }
        }

        /// <summary>Validates the raw amount and reference posted for one tender.</summary>
        public static void EnsureRequestIsValid(decimal amount, string? referenceNumber)
        {
            EnsureAmountIsValid(amount);
            EnsureReferenceIsValid(referenceNumber);
        }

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

            EnsureAmountIsValid(amount);
            EnsureReferenceIsValid(referenceNumber);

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
