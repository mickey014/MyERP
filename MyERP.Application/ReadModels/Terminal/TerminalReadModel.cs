namespace MyERP.Application.ReadModels.Terminal
{
    /// <summary>
    /// Everything the Terminal page needs client-side, serialized to JSON and
    /// embedded in the page — the cart itself lives in the browser until
    /// checkout, so there is no per-keystroke round trip.
    /// </summary>
    public class TerminalReadModel
    {
        public IReadOnlyList<TerminalProductReadModel> Products { get; set; } = [];
        public IReadOnlyList<TerminalCategoryReadModel> Categories { get; set; } = [];
        public IReadOnlyList<TerminalPaymentMethodReadModel> PaymentMethods { get; set; } = [];
        public IReadOnlyList<TerminalCustomerReadModel> Customers { get; set; } = [];
    }

    public class TerminalProductReadModel
    {
        public int ProductID { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public int QuantityOnHand { get; set; }
        public int CategoryID { get; set; }
    }

    public class TerminalCategoryReadModel
    {
        public int CategoryID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class TerminalPaymentMethodReadModel
    {
        public int PaymentMethodID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class TerminalCustomerReadModel
    {
        public int CustomerID { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    /// <summary>The customer a quick-add created, read back by its idempotency key.</summary>
    public class CustomerLookupReadModel
    {
        public int CustomerID { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}
