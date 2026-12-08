using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Dtos.Products;
using MyERP.Application.ReadModels.Categories;
using MyERP.Application.ReadModels.Products;

namespace MyERP.Web.Modules.POS.ViewModels.Products
{
    /// <summary>
    /// The only place that builds product view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class ProductViewModelMappings
    {
        public static ProductItemViewModel ToItemViewModel(this ProductReadModel product) => new()
        {
            ProductID = product.ProductID,
            SKU = product.SKU,
            Barcode = product.Barcode,
            Name = product.Name,
            CategoryName = product.CategoryName,
            SellingPrice = product.SellingPrice,
            QuantityOnHand = product.QuantityOnHand,
            ReorderLevel = product.ReorderLevel,
            IsActive = product.IsActive
        };

        public static ProductIndexViewModel ToIndexViewModel(
            this IEnumerable<ProductReadModel> products,
            IEnumerable<CategoryReadModel> categories,
            string? search = null,
            int? categoryId = null) => new()
        {
            Search = search,
            CategoryID = categoryId,
            CategoryOptions = categories.ToCategoryOptions(categoryId),
            Items = products.Select(p => p.ToItemViewModel()).ToList()
        };

        /// <summary>The Edit page, pre-filled with the product as it is stored.</summary>
        public static ProductFormViewModel ToFormViewModel(this ProductReadModel product) => new()
        {
            Id = product.ProductID,
            SKU = product.SKU,
            Barcode = product.Barcode,
            Name = product.Name,
            CategoryID = product.CategoryID,
            Description = product.Description,
            CostPrice = product.CostPrice,
            SellingPrice = product.SellingPrice,
            ReorderLevel = product.ReorderLevel,
            IsActive = product.IsActive
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static ProductFormViewModel ToFormViewModel(
            this ProductRequestDto request,
            int? productId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = productId,
            IdempotencyKey = idempotencyKey,
            SKU = request.SKU,
            Barcode = request.Barcode,
            Name = request.Name,
            CategoryID = request.CategoryID == 0 ? null : request.CategoryID,
            Description = request.Description,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            ReorderLevel = request.ReorderLevel,
            IsActive = request.IsActive
        };

        public static IReadOnlyList<SelectListItem> ToCategoryOptions(
            this IEnumerable<CategoryReadModel> categories,
            int? selectedId)
        {
            var options = new List<SelectListItem>
            {
                new("-- Select a category --", string.Empty, selectedId is null)
            };

            options.AddRange(categories.Select(c => new SelectListItem(
                c.Name,
                c.CategoryID.ToString(),
                c.CategoryID == selectedId)));

            return options;
        }
    }
}
