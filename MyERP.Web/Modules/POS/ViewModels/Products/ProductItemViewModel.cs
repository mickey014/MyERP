namespace MyERP.Web.Modules.POS.ViewModels.Products
{
    /// <summary>Read side: one row of the product list.</summary>
    public class ProductItemViewModel
    {
        public int ProductID { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public decimal SellingPrice { get; set; }
        public int QuantityOnHand { get; set; }
        public int ReorderLevel { get; set; }
        public bool IsActive { get; set; }
        public bool IsLowStock => QuantityOnHand <= ReorderLevel;
    }
}
