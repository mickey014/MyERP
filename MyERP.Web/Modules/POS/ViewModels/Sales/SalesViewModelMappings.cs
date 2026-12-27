using MyERP.Application.ReadModels.Sales;

namespace MyERP.Web.Modules.POS.ViewModels.Sales
{
    public static class SalesViewModelMappings
    {
        public static SaleIndexViewModel ToIndexViewModel(
            this IEnumerable<SaleListItemReadModel> sales,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null) => new()
        {
            Search = search,
            FromDate = fromDate,
            ToDate = toDate,
            Items = sales
                .Select(sale => new SaleListItemViewModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    SaleDate = sale.SaleDate,
                    CustomerName = sale.CustomerName,
                    TotalAmount = sale.TotalAmount,
                    Status = sale.Status.ToString()
                })
                .ToList()
        };

        public static SaleDetailsViewModel ToDetailsViewModel(this SaleDetailReadModel sale) => new()
        {
            SaleID = sale.SaleID,
            InvoiceNumber = sale.InvoiceNumber,
            SaleDate = sale.SaleDate,
            CustomerName = sale.CustomerName,
            Status = sale.Status.ToString(),
            IsVoided = sale.IsVoided,
            HasReturns = sale.HasReturns,
            SubTotal = sale.SubTotal,
            DiscountAmount = sale.DiscountAmount,
            TaxAmount = sale.TaxAmount,
            TotalAmount = sale.TotalAmount,
            Items = sale.Items
                .Select(item => new SaleDetailLineViewModel
                {
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                })
                .ToList(),
            Payments = sale.Payments
                .Select(payment => new SaleDetailPaymentViewModel
                {
                    MethodName = payment.MethodName,
                    Amount = payment.Amount,
                    ReferenceNumber = payment.ReferenceNumber,
                    PaidAt = payment.PaidAt
                })
                .ToList()
        };
    }
}
