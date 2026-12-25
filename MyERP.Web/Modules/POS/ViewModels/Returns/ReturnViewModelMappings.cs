using MyERP.Application.ReadModels.Returns;

namespace MyERP.Web.Modules.POS.ViewModels.Returns
{
    public static class ReturnViewModelMappings
    {
        public static ReturnsIndexViewModel ToIndexViewModel(
            this IEnumerable<ReturnListItemReadModel> returns,
            string? notFoundMessage = null) => new()
        {
            NotFoundMessage = notFoundMessage,
            RecentReturns = returns
                .Select(saleReturn => new ReturnsRecentItemViewModel
                {
                    SaleReturnID = saleReturn.SaleReturnID,
                    InvoiceNumber = saleReturn.InvoiceNumber,
                    ReturnDate = saleReturn.ReturnDate,
                    TotalRefundAmount = saleReturn.TotalRefundAmount
                })
                .ToList()
        };

        public static ReturnProcessViewModel ToProcessViewModel(
            this ReturnFormReadModel sale,
            Guid idempotencyKey) => new()
        {
            SaleID = sale.SaleID,
            InvoiceNumber = sale.InvoiceNumber,
            CustomerName = sale.CustomerName,
            SaleDate = sale.SaleDate,
            IdempotencyKey = idempotencyKey,
            Items = sale.Items
                .Select(item => new ReturnProcessLineViewModel
                {
                    SaleItemID = item.SaleItemID,
                    ProductName = item.ProductName,
                    QuantitySold = item.QuantitySold,
                    QuantityAlreadyReturned = item.QuantityAlreadyReturned,
                    UnitPrice = item.UnitPrice
                })
                .ToList()
        };
    }
}
