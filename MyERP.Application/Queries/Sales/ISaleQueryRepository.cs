using MyERP.Application.ReadModels.Sales;

namespace MyERP.Application.Queries.Sales
{
    public interface ISaleQueryRepository
    {
        Task<IReadOnlyList<SaleListItemReadModel>> GetAllAsync(
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default);

        Task<SaleDetailReadModel?> GetDetailAsync(
            long saleId,
            CancellationToken cancellationToken = default);

        Task<SaleReceiptReadModel?> GetReceiptByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default);

        Task<long?> FindIdByInvoiceAsync(
            string invoiceNumber,
            CancellationToken cancellationToken = default);
    }
}
