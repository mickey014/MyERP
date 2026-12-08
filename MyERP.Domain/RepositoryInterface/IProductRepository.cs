using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        /// <summary>
        /// True when another product already uses this SKU (optionally ignoring
        /// one product, so a product can be saved under its own SKU).
        /// </summary>
        Task<bool> ExistsBySkuAsync(
            string sku,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// True when another product already uses this barcode (optionally
        /// ignoring one product).
        /// </summary>
        Task<bool> ExistsByBarcodeAsync(
            string barcode,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default);
    }
}
