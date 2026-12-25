using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Payments;
using MyERP.Application.ReadModels.Payments;
using MyERP.Application.Validation;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>Read side of Payments across every sale.</summary>
    public class PaymentQueryRepository : IPaymentQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public PaymentQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IReadOnlyList<PaymentListItemReadModel>> GetAllAsync(
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            fromDate = QueryGuard.SaneDate(fromDate);
            toDate = QueryGuard.SaneDate(toDate);

            var query = applicationDbContext.Payments
                .AsNoTracking();

            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;
                query = query.Where(payment => payment.PaidAt >= start);
            }

            if (toDate.HasValue)
            {
                var exclusiveEnd = toDate.Value.Date.AddDays(1);
                query = query.Where(payment => payment.PaidAt < exclusiveEnd);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(payment =>
                    payment.Sale.InvoiceNumber.Contains(term) ||
                    (payment.ReferenceNumber != null && payment.ReferenceNumber.Contains(term)));
            }

            return await query
                .OrderByDescending(payment => payment.PaidAt)
                .Take(200)
                .Select(payment => new PaymentListItemReadModel
                {
                    PaymentID = payment.PaymentID,
                    SaleID = payment.SaleID,
                    InvoiceNumber = payment.Sale.InvoiceNumber,
                    MethodName = payment.PaymentMethod.Name,
                    Amount = payment.Amount,
                    ReferenceNumber = payment.ReferenceNumber,
                    PaidAt = payment.PaidAt
                })
                .ToListAsync(cancellationToken);
        }
    }
}

