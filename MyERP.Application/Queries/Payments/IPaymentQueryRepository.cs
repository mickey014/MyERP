using MyERP.Application.ReadModels.Payments;

namespace MyERP.Application.Queries.Payments
{
    public interface IPaymentQueryRepository
    {
        Task<IReadOnlyList<PaymentListItemReadModel>> GetAllAsync(
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default);
    }
}
