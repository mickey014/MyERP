namespace MyERP.Application.ReadModels.Payments
{
    public class PaymentListItemReadModel
    {
        public long PaymentID { get; set; }
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string MethodName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? ReferenceNumber { get; set; }
        public DateTime PaidAt { get; set; }
    }
}
