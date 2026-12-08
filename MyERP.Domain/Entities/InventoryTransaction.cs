using MyERP.Domain.Enums;

namespace MyERP.Domain.Entities
{
    public class InventoryTransaction
    {
        public long InventoryTransactionID { get; set; }

        public int ProductID { get; set; }
        public Product Product { get; set; } = null!;

        public InventoryTransactionType TransactionType { get; private set; }

        /// <summary>Signed: positive for stock in, negative for stock out.</summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Loose pointer to whatever caused this movement (e.g. a SaleID).
        /// Deliberately not a hard foreign key — the source can be a sale
        /// today and a purchase order or transfer once those modules
        /// exist, so this stays a plain nullable value, not a navigation.
        /// </summary>
        public long? ReferenceID { get; set; }

        public string? ReferenceNumber { get; set; }

        public string? Remarks { get; set; }

        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

        public string? CreatedBy { get; set; }

        /// <summary>Creates a signed adjustment entry for a stock movement.</summary>
        public static InventoryTransaction CreateAdjustment(
            int productId,
            int quantity,
            string? remarks,
            string? createdBy = null)
        {
            var transaction = new InventoryTransaction
            {
                ProductID = productId,
                Quantity = quantity,
                Remarks = remarks,
                TransactionDate = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            transaction.AdjustmentType();
            return transaction;
        }

        /// <summary>Stock leaving the shelf because it was sold at the Terminal.</summary>
        public static InventoryTransaction CreateSale(
            int productId,
            int quantity,
            string? referenceNumber,
            string? createdBy = null)
        {
            var transaction = new InventoryTransaction
            {
                ProductID = productId,
                Quantity = -Math.Abs(quantity),
                ReferenceNumber = referenceNumber,
                Remarks = "Sold at POS Terminal",
                TransactionDate = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            transaction.SaleType();
            return transaction;
        }

        /// <summary>Stock coming back because a customer returned it.</summary>
        public static InventoryTransaction CreateReturn(
            int productId,
            int quantity,
            string? referenceNumber,
            string? createdBy = null)
        {
            var transaction = new InventoryTransaction
            {
                ProductID = productId,
                Quantity = Math.Abs(quantity),
                ReferenceNumber = referenceNumber,
                Remarks = "Customer return",
                TransactionDate = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            transaction.ReturnType();
            return transaction;
        }

        /// <summary>Stock restored because a completed sale was voided.</summary>
        public static InventoryTransaction CreateVoidRestore(
            int productId,
            int quantity,
            string? referenceNumber,
            string? createdBy = null)
        {
            var transaction = new InventoryTransaction
            {
                ProductID = productId,
                Quantity = Math.Abs(quantity),
                ReferenceNumber = referenceNumber,
                Remarks = "Sale voided — stock restored",
                TransactionDate = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            transaction.AdjustmentType();
            return transaction;
        }

        public void PurchaseType()
        {
            TransactionType = InventoryTransactionType.Purchase;
        }
        public void SaleType()
        {
            TransactionType = InventoryTransactionType.Sale;
        }
        public void ReturnType()
        {
            TransactionType = InventoryTransactionType.Return;
        }
        public void AdjustmentType()
        {
            TransactionType = InventoryTransactionType.Adjustment;
        }
        public void TransferType()
        {
            TransactionType = InventoryTransactionType.Transfer;
        }

    }

}
