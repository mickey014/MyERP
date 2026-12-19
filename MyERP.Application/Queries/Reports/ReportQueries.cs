using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.Application.Queries.Reports;

public sealed record GetSalesReportQuery(ReportPeriod Period) : IQuery<SalesReportReadModel>;

public sealed record GetInventoryReportQuery : IQuery<InventoryReportReadModel>;

public sealed record GetStockListQuery : IQuery<List<StockExportRowReadModel>>;

public sealed record GetPipelineReportQuery(ReportPeriod Period) : IQuery<PipelineReportReadModel>;

public sealed record GetOpportunityListQuery : IQuery<List<OpportunityExportRowReadModel>>;

public sealed record GetCustomersReportQuery(ReportPeriod Period, int Top)
    : IQuery<CustomersReportReadModel>;
