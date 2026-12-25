using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Inventory. Reads for screens go through
    /// <see cref="InventoryQueryRepository"/>.
    /// </summary>
    public class InventoryRepository :
        GenericRepository<Inventory>,
        IInventoryRepository
    {
        public InventoryRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public async Task<Inventory?> GetByProductIdAsync(
            int productId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Inventory
                .FirstOrDefaultAsync(i => i.ProductID == productId, cancellationToken);
        }
    }
}
