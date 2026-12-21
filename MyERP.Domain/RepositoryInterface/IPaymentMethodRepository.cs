using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>Read-side helper for the payment methods a sale may use.</summary>
    public interface IPaymentMethodRepository : IGenericRepository<PaymentMethod>
    {
        /// <summary>True when every supplied method id exists and is active.</summary>
        Task<bool> AreAllActiveAsync(
            IEnumerable<int> paymentMethodIds,
            CancellationToken cancellationToken = default);
    }
}
