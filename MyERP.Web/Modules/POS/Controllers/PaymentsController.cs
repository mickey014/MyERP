using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Queries.Payments;
using MyERP.Web.Modules.POS.ViewModels.Payments;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>Thin HTTP adapter for the payment history.</summary>
    [Authorize(Policy = AppPolicies.PosManage)]
    [Route("/POS/Payments")]
    public class PaymentsController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken cancellationToken)
        {
            var payments = await sender.Send(
                new GetPaymentsQuery(search, fromDate, toDate),
                cancellationToken);

            return View(payments.ToIndexViewModel(search, fromDate, toDate));
        }
    }
}
