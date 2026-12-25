using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Returns;
using MyERP.Application.ReadModels.Returns;
using MyERP.Domain.Enums;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>Read side of Returns: the recent list, the form, and the refund read back by key.</summary>
    public class ReturnQueryRepository : IReturnQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public ReturnQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IReadOnlyList<ReturnListItemReadModel>> GetRecentAsync(
            int take = 20,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.SaleReturns
                .AsNoTracking()
                .OrderByDescending(saleReturn => saleReturn.ReturnDate)
                .Take(take)
                .Select(saleReturn => new ReturnListItemReadModel
                {
                    SaleReturnID = saleReturn.SaleReturnID,
                    InvoiceNumber = saleReturn.Sale.InvoiceNumber,
                    ReturnDate = saleReturn.ReturnDate,
                    TotalRefundAmount = saleReturn.TotalRefundAmount
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ReturnFormReadModel?> GetSaleForReturnAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Sales
                .AsNoTracking()
                .Where(sale => sale.SaleID == saleId)
                .Select(sale => new ReturnFormReadModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    CustomerName = sale.Customer == null
                        ? null
                        : sale.Customer.FirstName + " " + sale.Customer.LastName,
                    SaleDate = sale.SaleDate,
                    Items = sale.SaleItems
                        .Select(item => new ReturnFormLineReadModel
                        {
                            SaleItemID = item.SaleItemID,
                            ProductName = item.Product.Name,
                            QuantitySold = item.Quantity,
                            QuantityAlreadyReturned =
                                item.SaleReturnItems.Sum(returnItem => (decimal?)returnItem.Quantity) ?? 0m,
                            UnitPrice = item.UnitPrice
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<long?> FindSaleIdByInvoiceAsync(
            string invoiceNumber,
            CancellationToken cancellationToken = default)
        {
            var normalized = invoiceNumber.Trim();

            return await applicationDbContext.Sales
                .AsNoTracking()
                .Where(sale => sale.InvoiceNumber == normalized
                            && sale.Status != SaleStatus.Voided)
                .Select(sale => (long?)sale.SaleID)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<ReturnRefundReadModel?> GetRefundByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.SaleReturns
                .AsNoTracking()
                .Where(saleReturn => saleReturn.IdempotencyKey == idempotencyKey)
                .Select(saleReturn => new ReturnRefundReadModel
                {
                    SaleReturnID = saleReturn.SaleReturnID,
                    TotalRefundAmount = saleReturn.TotalRefundAmount
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
