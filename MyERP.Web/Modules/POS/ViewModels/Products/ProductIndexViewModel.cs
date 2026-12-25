using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyERP.Web.Modules.POS.ViewModels.Products
{
    /// <summary>Read side: everything the product list page shows.</summary>
    public class ProductIndexViewModel
    {
        public string PageTitle { get; set; } = "Products";

        public string PageDescription { get; set; } =
            "The catalog the Terminal and Categories pages draw from.";

        public string? Search { get; set; }

        public int? CategoryID { get; set; }

        public IReadOnlyList<SelectListItem> CategoryOptions { get; set; } =
            Array.Empty<SelectListItem>();

        public IReadOnlyList<ProductItemViewModel> Items { get; set; } =
            Array.Empty<ProductItemViewModel>();

        public int TotalProducts => Items.Count;

        public int ActiveProducts => Items.Count(p => p.IsActive);

        public int LowStockProducts => Items.Count(p => p.IsLowStock);
    }
}
