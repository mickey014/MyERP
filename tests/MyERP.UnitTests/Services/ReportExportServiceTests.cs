using System.Globalization;
using System.Text;
using System.Text.Json;
using NSubstitute;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Queries.Reports;
using MyERP.Application.ReadModels.Reports;
using MyERP.Application.Services.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.UnitTests.Services;

public class ReportExportServiceTests
{
    private static string Body(byte[] bytes) => Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

    private static string AuditJson(object? value) =>
        value is null ? "null" : JsonSerializer.Serialize(value, value.GetType());

    private static string TodayStamp() =>
        MyERP.Domain.Common.BusinessTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Fact]
    public async Task ExportSales_WritesDailyRowsAndAuditsPeriod()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var audit = Substitute.For<IAuditTrail>();
        var period = ReportPeriod.Normalize(new DateTime(2026, 1, 1), new DateTime(2026, 1, 2), new DateTime(2026, 1, 2));
        var report = new SalesReportReadModel
        {
            From = period.From,
            To = period.To,
            Daily =
            {
                new DailySalesRowReadModel { Date = new DateTime(2026, 1, 1), Count = 2, Total = 1234.5m },
                new DailySalesRowReadModel { Date = new DateTime(2026, 1, 2), Count = 0, Total = 0m }
            }
        };
        repository.GetSalesReportAsync(period, Arg.Any<CancellationToken>()).Returns(report);
        var service = new ReportExportService(repository, audit);
        using var source = new CancellationTokenSource();

        var file = await service.ExportSalesAsync(period, source.Token);

        Assert.Equal("text/csv", file.ContentType);
        Assert.Equal("sales-2026-01-01_to_2026-01-02.csv", file.FileName);
        Assert.Equal(
            "Date,Transactions,Net sales\r\n" +
            "2026-01-01,2,1234.50\r\n" +
            "2026-01-02,0,0.00\r\n",
            Body(file.Content));
        await audit.Received(1).LogAsync(
            "Exported report",
            "Report",
            "Sales",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object?>(value => AuditJson(value) == "{\"From\":\"2026-01-01\",\"To\":\"2026-01-02\"}"),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            source.Token);
    }

    [Fact]
    public async Task ExportInventory_FormatsValuesProtectsCsvAndAuditsNullDates()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var audit = Substitute.For<IAuditTrail>();
        var rows = new List<StockExportRowReadModel>
        {
            new()
            {
                SKU = "=EVIL",
                Name = "Widget, \"Deluxe\"",
                Category = "Snacks",
                OnHand = 2,
                ReorderLevel = 5,
                CostPrice = 3.5m,
                SellingPrice = 7m
            }
        };
        repository.GetStockListAsync(Arg.Any<CancellationToken>()).Returns(rows);
        var service = new ReportExportService(repository, audit);

        var file = await service.ExportInventoryAsync();

        Assert.Equal("text/csv", file.ContentType);
        Assert.Equal($"stock-{TodayStamp()}.csv", file.FileName);
        Assert.Equal(
            "SKU,Product,Category,On hand,Reorder level,Cost price,Selling price,Cost value,Retail value\r\n" +
            "'=EVIL,\"Widget, \"\"Deluxe\"\"\",Snacks,2,5,3.50,7.00,7.00,14.00\r\n",
            Body(file.Content));
        await audit.Received(1).LogAsync(
            "Exported report",
            "Report",
            "Inventory",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object?>(value => AuditJson(value) == "{\"From\":null,\"To\":null}"),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExportPipeline_WritesOpportunitiesAndAuditsNullDates()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var audit = Substitute.For<IAuditTrail>();
        var rows = new List<OpportunityExportRowReadModel>
        {
            new()
            {
                Name = "=Deal",
                Customer = "Acme Trading",
                Stage = "Won",
                EstimatedValue = 1234.5m,
                ExpectedCloseDate = new DateTime(2026, 6, 30),
                CreatedAt = new DateTime(2026, 5, 1, 12, 30, 0)
            },
            new()
            {
                Name = "Open Deal",
                Customer = "Maria Santos",
                Stage = "New",
                EstimatedValue = 500m,
                ExpectedCloseDate = null,
                CreatedAt = new DateTime(2026, 5, 2, 8, 0, 0)
            }
        };
        repository.GetOpportunityListAsync(Arg.Any<CancellationToken>()).Returns(rows);
        var service = new ReportExportService(repository, audit);

        var file = await service.ExportPipelineAsync();

        Assert.Equal("text/csv", file.ContentType);
        Assert.Equal($"opportunities-{TodayStamp()}.csv", file.FileName);
        Assert.Equal(
            "Opportunity,Customer,Stage,Estimated value,Expected close,Created\r\n" +
            "'=Deal,Acme Trading,Won,1234.50,2026-06-30,2026-05-01\r\n" +
            "Open Deal,Maria Santos,New,500.00,,2026-05-02\r\n",
            Body(file.Content));
        await audit.Received(1).LogAsync(
            "Exported report",
            "Report",
            "Pipeline",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object?>(value => AuditJson(value) == "{\"From\":null,\"To\":null}"),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExportCustomers_RequestsFullListAndAuditsPeriod()
    {
        var repository = Substitute.For<IReportQueryRepository>();
        var audit = Substitute.For<IAuditTrail>();
        var period = ReportPeriod.Normalize(new DateTime(2026, 2, 1), new DateTime(2026, 2, 28), new DateTime(2026, 2, 28));
        var report = new CustomersReportReadModel
        {
            From = period.From,
            To = period.To,
            TopCustomers =
            {
                new TopCustomerRowReadModel
                {
                    CustomerID = 1,
                    Name = "+Evil, Inc.",
                    Orders = 3,
                    Total = 1234.5m,
                    LastPurchase = new DateTime(2026, 2, 27)
                }
            }
        };
        repository.GetCustomersReportAsync(period, int.MaxValue, Arg.Any<CancellationToken>()).Returns(report);
        var service = new ReportExportService(repository, audit);

        var file = await service.ExportCustomersAsync(period);

        Assert.Equal("text/csv", file.ContentType);
        Assert.Equal("customers-2026-02-01_to_2026-02-28.csv", file.FileName);
        Assert.Equal(
            "Customer,Orders,Total spent,Last purchase\r\n" +
            "\"'+Evil, Inc.\",3,1234.50,2026-02-27\r\n",
            Body(file.Content));
        await repository.Received(1).GetCustomersReportAsync(
            period, int.MaxValue, Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "Exported report",
            "Report",
            "Customers",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object?>(value => AuditJson(value) == "{\"From\":\"2026-02-01\",\"To\":\"2026-02-28\"}"),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            Arg.Any<CancellationToken>());
    }
}
