using NSubstitute;
using MyERP.Application.QueryHandlers;
using MyERP.Application.Queries.Returns;
using MyERP.Application.Queries.Sales;
using MyERP.Application.Queries.Terminal;
using MyERP.Application.ReadModels.Returns;
using MyERP.Application.ReadModels.Sales;
using MyERP.Application.ReadModels.Terminal;

namespace MyERP.UnitTests.Handlers;

public class SaleQueryHandlersTests
{
    [Fact]
    public async Task GetAll_ForwardsFilters()
    {
        var queries = Substitute.For<ISaleQueryRepository>();
        var from = new DateTime(2026, 1, 1);
        var to = new DateTime(2026, 2, 1);
        var row = new SaleListItemReadModel { SaleID = 1, InvoiceNumber = "INV-1" };
        queries.GetAllAsync("INV", from, to, Arg.Any<CancellationToken>()).Returns([row]);
        var handlers = new SaleQueryHandlers(queries);

        var result = await handlers.Handle(new GetSalesQuery("INV", from, to), default);

        Assert.Single(result);
        Assert.Same(row, result[0]);
    }

    [Fact]
    public async Task Detail_Receipt_And_InvoiceLookup_Delegate()
    {
        var queries = Substitute.For<ISaleQueryRepository>();
        var detail = new SaleDetailReadModel { SaleID = 1 };
        var receipt = new SaleReceiptReadModel { SaleID = 1, TotalAmount = 10m };
        queries.GetDetailAsync(1, Arg.Any<CancellationToken>()).Returns(detail);
        queries.GetReceiptByKeyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(receipt);
        queries.FindIdByInvoiceAsync("INV-1", Arg.Any<CancellationToken>()).Returns(1L);
        var handlers = new SaleQueryHandlers(queries);
        var key = Guid.NewGuid();

        Assert.Same(detail, await handlers.Handle(new GetSaleDetailQuery(1), default));
        Assert.Same(receipt, await handlers.Handle(new GetSaleReceiptByKeyQuery(key), default));
        Assert.Equal(1L, await handlers.Handle(
            new MyERP.Application.Queries.Sales.FindSaleIdByInvoiceQuery("INV-1"), default));
    }
}

public class ReturnQueryHandlersTests
{
    [Fact]
    public async Task AllFourQueriesDelegate()
    {
        var queries = Substitute.For<IReturnQueryRepository>();
        var list = new[] { new ReturnListItemReadModel { SaleReturnID = 1 } };
        var form = new ReturnFormReadModel { SaleID = 1 };
        var refund = new ReturnRefundReadModel { SaleReturnID = 1, TotalRefundAmount = 5m };
        queries.GetRecentAsync(10, Arg.Any<CancellationToken>()).Returns(list);
        queries.GetSaleForReturnAsync(1, Arg.Any<CancellationToken>()).Returns(form);
        queries.FindSaleIdByInvoiceAsync("INV-1", Arg.Any<CancellationToken>()).Returns(1L);
        queries.GetRefundByKeyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(refund);
        var handlers = new ReturnQueryHandlers(queries);

        Assert.Same(list[0], (await handlers.Handle(new GetReturnsQuery(10), default))[0]);
        Assert.Same(form, await handlers.Handle(new GetSaleForReturnQuery(1), default));
        Assert.Equal(1L, await handlers.Handle(
            new MyERP.Application.Queries.Returns.FindSaleIdByInvoiceQuery("INV-1"), default));
        Assert.Same(refund, await handlers.Handle(new GetReturnByKeyQuery(Guid.NewGuid()), default));
    }
}

public class TerminalQueryHandlersTests
{
    [Fact]
    public async Task TerminalAndCustomerLookupDelegate()
    {
        var queries = Substitute.For<ITerminalQueryRepository>();
        var terminal = new TerminalReadModel
        {
            Products = [new TerminalProductReadModel { ProductID = 1, Name = "Tea" }]
        };
        var customer = new CustomerLookupReadModel { CustomerID = 7, DisplayName = "Jane Doe" };
        queries.GetAsync(Arg.Any<CancellationToken>()).Returns(terminal);
        queries.GetCustomerByKeyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(customer);
        var handlers = new TerminalQueryHandlers(queries);

        Assert.Same(terminal, await handlers.Handle(new GetTerminalQuery(), default));
        Assert.Same(customer, await handlers.Handle(new GetCustomerByKeyQuery(Guid.NewGuid()), default));
    }
}
