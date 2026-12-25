using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.ValueObjects;

namespace MyERP.Application.Abstractions.Reports;

public interface IReportExportService
{
    Task<ReportExportFile> ExportSalesAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default);

    Task<ReportExportFile> ExportInventoryAsync(
        CancellationToken cancellationToken = default);

    Task<ReportExportFile> ExportPipelineAsync(
        CancellationToken cancellationToken = default);

    Task<ReportExportFile> ExportCustomersAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default);
}
