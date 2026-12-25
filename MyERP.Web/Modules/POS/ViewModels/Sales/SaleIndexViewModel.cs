namespace MyERP.Web.Modules.POS.ViewModels.Sales
{
    public class SaleIndexViewModel
    {
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public IReadOnlyList<SaleListItemViewModel> Items { get; set; } = [];
    }

    public class SaleListItemViewModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime SaleDate { get; set; }
        public string? CustomerName { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
