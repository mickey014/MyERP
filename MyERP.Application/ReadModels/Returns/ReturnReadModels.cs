namespace MyERP.Application.ReadModels.Returns
{
    public class ReturnListItemReadModel
    {
        public int SaleReturnID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime ReturnDate { get; set; }
        public decimal TotalRefundAmount { get; set; }
    }

    public class ReturnFormReadModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public DateTime SaleDate { get; set; }
        public IReadOnlyList<ReturnFormLineReadModel> Items { get; set; } = [];
    }

    public class ReturnFormLineReadModel
    {
        public long SaleItemID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal QuantitySold { get; set; }
        public decimal QuantityAlreadyReturned { get; set; }
        public decimal MaxReturnable => QuantitySold - QuantityAlreadyReturned;
        public decimal UnitPrice { get; set; }
    }

    /// <summary>The refund just written, read back by its idempotency key for the flash message.</summary>
    public class ReturnRefundReadModel
    {
        public int SaleReturnID { get; set; }
        public decimal TotalRefundAmount { get; set; }
    }
}
