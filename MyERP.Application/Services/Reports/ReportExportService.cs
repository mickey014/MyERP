using System.Globalization;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Reports;
using MyERP.Application.Common;
using MyERP.Application.Queries.Reports;
using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.Application.Services.Reports;

/// <summary>
/// Builds report CSV downloads and records each export in the audit log.
/// Downloads leave the building and contain customer names and spending, so
/// every export is itself audited.
/// </summary>
public sealed class ReportExportService(
    IReportQueryRepository reports,
    IAuditTrail audit) : IReportExportService
{
    public async Task<ReportExportFile> ExportSalesAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default)
    {
        var report = await reports.GetSalesReportAsync(period, cancellationToken);

        var csv = new CsvBuilder().Row("Date", "Transactions", "Net sales");
        foreach (var day in report.Daily)
        {
            csv.Row(day.Date, day.Count, day.Total);
        }

        return await ToFileAsync(csv, "sales", period.From, period.To, "Sales", cancellationToken);
    }

    public async Task<ReportExportFile> ExportInventoryAsync(
        CancellationToken cancellationToken = default)
    {
        var stock = await reports.GetStockListAsync(cancellationToken);

        var csv = new CsvBuilder().Row(
            "SKU", "Product", "Category", "On hand", "Reorder level",
            "Cost price", "Selling price", "Cost value", "Retail value");

        foreach (var item in stock)
        {
            csv.Row(
                item.SKU,
                item.Name,
                item.Category,
                item.OnHand,
                item.ReorderLevel,
                item.CostPrice,
                item.SellingPrice,
                item.OnHand * item.CostPrice,
                item.OnHand * item.SellingPrice);
        }

        return await ToFileAsync(csv, "stock", null, null, "Inventory", cancellationToken);
    }

    public async Task<ReportExportFile> ExportPipelineAsync(
        CancellationToken cancellationToken = default)
    {
        var opportunities = await reports.GetOpportunityListAsync(cancellationToken);

        var csv = new CsvBuilder().Row(
            "Opportunity", "Customer", "Stage", "Estimated value", "Expected close", "Created");

        foreach (var opportunity in opportunities)
        {
            csv.Row(
                opportunity.Name,
                opportunity.Customer,
                opportunity.Stage,
                opportunity.EstimatedValue,
                opportunity.ExpectedCloseDate,
                opportunity.CreatedAt);
        }

        return await ToFileAsync(csv, "opportunities", null, null, "Pipeline", cancellationToken);
    }

    public async Task<ReportExportFile> ExportCustomersAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default)
    {
        var report = await reports.GetCustomersReportAsync(period, int.MaxValue, cancellationToken);

        var csv = new CsvBuilder().Row("Customer", "Orders", "Total spent", "Last purchase");
        foreach (var customer in report.TopCustomers)
        {
            csv.Row(customer.Name, customer.Orders, customer.Total, customer.LastPurchase);
        }

        return await ToFileAsync(csv, "customers", period.From, period.To, "Customers", cancellationToken);
    }

    private async Task<ReportExportFile> ToFileAsync(
        CsvBuilder csv,
        string name,
        DateTime? start,
        DateTime? end,
        string report,
        CancellationToken cancellationToken)
    {
        await audit.LogAsync(
            "Exported report",
            "Report",
            report,
            newValues: new
            {
                From = start?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                To = end?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            },
            cancellationToken: cancellationToken);

        var stamp = start.HasValue && end.HasValue
            ? start.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                + "_to_"
                + end.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : Domain.Common.BusinessTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return new ReportExportFile(
            csv.ToBytes(),
            "text/csv",
            name + "-" + stamp + ".csv");
    }
}
