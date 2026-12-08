using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Sales;

namespace MyERP.Application.Queries.Sales
{
    public sealed record GetSalesQuery(
        string? Search = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null)
        : IQuery<IReadOnlyList<SaleListItemReadModel>>;

    public sealed record GetSaleDetailQuery(long SaleId)
        : IQuery<SaleDetailReadModel?>;

    /// <summary>Looks up the sale the Terminal just checked out, by the key it sent.</summary>
    public sealed record GetSaleReceiptByKeyQuery(Guid IdempotencyKey)
        : IQuery<SaleReceiptReadModel?>;

    /// <summary>Returns the sale id for an invoice number, or null when there is none.</summary>
    public sealed record FindSaleIdByInvoiceQuery(string InvoiceNumber)
        : IQuery<long?>;
}
