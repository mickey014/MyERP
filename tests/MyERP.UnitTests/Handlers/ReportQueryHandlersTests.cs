using NSubstitute;
using MyERP.Application.QueryHandlers;
using MyERP.Application.Queries.Reports;
using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.UnitTests.Handlers;

public class ReportQueryHandlersTests
{
    private static ReportPeriod Period() =>
        ReportPeriod.Normalize(new DateTime(2026, 1, 1), new DateTime(2026, 1, 31), new DateTime(2026, 1, 31));

    [Fact]
    public async Task Sales_ForwardsPeriodAndReturnsReport()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var period = Period();
        var report = new SalesReportReadModel { NetSales = 500m };
        repository.GetSalesReportAsync(period, Arg.Any<CancellationToken>()).Returns(report);
        var handlers = new ReportQueryHandlers(repository);
        using var source = new CancellationTokenSource();

        var result = await handlers.Handle(new GetSalesReportQuery(period), source.Token);

        Assert.Same(report, result);
        await repository.Received(1).GetSalesReportAsync(period, source.Token);
    }

    [Fact]
    public async Task Inventory_DelegatesAndReturnsReport()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var report = new InventoryReportReadModel { ProductCount = 8 };
        repository.GetInventoryReportAsync(Arg.Any<CancellationToken>()).Returns(report);
        var handlers = new ReportQueryHandlers(repository);

        var result = await handlers.Handle(new GetInventoryReportQuery(), default);

        Assert.Same(report, result);
    }

    [Fact]
    public async Task StockList_DelegatesAndReturnsRows()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var rows = new List<StockExportRowReadModel>
        {
            new() { SKU = "BEV-001", Name = "Bottled Water" }
        };
        repository.GetStockListAsync(Arg.Any<CancellationToken>()).Returns(rows);
        var handlers = new ReportQueryHandlers(repository);

        var result = await handlers.Handle(new GetStockListQuery(), default);

        Assert.Same(rows, result);
    }

    [Fact]
    public async Task Pipeline_ForwardsPeriodAndReturnsReport()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var period = Period();
        var report = new PipelineReportReadModel { OpenOpportunities = 4 };
        repository.GetPipelineReportAsync(period, Arg.Any<CancellationToken>()).Returns(report);
        var handlers = new ReportQueryHandlers(repository);

        var result = await handlers.Handle(new GetPipelineReportQuery(period), default);

        Assert.Same(report, result);
    }

    [Fact]
    public async Task OpportunityList_DelegatesAndReturnsRows()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var rows = new List<OpportunityExportRowReadModel>
        {
            new() { Name = "Deal", Customer = "Acme" }
        };
        repository.GetOpportunityListAsync(Arg.Any<CancellationToken>()).Returns(rows);
        var handlers = new ReportQueryHandlers(repository);

        var result = await handlers.Handle(new GetOpportunityListQuery(), default);

        Assert.Same(rows, result);
    }

    [Fact]
    public async Task Customers_ForwardsPeriodAndTop()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var period = Period();
        var report = new CustomersReportReadModel { NewCustomers = 2 };
        repository.GetCustomersReportAsync(period, 15, Arg.Any<CancellationToken>()).Returns(report);
        var handlers = new ReportQueryHandlers(repository);

        var result = await handlers.Handle(new GetCustomersReportQuery(period, 15), default);

        Assert.Same(report, result);
        await repository.Received(1).GetCustomersReportAsync(period, 15, Arg.Any<CancellationToken>());
    }
}
