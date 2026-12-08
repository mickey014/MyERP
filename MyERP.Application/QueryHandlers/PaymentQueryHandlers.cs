using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Payments;
using MyERP.Application.ReadModels.Payments;

namespace MyERP.Application.QueryHandlers
{
    public sealed class PaymentQueryHandlers(IPaymentQueryRepository queries)
        : IQueryHandler<GetPaymentsQuery, IReadOnlyList<PaymentListItemReadModel>>
    {
        public Task<IReadOnlyList<PaymentListItemReadModel>> Handle(
            GetPaymentsQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetAllAsync(
                query.Search,
                query.FromDate,
                query.ToDate,
                cancellationToken);
        }
    }
}
