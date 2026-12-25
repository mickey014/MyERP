using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Terminal;
using MyERP.Application.ReadModels.Terminal;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of the Terminal: everything the page needs in one round trip,
    /// projected straight into read models.
    /// </summary>
    public class TerminalQueryRepository : ITerminalQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public TerminalQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<TerminalReadModel> GetAsync(CancellationToken cancellationToken = default)
        {
            var products = await applicationDbContext.Products
                .AsNoTracking()
                .Where(product => product.IsActive)
                .OrderBy(product => product.Name)
                .Select(product => new TerminalProductReadModel
                {
                    ProductID = product.ProductID,
                    SKU = product.SKU,
                    Barcode = product.Barcode,
                    Name = product.Name,
                    SellingPrice = product.SellingPrice,
                    QuantityOnHand = product.Inventory == null ? 0 : product.Inventory.QuantityOnHand,
                    CategoryID = product.CategoryID
                })
                .ToListAsync(cancellationToken);

            var categories = await applicationDbContext.Categories
                .AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.Name)
                .Select(category => new TerminalCategoryReadModel
                {
                    CategoryID = category.CategoryID,
                    Name = category.Name
                })
                .ToListAsync(cancellationToken);

            var paymentMethods = await applicationDbContext.PaymentMethods
                .AsNoTracking()
                .Where(method => method.IsActive)
                .OrderBy(method => method.PaymentMethodID)
                .Select(method => new TerminalPaymentMethodReadModel
                {
                    PaymentMethodID = method.PaymentMethodID,
                    Name = method.Name
                })
                .ToListAsync(cancellationToken);

            var customers = await applicationDbContext.Customers
                .AsNoTracking()
                .Where(customer => customer.IsActive)
                .OrderBy(customer => customer.FirstName)
                .ThenBy(customer => customer.LastName)
                .Select(customer => new TerminalCustomerReadModel
                {
                    CustomerID = customer.CustomerID,
                    DisplayName = customer.CompanyName == null || customer.CompanyName == ""
                        ? customer.FirstName + " " + customer.LastName
                        : customer.FirstName + " " + customer.LastName + " (" + customer.CompanyName + ")"
                })
                .ToListAsync(cancellationToken);

            return new TerminalReadModel
            {
                Products = products,
                Categories = categories,
                PaymentMethods = paymentMethods,
                Customers = customers
            };
        }

        public async Task<CustomerLookupReadModel?> GetCustomerByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Customers
                .AsNoTracking()
                .Where(customer => customer.IdempotencyKey == idempotencyKey)
                .Select(customer => new CustomerLookupReadModel
                {
                    CustomerID = customer.CustomerID,
                    DisplayName = customer.CompanyName == null || customer.CompanyName == ""
                        ? customer.FirstName + " " + customer.LastName
                        : customer.FirstName + " " + customer.LastName + " (" + customer.CompanyName + ")"
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
