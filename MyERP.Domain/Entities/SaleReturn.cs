using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class SaleReturn
    {
        private SaleReturn()
        {
        }

        public int SaleReturnID { get; private set; }

        public long SaleID { get; private set; }
        public Sale Sale { get; set; } = null!;

        public DateTime ReturnDate { get; private set; } = DateTime.UtcNow;

        public string? Reason { get; private set; }

        public decimal TotalRefundAmount { get; private set; }

        public string? CreatedBy { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Key the return command was sent with, so a replayed submit is harmless.</summary>
        public Guid? IdempotencyKey { get; private set; }

        public ICollection<SaleReturnItem> SaleReturnItems { get; set; } = new List<SaleReturnItem>();

        /// <summary>
        /// Builds a return and its refund total from the returned lines.
        /// </summary>
        /// <exception cref="DomainException">No lines were selected.</exception>
        public static SaleReturn Create(
            long saleId,
            string? reason,
            string? createdBy,
            IEnumerable<SaleReturnItem> items,
            Guid? idempotencyKey = null)
        {
            var itemList = items?.ToList() ?? new List<SaleReturnItem>();

            if (itemList.Count == 0)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Select at least one item, with a quantity, to return.");
            }

            return new SaleReturn
            {
                SaleID = saleId,
                ReturnDate = DateTime.UtcNow,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                TotalRefundAmount = itemList.Sum(item => item.RefundAmount),
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow,
                IdempotencyKey = idempotencyKey,
                SaleReturnItems = itemList
            };
        }
    }
}
