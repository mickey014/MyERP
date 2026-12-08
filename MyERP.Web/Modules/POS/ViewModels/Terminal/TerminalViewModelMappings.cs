using MyERP.Application.ReadModels.Terminal;

namespace MyERP.Web.Modules.POS.ViewModels.Terminal
{
    public static class TerminalViewModelMappings
    {
        public static TerminalPageViewModel ToViewModel(this TerminalReadModel terminal) => new()
        {
            Products = terminal.Products
                .Select(product => new TerminalProductViewModel
                {
                    ProductID = product.ProductID,
                    SKU = product.SKU,
                    Barcode = product.Barcode,
                    Name = product.Name,
                    SellingPrice = product.SellingPrice,
                    QuantityOnHand = product.QuantityOnHand,
                    CategoryID = product.CategoryID
                })
                .ToList(),
            Categories = terminal.Categories
                .Select(category => new TerminalCategoryViewModel
                {
                    CategoryID = category.CategoryID,
                    Name = category.Name
                })
                .ToList(),
            PaymentMethods = terminal.PaymentMethods
                .Select(method => new TerminalPaymentMethodViewModel
                {
                    PaymentMethodID = method.PaymentMethodID,
                    Name = method.Name
                })
                .ToList(),
            Customers = terminal.Customers
                .Select(customer => new TerminalCustomerViewModel
                {
                    CustomerID = customer.CustomerID,
                    DisplayName = customer.DisplayName
                })
                .ToList()
        };
    }
}
