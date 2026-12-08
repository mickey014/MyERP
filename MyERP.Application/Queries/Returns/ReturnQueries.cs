using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Returns;

namespace MyERP.Application.Queries.Returns
{
    public sealed record GetReturnsQuery(int Take = 20)
        : IQuery<IReadOnlyList<ReturnListItemReadModel>>;

    public sealed record GetSaleForReturnQuery(long SaleId)
        : IQuery<ReturnFormReadModel?>;

    /// <summary>Resolves an invoice number typed on the Returns page to a sale id.</summary>
    public sealed record FindSaleIdByInvoiceQuery(string InvoiceNumber)
        : IQuery<long?>;

    /// <summary>Reads back the refund just written, by the return's idempotency key.</summary>
    public sealed record GetReturnByKeyQuery(Guid IdempotencyKey)
        : IQuery<ReturnRefundReadModel?>;
}
