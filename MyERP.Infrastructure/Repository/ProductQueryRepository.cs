using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Products;
using MyERP.Application.ReadModels.Products;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Products. Rows are projected straight into read models,
    /// including the stock count from the companion Inventory row.
    /// </summary>
    public class ProductQueryRepository : IProductQueryRepository
    {
        private static readonly Expression<Func<Product, ProductReadModel>> ToReadModel =
            p => new ProductReadModel
            {
                ProductID = p.ProductID,
                SKU = p.SKU,
                Barcode = p.Barcode,
                Name = p.Name,
                CategoryID = p.CategoryID,
                CategoryName = p.Category.Name,
                Description = p.Description,
                CostPrice = p.CostPrice,
                SellingPrice = p.SellingPrice,
                ReorderLevel = p.ReorderLevel,
                QuantityOnHand = p.Inventory == null ? 0 : p.Inventory.QuantityOnHand,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            };

        private readonly ApplicationDbContext applicationDbContext;

        public ProductQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IEnumerable<ProductReadModel>> GetAllAsync(
            string? search = null,
            int? categoryId = null,
            bool includeInactive = false,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Products
                .AsNoTracking();

            if (!includeInactive)
            {
                query = query.Where(p => p.IsActive);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryID == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p =>
                    p.Name.Contains(term) ||
                    p.SKU.Contains(term) ||
                    (p.Barcode != null && p.Barcode.Contains(term)));
            }

            return await query
                .OrderBy(p => p.Name)
                .Select(ToReadModel)
                .ToListAsync(cancellationToken);
        }

        public async Task<ProductReadModel?> GetByIdAsync(
            int productId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Products
                .AsNoTracking()
                .Where(p => p.ProductID == productId)
                .Select(ToReadModel)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
