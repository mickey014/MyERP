using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Dtos.Sales;
using MyERP.Application.Queries.Sales;
using MyERP.Application.Queries.Terminal;
using MyERP.Web.Modules.POS.ViewModels.Terminal;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for the checkout Terminal. Reads send queries; the two
    /// JSON endpoints bind a request DTO, send it inside an idempotent command,
    /// then read the saved row back by the key the browser sent.
    /// </summary>
    [Authorize(Policy = AppPolicies.PosEnter)]
    [Route("/POS/Terminal")]
    public class TerminalController(ISender sender) : Controller
    {
        [HttpGet("")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var terminal = await sender.Send(
                new GetTerminalQuery(),
                cancellationToken);

            return View(terminal.ToViewModel());
        }

        [HttpPost("Checkout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            [FromBody] CheckoutRequestDto? request,
            CancellationToken cancellationToken)
        {
            if (request is null)
            {
                return BadRequest(new { success = false, errorMessage = "No cart data received." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, errorMessage = "The cart could not be read. Refresh and try again." });
            }

            var result = await sender.Send(
                new CheckoutCommand(request, User.GetUserId()),
                cancellationToken);

            if (!result.Succeeded)
            {
                return Ok(new { success = false, errorMessage = result.Error });
            }

            // The command answered with success, but a replayed submit did not
            // create a second sale — read the original back by the same key.
            var receipt = await sender.Send(
                new GetSaleReceiptByKeyQuery(request.IdempotencyKey),
                cancellationToken);

            if (receipt is null)
            {
                return Ok(new
                {
                    success = false,
                    errorMessage = "The sale was saved but could not be read back. Check the Sales page."
                });
            }

            return Ok(new
            {
                success = true,
                saleId = receipt.SaleID,
                invoiceNumber = receipt.InvoiceNumber,
                totalAmount = receipt.TotalAmount,
                amountTendered = receipt.AmountTendered,
                changeDue = receipt.ChangeDue
            });
        }

        [HttpPost("QuickAddCustomer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickAddCustomer(
            [FromBody] QuickAddCustomerRequestDto? form,
            CancellationToken cancellationToken)
        {
            if (form is null)
            {
                return BadRequest(new { success = false, errorMessage = "First and last name are required." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, errorMessage = "First and last name are required." });
            }

            var result = await sender.Send(
                new QuickAddCustomerCommand(form),
                cancellationToken);

            if (!result.Succeeded)
            {
                return Ok(new { success = false, errorMessage = result.Error });
            }

            var customer = await sender.Send(
                new GetCustomerByKeyQuery(form.IdempotencyKey),
                cancellationToken);

            if (customer is null)
            {
                return Ok(new
                {
                    success = false,
                    errorMessage = "The customer was saved but could not be read back. Refresh and try again."
                });
            }

            return Ok(new
            {
                success = true,
                customerId = customer.CustomerID,
                displayName = customer.DisplayName
            });
        }
    }
}
