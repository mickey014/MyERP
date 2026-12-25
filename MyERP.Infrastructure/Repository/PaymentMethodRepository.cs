using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    public class PaymentMethodRepository : GenericRepository<PaymentMethod>, IPaymentMethodRepository
    {
        public PaymentMethodRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public async Task<bool> AreAllActiveAsync(
            IEnumerable<int> paymentMethodIds,
            CancellationToken cancellationToken = default)
        {
            var ids = paymentMethodIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return true;
            }

            var activeCount = await applicationDbContext.PaymentMethods
                .AsNoTracking()
                .CountAsync(method => method.IsActive && ids.Contains(method.PaymentMethodID), cancellationToken);

            return activeCount == ids.Count;
        }
    }
}
