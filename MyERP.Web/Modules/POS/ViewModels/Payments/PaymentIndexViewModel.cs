namespace MyERP.Web.Modules.POS.ViewModels.Payments
{
    public class PaymentIndexViewModel
    {
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public IReadOnlyList<PaymentListItemViewModel> Items { get; set; } = [];
    }

    public class PaymentListItemViewModel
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
