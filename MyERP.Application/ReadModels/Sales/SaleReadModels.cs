using MyERP.Domain.Enums;

namespace MyERP.Application.ReadModels.Sales
{
    public class SaleListItemReadModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime SaleDate { get; set; }
        public string? CustomerName { get; set; }
        public decimal TotalAmount { get; set; }
        public SaleStatus Status { get; set; }
    }

    public class SaleDetailReadModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime SaleDate { get; set; }
        public string? CustomerName { get; set; }
        public SaleStatus Status { get; set; }
        public bool IsVoided { get; set; }
        public bool HasReturns { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public IReadOnlyList<SaleDetailLineReadModel> Items { get; set; } = [];
        public IReadOnlyList<SaleDetailPaymentReadModel> Payments { get; set; } = [];
    }

    public class SaleDetailLineReadModel
    {
        public string ProductName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class SaleDetailPaymentReadModel
    {
        public string MethodName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? ReferenceNumber { get; set; }
        public DateTime PaidAt { get; set; }
    }

    /// <summary>The receipt shown by the Terminal after a checkout, read back by key.</summary>
    public class SaleReceiptReadModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal AmountTendered { get; set; }
        public decimal ChangeDue { get; set; }
    }
}
