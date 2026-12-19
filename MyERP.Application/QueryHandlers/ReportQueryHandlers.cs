using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Reports;
using MyERP.Application.ReadModels.Reports;

namespace MyERP.Application.QueryHandlers;

public sealed class ReportQueryHandlers(IReportQueryRepository reports)
    : IQueryHandler<GetSalesReportQuery, SalesReportReadModel>,
      IQueryHandler<GetInventoryReportQuery, InventoryReportReadModel>,
      IQueryHandler<GetStockListQuery, List<StockExportRowReadModel>>,
      IQueryHandler<GetPipelineReportQuery, PipelineReportReadModel>,
      IQueryHandler<GetOpportunityListQuery, List<OpportunityExportRowReadModel>>,
      IQueryHandler<GetCustomersReportQuery, CustomersReportReadModel>
{
    public Task<SalesReportReadModel> Handle(
        GetSalesReportQuery query,
        CancellationToken cancellationToken)
        => reports.GetSalesReportAsync(query.Period, cancellationToken);

    public Task<InventoryReportReadModel> Handle(
        GetInventoryReportQuery query,
        CancellationToken cancellationToken)
        => reports.GetInventoryReportAsync(cancellationToken);

    public Task<List<StockExportRowReadModel>> Handle(
        GetStockListQuery query,
        CancellationToken cancellationToken)
        => reports.GetStockListAsync(cancellationToken);

    public Task<PipelineReportReadModel> Handle(
        GetPipelineReportQuery query,
        CancellationToken cancellationToken)
        => reports.GetPipelineReportAsync(query.Period, cancellationToken);

    public Task<List<OpportunityExportRowReadModel>> Handle(
        GetOpportunityListQuery query,
        CancellationToken cancellationToken)
        => reports.GetOpportunityListAsync(cancellationToken);

    public Task<CustomersReportReadModel> Handle(
        GetCustomersReportQuery query,
        CancellationToken cancellationToken)
        => reports.GetCustomersReportAsync(query.Period, query.Top, cancellationToken);
}
