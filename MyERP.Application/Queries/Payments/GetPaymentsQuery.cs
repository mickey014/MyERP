using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Payments;

namespace MyERP.Application.Queries.Payments
{
    public sealed record GetPaymentsQuery(
        string? Search = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null)
        : IQuery<IReadOnlyList<PaymentListItemReadModel>>;
}
