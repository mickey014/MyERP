namespace MyERP.Web.Modules.POS.ViewModels.Terminal
{
    /// <summary>
    /// Everything the Terminal page needs client-side, serialized to PascalCase
    /// JSON and embedded in the page. The cart lives in the browser until
    /// checkout, so there is no per-keystroke round trip.
    /// </summary>
    public class TerminalPageViewModel
    {
        public IReadOnlyList<TerminalProductViewModel> Products { get; set; } = [];
        public IReadOnlyList<TerminalCategoryViewModel> Categories { get; set; } = [];
        public IReadOnlyList<TerminalPaymentMethodViewModel> PaymentMethods { get; set; } = [];
        public IReadOnlyList<TerminalCustomerViewModel> Customers { get; set; } = [];
    }

    public class TerminalProductViewModel
    {
        public int ProductID { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public int QuantityOnHand { get; set; }
        public int CategoryID { get; set; }
    }

    public class TerminalCategoryViewModel
    {
        public int CategoryID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class TerminalPaymentMethodViewModel
    {
        public int PaymentMethodID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class TerminalCustomerViewModel
    {
        public int CustomerID { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}
