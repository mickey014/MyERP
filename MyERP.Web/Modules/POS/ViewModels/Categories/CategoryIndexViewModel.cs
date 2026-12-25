namespace MyERP.Web.Modules.POS.ViewModels.Categories
{
    /// <summary>Read side: everything the category list page shows.</summary>
    public class CategoryIndexViewModel
    {
        public string PageTitle { get; set; } = "Categories";

        public string PageDescription { get; set; } = "Organize products into groups for the catalog and terminal.";

        public IReadOnlyList<CategoryItemViewModel> Categories { get; set; } = Array.Empty<CategoryItemViewModel>();

        public int TotalCategories => Categories.Count;

        public int ActiveCategories => Categories.Count(c => c.IsActive);

        public int InactiveCategories => Categories.Count(c => !c.IsActive);
    }
}
