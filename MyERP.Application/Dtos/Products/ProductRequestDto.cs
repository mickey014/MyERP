using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Products
{
    /// <summary>
    /// Write side: the data a caller sends to create or change a product.
    /// Which product is being changed travels separately, as the command's id.
    /// </summary>
    public class ProductRequestDto
    {
        [Required, StringLength(Product.SkuMaxLength)]
        public string SKU { get; set; } = string.Empty;

        [StringLength(Product.BarcodeMaxLength)]
        public string? Barcode { get; set; }

        [Required, StringLength(Product.NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
        public int CategoryID { get; set; }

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
    }
}
