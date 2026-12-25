using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Inventory;
using MyERP.Application.Dtos.Inventory;
using MyERP.Application.Queries.Inventory;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.POS.ViewModels.Inventory;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for stock levels and adjustments.
    /// </summary>
    [Authorize(Policy = AppPolicies.PosManage)]
    [Route("/POS/Inventory")]
    public class InventoryController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            CancellationToken cancellationToken)
        {
            var rows = await sender.Send(
                new GetInventoryQuery(search),
                cancellationToken);

            return View(rows.ToIndexViewModel(search));
        }

        [HttpGet("Adjust/{productId:int}")]
        public async Task<IActionResult> Adjust(int productId, CancellationToken cancellationToken)
        {
            var inventory = await sender.Send(
                new GetInventoryByProductIdQuery(productId),
                cancellationToken);

            if (inventory is null)
            {
                return NotFound();
            }

            return View(inventory.ToFormViewModel(Guid.NewGuid()));
        }

        [HttpPost("Adjust/{productId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Adjust(
            int productId,
            StockAdjustmentRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(idempotencyKey));

            var formKey = idempotencyKey == Guid.Empty ? Guid.NewGuid() : idempotencyKey;

            if (!ModelState.IsValid)
            {
                return await ShowFormAsync(productId, request, formKey, cancellationToken);
            }

            var result = await sender.Send(
                new AdjustStockCommand(
                    productId,
                    request.Mode,
                    request.Quantity,
                    request.Remarks,
                    idempotencyKey,
                    User.GetUserId()),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);
                return await ShowFormAsync(productId, request, formKey, cancellationToken);
            }

            TempData["Success"] = "Stock was updated.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> ShowFormAsync(
            int productId,
            StockAdjustmentRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            var inventory = await sender.Send(
                new GetInventoryByProductIdQuery(productId),
                cancellationToken);

            if (inventory is null)
            {
                return NotFound();
            }

            return View("Adjust", inventory.ToFormViewModel(idempotencyKey, request));
        }
    }
}
