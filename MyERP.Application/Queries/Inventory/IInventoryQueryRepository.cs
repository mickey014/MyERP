using MyERP.Application.ReadModels.Inventory;

namespace MyERP.Application.Queries.Inventory
{
    public interface IInventoryQueryRepository
    {
        Task<IEnumerable<InventoryReadModel>> GetAllAsync(
            string? search = null,
            CancellationToken cancellationToken = default);

        /// <summary>Returns null when the product does not exist.</summary>
        Task<InventoryReadModel?> GetByProductIdAsync(
            int productId,
            CancellationToken cancellationToken = default);
    }
}
