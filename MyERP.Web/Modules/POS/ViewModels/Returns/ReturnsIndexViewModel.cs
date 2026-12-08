namespace MyERP.Web.Modules.POS.ViewModels.Returns
{
    public class ReturnsIndexViewModel
    {
        public string? NotFoundMessage { get; set; }
        public IReadOnlyList<ReturnsRecentItemViewModel> RecentReturns { get; set; } = [];
    }

    public class ReturnsRecentItemViewModel
    {
        public int SaleReturnID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime ReturnDate { get; set; }
        public decimal TotalRefundAmount { get; set; }
    }
}
