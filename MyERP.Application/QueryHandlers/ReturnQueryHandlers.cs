using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Returns;
using MyERP.Application.ReadModels.Returns;

namespace MyERP.Application.QueryHandlers
{
    public sealed class ReturnQueryHandlers(IReturnQueryRepository queries)
        : IQueryHandler<GetReturnsQuery, IReadOnlyList<ReturnListItemReadModel>>,
          IQueryHandler<GetSaleForReturnQuery, ReturnFormReadModel?>,
          IQueryHandler<FindSaleIdByInvoiceQuery, long?>,
          IQueryHandler<GetReturnByKeyQuery, ReturnRefundReadModel?>
    {
        public Task<IReadOnlyList<ReturnListItemReadModel>> Handle(
            GetReturnsQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetRecentAsync(query.Take, cancellationToken);
        }

        public Task<ReturnFormReadModel?> Handle(
            GetSaleForReturnQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetSaleForReturnAsync(query.SaleId, cancellationToken);
        }

        public Task<long?> Handle(
            FindSaleIdByInvoiceQuery query,
            CancellationToken cancellationToken)
        {
            return queries.FindSaleIdByInvoiceAsync(query.InvoiceNumber, cancellationToken);
        }

        public Task<ReturnRefundReadModel?> Handle(
            GetReturnByKeyQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetRefundByKeyAsync(query.IdempotencyKey, cancellationToken);
        }
    }
}
