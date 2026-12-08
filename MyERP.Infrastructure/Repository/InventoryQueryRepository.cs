using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Inventory;
using MyERP.Application.ReadModels.Inventory;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Inventory. The query starts from Products and left-joins
    /// Inventory, so a product without a stock row still shows as zero instead
    /// of disappearing from the page.
    /// </summary>
    public class InventoryQueryRepository : IInventoryQueryRepository
    {
        private static readonly Expression<Func<Product, InventoryReadModel>> ToReadModel =
            p => new InventoryReadModel
            {
                ProductID = p.ProductID,
                SKU = p.SKU,
                Name = p.Name,
                CategoryName = p.Category.Name,
                QuantityOnHand = p.Inventory == null ? 0 : p.Inventory.QuantityOnHand,
                ReservedQuantity = p.Inventory == null ? 0 : p.Inventory.ReservedQuantity,
                ReorderLevel = p.ReorderLevel,
                UpdatedAt = p.Inventory == null ? (DateTime?)null : p.Inventory.UpdatedAt
            };

        private readonly ApplicationDbContext applicationDbContext;

        public InventoryQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IEnumerable<InventoryReadModel>> GetAllAsync(
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Products
                .AsNoTracking()
                .Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p =>
                    p.Name.Contains(term) ||
                    p.SKU.Contains(term));
            }

            return await query
                .OrderBy(p => p.Name)
                .Select(ToReadModel)
                .ToListAsync(cancellationToken);
        }

        public async Task<InventoryReadModel?> GetByProductIdAsync(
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
