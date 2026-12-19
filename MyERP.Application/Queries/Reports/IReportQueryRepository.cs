using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.Application.Queries.Reports;

public interface IReportQueryRepository
{
    Task<SalesReportReadModel> GetSalesReportAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default);

    Task<InventoryReportReadModel> GetInventoryReportAsync(
        CancellationToken cancellationToken = default);

    Task<List<StockExportRowReadModel>> GetStockListAsync(
        CancellationToken cancellationToken = default);

    Task<PipelineReportReadModel> GetPipelineReportAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default);

    Task<List<OpportunityExportRowReadModel>> GetOpportunityListAsync(
        CancellationToken cancellationToken = default);

    Task<CustomersReportReadModel> GetCustomersReportAsync(
        ReportPeriod period,
        int top,
        CancellationToken cancellationToken = default);
}
