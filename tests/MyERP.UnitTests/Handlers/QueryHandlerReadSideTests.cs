using NSubstitute;
using MyERP.Application.QueryHandlers;
using MyERP.Application.Queries.Categories;
using MyERP.Application.Queries.Customers;
using MyERP.Application.Queries.Dashboard;
using MyERP.Application.Queries.Inventory;
using MyERP.Application.Queries.Payments;
using MyERP.Application.Queries.Products;
using MyERP.Application.ReadModels.Categories;
using MyERP.Application.ReadModels.Customers;
using MyERP.Application.ReadModels.Dashboard;
using MyERP.Application.ReadModels.Inventory;
using MyERP.Application.ReadModels.Payments;
using MyERP.Application.ReadModels.Products;

namespace MyERP.UnitTests.Handlers;

public class CategoryQueryHandlersTests
{
    [Fact]
    public async Task GetAll_ReturnsRepositoryRows()
    {
        var queries = Substitute.For<ICategoryQueryRepository>();
        var row = new CategoryReadModel { CategoryID = 1, Name = "Food" };
        queries.GetAllAsync(true, Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new CategoryQueryHandlers(queries);

        var result = await handlers.Handle(new GetCategoriesQuery(true), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }

    [Fact]
    public async Task GetById_DelegatesAndReturnsNullWhenMissing()
    {
        var queries = Substitute.For<ICategoryQueryRepository>();
        var row = new CategoryReadModel { CategoryID = 2, Name = "Drinks" };
        queries.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(row);
        queries.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns((CategoryReadModel?)null);
        var handlers = new CategoryQueryHandlers(queries);

        Assert.Same(row, await handlers.Handle(new GetCategoryByIdQuery(2), default));
        Assert.Null(await handlers.Handle(new GetCategoryByIdQuery(3), default));
    }
}

public class ProductQueryHandlersTests
{
    [Fact]
    public async Task GetAll_ForwardsFiltersAndReturnsRows()
    {
        var queries = Substitute.For<IProductQueryRepository>();
        var row = new ProductReadModel { ProductID = 1, Name = "Tea" };
        queries.GetAllAsync("tea", 2, true, Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new ProductQueryHandlers(queries);

        var result = await handlers.Handle(new GetProductsQuery("tea", 2, true), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }

    [Fact]
    public async Task GetById_Delegates()
    {
        var queries = Substitute.For<IProductQueryRepository>();
        var row = new ProductReadModel { ProductID = 1, Name = "Tea" };
        queries.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(row);
        var handlers = new ProductQueryHandlers(queries);

        Assert.Same(row, await handlers.Handle(new GetProductByIdQuery(1), default));
    }
}

public class InventoryQueryHandlersTests
{
    [Fact]
    public async Task GetAll_ForwardsSearchAndReturnsRows()
    {
        var queries = Substitute.For<IInventoryQueryRepository>();
        var row = new InventoryReadModel { ProductID = 1, QuantityOnHand = 4 };
        queries.GetAllAsync("tea", Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new InventoryQueryHandlers(queries);

        var result = await handlers.Handle(new GetInventoryQuery("tea"), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }

    [Fact]
    public async Task GetByProductId_Delegates()
    {
        var queries = Substitute.For<IInventoryQueryRepository>();
        var row = new InventoryReadModel { ProductID = 1, QuantityOnHand = 4 };
        queries.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(row);
        var handlers = new InventoryQueryHandlers(queries);

        Assert.Same(row, await handlers.Handle(new GetInventoryByProductIdQuery(1), default));
    }
}

public class CustomerQueryHandlersTests
{
    [Fact]
    public async Task GetAll_ForwardsSearchAndReturnsRows()
    {
        var queries = Substitute.For<ICustomerQueryRepository>();
        var row = new CustomerReadModel { CustomerID = 1, FirstName = "Maria" };
        queries.GetAllAsync("mar", false, Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new CustomerQueryHandlers(queries);

        var result = await handlers.Handle(new GetCustomersQuery("mar", false), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }

    [Fact]
    public async Task GetById_DelegatesAndReturnsNullWhenMissing()
    {
        var queries = Substitute.For<ICustomerQueryRepository>();
        var row = new CustomerReadModel { CustomerID = 2, FirstName = "Juan" };
        queries.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(row);
        queries.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns((CustomerReadModel?)null);
        var handlers = new CustomerQueryHandlers(queries);

        Assert.Same(row, await handlers.Handle(new GetCustomerByIdQuery(2), default));
        Assert.Null(await handlers.Handle(new GetCustomerByIdQuery(3), default));
    }

    [Fact]
    public async Task GetProfile_DelegatesAndReturnsNullWhenMissing()
    {
        var queries = Substitute.For<ICustomerQueryRepository>();
        var row = new CustomerProfileReadModel { CustomerID = 4, TotalPurchases = 120m };
        queries.GetProfileAsync(4, Arg.Any<CancellationToken>()).Returns(row);
        queries.GetProfileAsync(5, Arg.Any<CancellationToken>())
            .Returns((CustomerProfileReadModel?)null);
        var handlers = new CustomerQueryHandlers(queries);

        var profile = await handlers.Handle(new GetCustomerProfileQuery(4), default);
        Assert.Same(row, profile);
        Assert.Equal(120m, profile!.TotalPurchases);

        Assert.Null(await handlers.Handle(new GetCustomerProfileQuery(5), default));
    }
}

public class CrmDashboardQueryHandlersTests
{
    [Fact]
    public async Task Handle_DelegatesToRepository()
    {
        var queries = Substitute.For<ICrmDashboardQueryRepository>();
        var row = new CrmDashboardReadModel { TotalCustomers = 12, NewCustomersLast30Days = 3 };
        queries.GetAsync(Arg.Any<CancellationToken>()).Returns(row);
        var handlers = new CrmDashboardQueryHandlers(queries);

        var result = await handlers.Handle(new GetCrmDashboardQuery(), default);

        Assert.Same(row, result);
        Assert.Equal(12, result.TotalCustomers);
        Assert.Equal(3, result.NewCustomersLast30Days);
    }
}

public class PosDashboardQueryHandlersTests
{
    [Fact]
    public async Task Handle_DelegatesToRepository()
    {
        var queries = Substitute.For<IPosDashboardQueryRepository>();
        var row = new PosDashboardReadModel { TodaySalesTotal = 150m, TodayTransactionCount = 3 };
        queries.GetAsync(Arg.Any<CancellationToken>()).Returns(row);
        var handlers = new PosDashboardQueryHandlers(queries);

        var result = await handlers.Handle(new GetPosDashboardQuery(), default);

        Assert.Same(row, result);
        Assert.Equal(150m, result.TodaySalesTotal);
    }
}

public class PaymentQueryHandlersTests
{
    [Fact]
    public async Task Handle_ForwardsFiltersAndReturnsRows()
    {
        var queries = Substitute.For<IPaymentQueryRepository>();
        var from = new DateTime(2026, 1, 1);
        var to = new DateTime(2026, 2, 1);
        var row = new PaymentListItemReadModel { PaymentID = 1, Amount = 50m };
        queries.GetAllAsync("INV", from, to, Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new PaymentQueryHandlers(queries);

        var result = await handlers.Handle(new GetPaymentsQuery("INV", from, to), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }
}
