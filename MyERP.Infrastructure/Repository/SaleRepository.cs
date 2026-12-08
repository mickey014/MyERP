using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Sales. Reads for screens go through
    /// <see cref="SaleQueryRepository"/>.
    /// </summary>
    public class SaleRepository :
        GenericRepository<Sale>,
        ISaleRepository
    {
        public SaleRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public async Task<Sale?> GetWithItemsAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            // Products (and their stock rows) are tracked too: voiding a sale
            // and processing a return both restore stock through them.
            return await applicationDbContext.Sales
                .Include(sale => sale.Customer)
                .Include(sale => sale.SaleItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.Inventory)
                .FirstOrDefaultAsync(sale => sale.SaleID == saleId, cancellationToken);
        }

        public async Task<Sale?> GetWithDetailsAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Sales
                .AsSplitQuery()
                .Include(sale => sale.Customer)
                .Include(sale => sale.SaleItems)
                    .ThenInclude(item => item.Product)
                .Include(sale => sale.Payments)
                    .ThenInclude(payment => payment.PaymentMethod)
                .FirstOrDefaultAsync(sale => sale.SaleID == saleId, cancellationToken);
        }
    }
}
