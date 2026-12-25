using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Product rules that cannot be decided by one product alone.
    /// </summary>
    public class ProductDomainService(
        IProductRepository products,
        ICategoryRepository categories)
    {
        /// <summary>A product SKU must be unique.</summary>
        /// <param name="excludeProductId">The product being edited, so it can keep its own SKU.</param>
        /// <exception cref="DomainException">The SKU is already taken (<see cref="ErrorKind.Conflict"/>).</exception>
        public async Task EnsureSkuIsAvailableAsync(
            string sku,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default)
        {
            if (await products.ExistsBySkuAsync(sku, excludeProductId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Conflict,
                    $"Another product already uses the SKU \"{sku.Trim()}\".");
            }
        }

        /// <summary>A non-empty barcode must be unique.</summary>
        /// <param name="excludeProductId">The product being edited, so it can keep its own barcode.</param>
        /// <exception cref="DomainException">The barcode is already taken (<see cref="ErrorKind.Conflict"/>).</exception>
        public async Task EnsureBarcodeIsAvailableAsync(
            string? barcode,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(barcode))
            {
                return;
            }

            if (await products.ExistsByBarcodeAsync(barcode, excludeProductId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Conflict,
                    $"Another product already uses the barcode \"{barcode.Trim()}\".");
            }
        }

        /// <summary>A product must point at a category that exists.</summary>
        /// <exception cref="DomainException">The category does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureCategoryExistsAsync(
            int categoryId,
            CancellationToken cancellationToken = default)
        {
            var category = await categories.GetByIdAsync(categoryId);

            if (category is null)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected category does not exist.");
            }
        }
    }
}
