using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Dtos.Sales;
using MyERP.Application.Queries.Returns;
using MyERP.Domain.Enums;
using MyERP.Web.Modules.POS.ViewModels.Returns;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>Thin HTTP adapter for invoice lookup and processing returns.</summary>
    [Authorize(Policy = AppPolicies.PosManage)]
    [Route("/POS/Returns")]
    public class ReturnsController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(string? notFound, CancellationToken cancellationToken)
        {
            var recent = await sender.Send(
                new GetReturnsQuery(),
                cancellationToken);

            var notFoundMessage = string.IsNullOrEmpty(notFound)
                ? null
                : $"No sale found with invoice number \"{notFound}\".";

            return View(recent.ToIndexViewModel(notFoundMessage));
        }

        [HttpPost("Lookup")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lookup(string? invoiceNumber, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(invoiceNumber))
            {
                return RedirectToAction(nameof(Index));
            }

            var saleId = await sender.Send(
                new FindSaleIdByInvoiceQuery(invoiceNumber),
                cancellationToken);

            if (saleId is null)
            {
                return RedirectToAction(nameof(Index), new { notFound = invoiceNumber.Trim() });
            }

            return RedirectToAction(nameof(Process), new { saleId = saleId.Value });
        }

        [HttpGet("Process/{saleId:long}")]
        public async Task<IActionResult> Process(long saleId, CancellationToken cancellationToken)
        {
            var sale = await sender.Send(
                new GetSaleForReturnQuery(saleId),
                cancellationToken);

            if (sale is null)
            {
                return NotFound();
            }

            return View(sale.ToProcessViewModel(Guid.NewGuid()));
        }

        [HttpPost("Process/{saleId:long}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(
            long saleId,
            ReturnProcessViewModel form,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                var quantityError = ModelState
                    .Where(entry => entry.Key.EndsWith(".QuantityToReturn", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(entry => entry.Value?.Errors ?? [])
                    .Select(error => error.ErrorMessage)
                    .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

                TempData["Error"] = quantityError
                    ?? "That reason is too long — keep it under 500 characters.";
                return RedirectToAction(nameof(Process), new { saleId });
            }

            var request = new ProcessReturnRequestDto
            {
                SaleID = saleId,
                Reason = form.Reason,
                Items = form.Items
                    .Where(item => item.QuantityToReturn > 0)
                    .Select(item => new ReturnLineItemDto
                    {
                        SaleItemID = item.SaleItemID,
                        Quantity = item.QuantityToReturn
                    })
                    .ToList(),
                IdempotencyKey = form.IdempotencyKey == Guid.Empty
                    ? Guid.NewGuid()
                    : form.IdempotencyKey
            };

            var result = await sender.Send(
                new ProcessReturnCommand(request, User.GetUserId()),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Process), new { saleId });
            }

            var refund = await sender.Send(
                new GetReturnByKeyQuery(request.IdempotencyKey),
                cancellationToken);

            TempData["Success"] = refund is null
                ? "Return processed."
                : $"Return processed — \u20b1{refund.TotalRefundAmount:N2} refunded.";

            return RedirectToAction(nameof(Index));
        }
    }
}
