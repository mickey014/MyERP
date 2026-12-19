using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Queries.Auditing;
using MyERP.Web.Configuration;
using MyERP.Web.Modules.Admin.ViewModels;

namespace MyERP.Web.Modules.Admin.Controllers;

[Authorize(Policy = AppPolicies.AdminOnly)]
[Route("/Admin/AuditLog")]
public class AuditLogController(ISender sender) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? search,
        string? entityName,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new GetAuditLogPageQuery(search, entityName, fromDate, toDate, page),
            cancellationToken);

        var model = result.ToIndexViewModel(search, entityName, fromDate, toDate);
        return View("~/Modules/Admin/Views/AuditLog/Index.cshtml", model);
    }
}
