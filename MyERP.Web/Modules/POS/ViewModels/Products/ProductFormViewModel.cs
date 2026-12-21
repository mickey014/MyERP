using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.POS.ViewModels.Products
{
    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends a ProductRequestDto (Application layer), not this class.
    /// </summary>
    public class ProductFormViewModel
    {
        /// <summary>Null when creating; the product being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice creates only one product.
        /// Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required, StringLength(Product.SkuMaxLength)]
        public string SKU { get; set; } = string.Empty;

        [StringLength(Product.BarcodeMaxLength)]
        public string? Barcode { get; set; }

        [Required, StringLength(Product.NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a category.")]
        public int? CategoryID { get; set; }

        [StringLength(Product.DescriptionMaxLength)]
        public string? Description { get; set; }

        [Range(0, 999999999, ErrorMessage = "Cost price must be zero or more.")]
        [MaxDecimalPlaces(2)]
        public decimal CostPrice { get; set; }

        [Range(0, 999999999, ErrorMessage = "Selling price must be zero or more.")]
        [MaxDecimalPlaces(2)]
        public decimal SellingPrice { get; set; }

        [Range(0, Product.MaxReorderLevel, ErrorMessage = "Reorder level must be zero or more.")]
        public int ReorderLevel { get; set; }

        public bool IsActive { get; set; } = true;

        public IReadOnlyList<SelectListItem> CategoryOptions { get; set; } =
            Array.Empty<SelectListItem>();
    }
}
