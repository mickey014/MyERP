using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    public interface ISaleRepository : IGenericRepository<Sale>
    {
        /// <summary>Tracked sale with its line items and each line's product.</summary>
        Task<Sale?> GetWithItemsAsync(
            long saleId,
            CancellationToken cancellationToken = default);

        /// <summary>Tracked sale with customer, line items, products and payments.</summary>
        Task<Sale?> GetWithDetailsAsync(
            long saleId,
            CancellationToken cancellationToken = default);
    }
}
