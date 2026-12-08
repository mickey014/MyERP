using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Products. Reads for screens go through
    /// <see cref="ProductQueryRepository"/>.
    /// </summary>
    public class ProductRepository :
        GenericRepository<Product>,
        IProductRepository
    {
        public ProductRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public async Task<bool> ExistsBySkuAsync(
            string sku,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default)
        {
            var normalized = sku.Trim().ToLower();

            var query = applicationDbContext.Products
                .AsNoTracking()
                .Where(p => p.SKU.ToLower() == normalized);

            if (excludeProductId.HasValue)
            {
                query = query.Where(p => p.ProductID != excludeProductId.Value);
            }

            return await query.AnyAsync(cancellationToken);
        }

        public async Task<bool> ExistsByBarcodeAsync(
            string barcode,
            int? excludeProductId = null,
            CancellationToken cancellationToken = default)
        {
            var normalized = barcode.Trim().ToLower();

            var query = applicationDbContext.Products
                .AsNoTracking()
                .Where(p => p.Barcode != null && p.Barcode.ToLower() == normalized);

            if (excludeProductId.HasValue)
            {
                query = query.Where(p => p.ProductID != excludeProductId.Value);
            }

            return await query.AnyAsync(cancellationToken);
        }
    }
}
