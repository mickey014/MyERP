namespace MyERP.Web.Modules.POS.ViewModels.Inventory
{
    /// <summary>Read side: one row of the inventory list.</summary>
    public class InventoryRowViewModel
    {
        public int ProductID { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public int QuantityOnHand { get; set; }
        public int ReservedQuantity { get; set; }
        public int ReorderLevel { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsLowStock => QuantityOnHand <= ReorderLevel;
    }
}
