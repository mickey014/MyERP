using MyERP.Application.ReadModels.Returns;

namespace MyERP.Application.Queries.Returns
{
    public interface IReturnQueryRepository
    {
        Task<IReadOnlyList<ReturnListItemReadModel>> GetRecentAsync(
            int take = 20,
            CancellationToken cancellationToken = default);

        Task<ReturnFormReadModel?> GetSaleForReturnAsync(
            long saleId,
            CancellationToken cancellationToken = default);

        Task<long?> FindSaleIdByInvoiceAsync(
            string invoiceNumber,
            CancellationToken cancellationToken = default);

        Task<ReturnRefundReadModel?> GetRefundByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default);
    }
}
