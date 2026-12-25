namespace MyERP.Web.Modules.POS.ViewModels.Inventory
{
    /// <summary>Read side: everything the inventory list page shows.</summary>
    public class InventoryIndexViewModel
    {
        public string PageTitle { get; set; } = "Inventory";

        public string PageDescription { get; set; } =
            "Current stock on hand for every active product.";

        public string? Search { get; set; }

        public IReadOnlyList<InventoryRowViewModel> Items { get; set; } =
            Array.Empty<InventoryRowViewModel>();

        public int TotalProducts => Items.Count;

        public int LowStockProducts => Items.Count(i => i.IsLowStock);
    }
}
