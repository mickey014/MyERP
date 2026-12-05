using MyERP.Application.Dtos.Categories;
using MyERP.Application.ReadModels.Categories;

namespace MyERP.Web.Modules.POS.ViewModels.Categories
{
    /// <summary>
    /// The only place that builds category view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class CategoryViewModelMappings
    {
        public static CategoryItemViewModel ToItemViewModel(this CategoryReadModel category) => new()
        {
            CategoryID = category.CategoryID,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt,
            ProductCount = category.ProductCount
        };

        public static CategoryIndexViewModel ToIndexViewModel(this IEnumerable<CategoryReadModel> categories) => new()
        {
            Categories = categories.Select(c => c.ToItemViewModel()).ToList()
        };

        /// <summary>The Edit page, pre-filled with the category as it is stored.</summary>
        public static CategoryFormViewModel ToFormViewModel(this CategoryReadModel category) => new()
        {
            Id = category.CategoryID,
            Name = category.Name,
            Description = category.Description
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static CategoryFormViewModel ToFormViewModel(
            this CategoryRequestDto request,
            int? categoryId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = categoryId,
            IdempotencyKey = idempotencyKey,
            Name = request.Name,
            Description = request.Description
        };
    }
}
