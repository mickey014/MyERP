using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Product
    {
        public const int SkuMaxLength = 50;
        public const int BarcodeMaxLength = 50;
        public const int NameMaxLength = 200;
        public const int DescriptionMaxLength = 1000;
        public const int MaxReorderLevel = 999_999;
        public const decimal MaxPrice = 999_999_999m;

        // EF Core uses this; application code creates products with Create().
        private Product()
        {
        }

        public int ProductID { get; set; }

        public string SKU { get; private set; } = string.Empty;

        /// <summary>Optional — not every product is barcoded.</summary>
        public string? Barcode { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public int CategoryID { get; private set; }
        public Category Category { get; set; } = null!;

        public string? Description { get; private set; }

        public decimal CostPrice { get; private set; }

        public decimal SellingPrice { get; private set; }

        public int ReorderLevel { get; private set; }

        public bool IsActive { get; private set; } = true;

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<ProductPrice> PriceHistory { get; set; } = new List<ProductPrice>();
        public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
        public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
        public Inventory? Inventory { get; set; }

        /// <summary>Creates a product, enforcing the catalog rules.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static Product Create(
            string sku,
            string? barcode,
            string name,
            int categoryId,
            string? description,
            decimal costPrice,
            decimal sellingPrice,
            int reorderLevel,
            bool isActive = true)
        {
            var product = new Product();
            product.SetDetails(sku, barcode, name, categoryId, description, costPrice, sellingPrice, reorderLevel);
            product.IsActive = isActive;
            return product;
        }

        /// <summary>Changes the editable catalog fields, enforcing the same rules as Create.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(
            string sku,
            string? barcode,
            string name,
            int categoryId,
            string? description,
            decimal costPrice,
            decimal sellingPrice,
            int reorderLevel,
            bool isActive)
        {
            SetDetails(sku, barcode, name, categoryId, description, costPrice, sellingPrice, reorderLevel);
            IsActive = isActive;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>A deactivated product is hidden from new sales; history is kept.</summary>
        public void Deactivate()
        {
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Activate()
        {
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        private void SetDetails(
            string sku,
            string? barcode,
            string name,
            int categoryId,
            string? description,
            decimal costPrice,
            decimal sellingPrice,
            int reorderLevel)
        {
            sku = (sku ?? string.Empty).Trim();
            barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
            name = (name ?? string.Empty).Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (sku.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "SKU is required.");
            }

            if (sku.Length > SkuMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"SKU cannot be longer than {SkuMaxLength} characters.");
            }

            if (barcode is { Length: > BarcodeMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Barcode cannot be longer than {BarcodeMaxLength} characters.");
            }

            if (name.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Product name is required.");
            }

            if (name.Length > NameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Product name cannot be longer than {NameMaxLength} characters.");
            }

            if (description is { Length: > DescriptionMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Description cannot be longer than {DescriptionMaxLength} characters.");
            }

            if (categoryId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a category.");
            }

            if (costPrice < 0)
            {
                throw new DomainException(ErrorKind.Validation, "Cost price must be zero or more.");
            }

            if (!ValidationLimits.HasAtMostDecimalPlaces(costPrice, 2))
            {
                throw new DomainException(ErrorKind.Validation, "Use at most 2 decimal places.");
            }

            if (sellingPrice < 0)
            {
                throw new DomainException(ErrorKind.Validation, "Selling price must be zero or more.");
            }

            if (!ValidationLimits.HasAtMostDecimalPlaces(sellingPrice, 2))
            {
                throw new DomainException(ErrorKind.Validation, "Use at most 2 decimal places.");
            }

            if (reorderLevel < 0 || reorderLevel > MaxReorderLevel)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Reorder level must be between 0 and {MaxReorderLevel:N0}.");
            }

            SKU = sku;
            Barcode = barcode;
            Name = name;
            CategoryID = categoryId;
            Description = description;
            CostPrice = costPrice;
            SellingPrice = sellingPrice;
            ReorderLevel = reorderLevel;
        }
    }
}
