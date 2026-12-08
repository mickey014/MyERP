using MyERP.Application.ReadModels.Payments;

namespace MyERP.Web.Modules.POS.ViewModels.Payments
{
    public static class PaymentViewModelMappings
    {
        public static PaymentIndexViewModel ToIndexViewModel(
            this IEnumerable<PaymentListItemReadModel> payments,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null) => new()
        {
            Search = search,
            FromDate = fromDate,
            ToDate = toDate,
            Items = payments
                .Select(payment => new PaymentListItemViewModel
                {
                    PaymentID = payment.PaymentID,
                    SaleID = payment.SaleID,
                    InvoiceNumber = payment.InvoiceNumber,
                    MethodName = payment.MethodName,
                    Amount = payment.Amount,
                    ReferenceNumber = payment.ReferenceNumber,
                    PaidAt = payment.PaidAt
                })
                .ToList()
        };
    }
}
