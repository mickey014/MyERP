using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Customers;
using MyERP.Application.Dtos.Customers;
using MyERP.Application.Queries.Customers;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.CRM.ViewModels.Customers;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for the shared customer list. Reads send a query and
    /// show a view model; writes bind a request DTO, send it inside a command,
    /// and turn the outcome into a view, redirect or 404.
    /// </summary>
    [Authorize(Policy = AppPolicies.CrmEnter)]
    [Route("/CRM/Customers")]
    public class CustomersController(ISender sender, IAuthorizationService authorization) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            CancellationToken cancellationToken)
        {
            var customers = await sender.Send(
                new GetCustomersQuery(search, IncludeInactive: true),
                cancellationToken);

            return View(customers.ToIndexViewModel(search));
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            // A fresh key per page view: this page may create one customer, however often it is submitted.
            return View(new CustomerFormViewModel { IdempotencyKey = Guid.NewGuid() });
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var customer = await sender.Send(
                new GetCustomerByIdQuery(id),
                cancellationToken);

            if (customer is null)
            {
                return NotFound();
            }

            return View(customer.ToFormViewModel());
        }

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var profile = await sender.Send(
                new GetCustomerProfileQuery(id),
                cancellationToken);

            if (profile is null)
            {
                return NotFound();
            }

            // A cashier can open a customer (CRM.Enter) but doesn't work the
            // pipeline (CRM.Full), so the profile hides those tabs. Sale links
            // are hidden unless the role can also enter POS.
            var showPipelineTabs = (await authorization.AuthorizeAsync(User, resource: null, policyName: AppPolicies.CrmFull)).Succeeded;
            var canViewSaleDetails = (await authorization.AuthorizeAsync(User, resource: null, policyName: AppPolicies.PosEnter)).Succeeded;

            // Every profile view gets a fresh key for its note form.
            return View(profile.ToProfileViewModel(Guid.NewGuid(), showPipelineTabs, canViewSaleDetails));
        }

        // ---------------------------------------------------------------
        // Write actions (request DTO -> command)
        // ---------------------------------------------------------------

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CustomerRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            // A key that is not even a GUID leaves a binding error the form would not show;
            // treat it as "no key" so the user gets the behavior's clear message instead.
            ModelState.Remove(nameof(idempotencyKey));

            // Showing the form again keeps the SAME key (a failed attempt never uses it up),
            // unless the page came without a usable one: then it gets a fresh one.
            var formKey = idempotencyKey == Guid.Empty ? Guid.NewGuid() : idempotencyKey;

            if (!ModelState.IsValid)
            {
                return View(request.ToFormViewModel(idempotencyKey: formKey));
            }

            var result = await sender.Send(
                new CreateCustomerCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);
                return View(request.ToFormViewModel(idempotencyKey: formKey));
            }

            TempData["Success"] =
                $"Customer \"{request.FirstName.Trim()} {request.LastName.Trim()}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CustomerRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which customer is changed, never the form body.
            if (!ModelState.IsValid)
            {
                return View(request.ToFormViewModel(id));
            }

            var result = await sender.Send(
                new UpdateCustomerCommand(id, request),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);
                return View(request.ToFormViewModel(id));
            }

            TempData["Success"] =
                $"Customer \"{request.FirstName.Trim()} {request.LastName.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Deactivate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new DeactivateCustomerCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Customer deactivated.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Activate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new ActivateCustomerCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Customer activated.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("AddNote/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNote(
            int id,
            AddCustomerNoteRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(idempotencyKey));

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Write something before saving a note.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await sender.Send(
                new AddCustomerNoteCommand(id, request, idempotencyKey, User.GetUserId()),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            this.SetFlashMessage(result, "Note added.");
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
