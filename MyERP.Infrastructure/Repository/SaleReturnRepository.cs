using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    public class SaleReturnRepository :
        GenericRepository<SaleReturn>,
        ISaleReturnRepository
    {
        public SaleReturnRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public async Task<IReadOnlyDictionary<long, decimal>> GetReturnedQuantitiesAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            var rows = await applicationDbContext.SaleReturnItems
                .AsNoTracking()
                .Where(item => item.SaleItem.SaleID == saleId)
                .GroupBy(item => item.SaleItemID)
                .Select(group => new
                {
                    SaleItemID = group.Key,
                    Total = group.Sum(item => item.Quantity)
                })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(row => row.SaleItemID, row => row.Total);
        }

        public async Task<bool> HasReturnsAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.SaleReturns
                .AsNoTracking()
                .AnyAsync(saleReturn => saleReturn.SaleID == saleId, cancellationToken);
        }
    }
}
