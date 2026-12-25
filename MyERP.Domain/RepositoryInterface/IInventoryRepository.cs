using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    public interface IInventoryRepository : IGenericRepository<Inventory>
    {
        /// <summary>Tracked stock row for a product, or null when it has none yet.</summary>
        Task<Inventory?> GetByProductIdAsync(
            int productId,
            CancellationToken cancellationToken = default);
    }
}
