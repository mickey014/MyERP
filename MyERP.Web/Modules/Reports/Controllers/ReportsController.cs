using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Abstractions.Reports;
using MyERP.Application.Queries.Reports;
using MyERP.Domain.ValueObjects;
using MyERP.Web.Configuration;
using MyERP.Web.Modules.Reports.ViewModels;

namespace MyERP.Web.Modules.Reports.Controllers;

[Authorize(Policy = AppPolicies.ReportsAccess)]
[Route("/Reports")]
public class ReportsController(ISender sender, IReportExportService exports) : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }

    // ---- Sales ---------------------------------------------------------------------

    [HttpGet("Sales")]
    public async Task<IActionResult> Sales(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var period = ReportPeriod.Normalize(fromDate, toDate, Domain.Common.BusinessTime.Today);
        var report = await sender.Send(new GetSalesReportQuery(period), cancellationToken);
        return View(report.ToViewModel());
    }

    [HttpGet("Sales/Export")]
    public async Task<IActionResult> SalesExport(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var period = ReportPeriod.Normalize(fromDate, toDate, Domain.Common.BusinessTime.Today);
        var file = await exports.ExportSalesAsync(period, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---- Inventory -----------------------------------------------------------------

    [HttpGet("Inventory")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken = default)
    {
        var report = await sender.Send(new GetInventoryReportQuery(), cancellationToken);
        return View(report.ToViewModel());
    }

    [HttpGet("Inventory/Export")]
    public async Task<IActionResult> InventoryExport(CancellationToken cancellationToken = default)
    {
        var file = await exports.ExportInventoryAsync(cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---- Pipeline ------------------------------------------------------------------

    [HttpGet("Pipeline")]
    public async Task<IActionResult> Pipeline(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var period = ReportPeriod.Normalize(fromDate, toDate, Domain.Common.BusinessTime.Today);
        var report = await sender.Send(new GetPipelineReportQuery(period), cancellationToken);
        return View(report.ToViewModel());
    }

    [HttpGet("Pipeline/Export")]
    public async Task<IActionResult> PipelineExport(CancellationToken cancellationToken = default)
    {
        var file = await exports.ExportPipelineAsync(cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---- Customers -----------------------------------------------------------------

    [HttpGet("Customers")]
    public async Task<IActionResult> Customers(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var period = ReportPeriod.Normalize(fromDate, toDate, Domain.Common.BusinessTime.Today);
        var report = await sender.Send(new GetCustomersReportQuery(period, Top: 15), cancellationToken);
        return View(report.ToViewModel());
    }

    [HttpGet("Customers/Export")]
    public async Task<IActionResult> CustomersExport(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var period = ReportPeriod.Normalize(fromDate, toDate, Domain.Common.BusinessTime.Today);
        var file = await exports.ExportCustomersAsync(period, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
