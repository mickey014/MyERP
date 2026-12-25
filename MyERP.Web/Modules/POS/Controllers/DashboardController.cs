using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Queries.Dashboard;
using MyERP.Web.Modules.POS.ViewModels.Dashboard;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>POS module entry point at /POS, backed by real data.</summary>
    [Authorize(Policy = AppPolicies.PosEnter)]
    [Route("/POS")]
    public class DashboardController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var dashboard = await sender.Send(
                new GetPosDashboardQuery(),
                cancellationToken);

            return View(dashboard.ToViewModel());
        }
    }
}
