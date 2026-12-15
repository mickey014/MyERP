using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Queries.Dashboard;
using MyERP.Web.Modules.CRM.ViewModels.Dashboard;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>CRM module entry point at /CRM, backed by real data.</summary>
    [Authorize(Policy = AppPolicies.CrmEnter)]
    [Route("/CRM")]
    public class DashboardController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var dashboard = await sender.Send(
                new GetCrmDashboardQuery(),
                cancellationToken);

            return View(dashboard.ToViewModel());
        }
    }
}
