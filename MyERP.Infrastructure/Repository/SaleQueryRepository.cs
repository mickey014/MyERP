using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Sales;
using MyERP.Application.ReadModels.Sales;
using MyERP.Application.Validation;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>Read side of Sales. Rows are projected straight into read models.</summary>
    public class SaleQueryRepository : ISaleQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public SaleQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IReadOnlyList<SaleListItemReadModel>> GetAllAsync(
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            fromDate = QueryGuard.SaneDate(fromDate);
            toDate = QueryGuard.SaneDate(toDate);

            var query = applicationDbContext.Sales
                .AsNoTracking();

            if (fromDate.HasValue)
            {
                var start = Domain.Common.BusinessTime.ToUtc(fromDate.Value.Date);
                query = query.Where(sale => sale.SaleDate >= start);
            }

            if (toDate.HasValue)
            {
                var exclusiveEnd = Domain.Common.BusinessTime.ToUtc(toDate.Value.Date.AddDays(1));
                query = query.Where(sale => sale.SaleDate < exclusiveEnd);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(sale =>
                    sale.InvoiceNumber.Contains(term) ||
                    (sale.Customer != null &&
                        (sale.Customer.FirstName.Contains(term) ||
                         sale.Customer.LastName.Contains(term))));
            }

            // Capped rather than paged — same simplification as the scaffold;
            // revisit once sales volume makes 200 rows too few.
            return await query
                .OrderByDescending(sale => sale.SaleDate)
                .Take(200)
                .Select(sale => new SaleListItemReadModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    SaleDate = sale.SaleDate,
                    CustomerName = sale.Customer == null
                        ? null
                        : sale.Customer.FirstName + " " + sale.Customer.LastName,
                    TotalAmount = sale.TotalAmount,
                    Status = sale.Status
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<SaleDetailReadModel?> GetDetailAsync(
            long saleId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Sales
                .AsNoTracking()
                .AsSplitQuery()
                .Where(sale => sale.SaleID == saleId)
                .Select(sale => new SaleDetailReadModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    SaleDate = sale.SaleDate,
                    CustomerName = sale.Customer == null
                        ? null
                        : sale.Customer.FirstName + " " + sale.Customer.LastName,
                    Status = sale.Status,
                    IsVoided = sale.Status == MyERP.Domain.Enums.SaleStatus.Voided,
                    HasReturns = sale.SaleReturns.Any(),
                    SubTotal = sale.SubTotal,
                    DiscountAmount = sale.DiscountAmount,
                    TaxAmount = sale.TaxAmount,
                    TotalAmount = sale.TotalAmount,
                    Items = sale.SaleItems
                        .Select(item => new SaleDetailLineReadModel
                        {
                            ProductName = item.Product.Name,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            LineTotal = item.LineTotal
                        })
                        .ToList(),
                    Payments = sale.Payments
                        .Select(payment => new SaleDetailPaymentReadModel
                        {
                            MethodName = payment.PaymentMethod.Name,
                            Amount = payment.Amount,
                            ReferenceNumber = payment.ReferenceNumber,
                            PaidAt = payment.PaidAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<SaleReceiptReadModel?> GetReceiptByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Sales
                .AsNoTracking()
                .Where(sale => sale.IdempotencyKey == idempotencyKey)
                .Select(sale => new SaleReceiptReadModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    TotalAmount = sale.TotalAmount,
                    AmountTendered = sale.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m,
                    ChangeDue = (sale.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m) - sale.TotalAmount
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<long?> FindIdByInvoiceAsync(
            string invoiceNumber,
            CancellationToken cancellationToken = default)
        {
            var term = invoiceNumber.Trim();

            return await applicationDbContext.Sales
                .AsNoTracking()
                .Where(sale => sale.InvoiceNumber == term)
                .Select(sale => (long?)sale.SaleID)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}

