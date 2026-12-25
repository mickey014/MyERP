namespace MyERP.Web.Modules.POS.ViewModels.Categories
{
    /// <summary>Read side: one row of the category list.</summary>
    public class CategoryItemViewModel
    {
        public int CategoryID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ProductCount { get; set; }
    }
}
