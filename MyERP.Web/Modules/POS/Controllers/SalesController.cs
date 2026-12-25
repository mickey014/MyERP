using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Queries.Sales;
using MyERP.Application.Validation;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.POS.ViewModels.Sales;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>Thin HTTP adapter for sales history and the void action.</summary>
    [Authorize(Policy = AppPolicies.PosEnter)]
    [Route("/POS/Sales")]
    public class SalesController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken cancellationToken)
        {
            fromDate = QueryGuard.SaneDate(fromDate);
            toDate = QueryGuard.SaneDate(toDate);

            var sales = await sender.Send(
                new GetSalesQuery(search, fromDate, toDate),
                cancellationToken);

            return View(sales.ToIndexViewModel(search, fromDate, toDate));
        }

        [HttpGet("Details/{id:long}")]
        public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
        {
            var sale = await sender.Send(
                new GetSaleDetailQuery(id),
                cancellationToken);

            if (sale is null)
            {
                return NotFound();
            }

            return View(sale.ToDetailsViewModel());
        }

        [HttpPost("Void/{id:long}")]
        [Authorize(Policy = AppPolicies.PosManage)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Void(long id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new VoidSaleCommand(id, User.GetUserId()),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            this.SetFlashMessage(result, "Sale voided and its stock restored.");
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
