using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Sales;
using MyERP.Application.ReadModels.Sales;

namespace MyERP.Application.QueryHandlers
{
    /// <summary>Every Sales query in one class. Read side: read models only.</summary>
    public sealed class SaleQueryHandlers(ISaleQueryRepository queries)
        : IQueryHandler<GetSalesQuery, IReadOnlyList<SaleListItemReadModel>>,
          IQueryHandler<GetSaleDetailQuery, SaleDetailReadModel?>,
          IQueryHandler<GetSaleReceiptByKeyQuery, SaleReceiptReadModel?>,
          IQueryHandler<FindSaleIdByInvoiceQuery, long?>
    {
        public Task<IReadOnlyList<SaleListItemReadModel>> Handle(
            GetSalesQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetAllAsync(
                query.Search,
                query.FromDate,
                query.ToDate,
                cancellationToken);
        }

        public Task<SaleDetailReadModel?> Handle(
            GetSaleDetailQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetDetailAsync(query.SaleId, cancellationToken);
        }

        public Task<SaleReceiptReadModel?> Handle(
            GetSaleReceiptByKeyQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetReceiptByKeyAsync(query.IdempotencyKey, cancellationToken);
        }

        public Task<long?> Handle(
            FindSaleIdByInvoiceQuery query,
            CancellationToken cancellationToken)
        {
            return queries.FindIdByInvoiceAsync(query.InvoiceNumber, cancellationToken);
        }
    }
}
