using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    public interface ISaleReturnRepository : IGenericRepository<SaleReturn>
    {
        /// <summary>
        /// SaleItemID -> quantity already returned against it, for every line on
        /// the given sale. Used to enforce "can't return more than was sold".
        /// </summary>
        Task<IReadOnlyDictionary<long, decimal>> GetReturnedQuantitiesAsync(
            long saleId,
            CancellationToken cancellationToken = default);

        /// <summary>True when any return has been processed against the sale.</summary>
        Task<bool> HasReturnsAsync(
            long saleId,
            CancellationToken cancellationToken = default);
    }
}
