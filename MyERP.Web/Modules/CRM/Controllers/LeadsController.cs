using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Leads;
using MyERP.Application.Dtos.Leads;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.Customers;
using MyERP.Application.Queries.Leads;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.CRM.ViewModels.Leads;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for the CRM lead pipeline. Reads send a query and show
    /// a view model; writes bind a request DTO, send it inside a command, and
    /// turn the outcome into a view, redirect or 404.
    /// </summary>
    [Authorize(Policy = AppPolicies.CrmFull)]
    [Route("/CRM/Leads")]
    public class LeadsController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            int? statusId,
            bool mine = false,
            CancellationToken cancellationToken = default)
        {
            var leads = await sender.Send(
                new GetLeadsQuery(search, statusId, mine, User.GetUserId()),
                cancellationToken);

            return View(leads.ToIndexViewModel(search, statusId));
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(
            int? customerId,
            CancellationToken cancellationToken)
        {
            // A fresh key per page view: this page may create one lead, however often it is submitted.
            var form = new LeadFormViewModel
            {
                IdempotencyKey = Guid.NewGuid(),

                // New work starts with whoever creates it; change it on the form.
                AssignedTo = User.GetUserId()
            };

            // Creating a lead from a customer's profile pre-fills it from them.
            if (customerId.HasValue)
            {
                var customer = await sender.Send(
                    new GetCustomerByIdQuery(customerId.Value),
                    cancellationToken);

                if (customer is not null)
                {
                    form.CustomerId = customer.CustomerID;
                    form.LeadName = $"{customer.FirstName} {customer.LastName}".Trim();
                    form.Email = customer.Email;
                    form.Phone = customer.Phone;
                }
            }

            var options = await sender.Send(new GetLeadFormOptionsQuery(), cancellationToken);

            // New leads start at the first status in the pipeline ("New").
            form.LeadStatusId = options.Statuses.FirstOrDefault()?.Id;
            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));

            return View(form);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var lead = await sender.Send(new GetLeadByIdQuery(id), cancellationToken);

            if (lead is null)
            {
                return NotFound();
            }

            var form = lead.ToFormViewModel();
            form.ApplyOptions(await sender.Send(new GetLeadFormOptionsQuery(), cancellationToken));
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));

            return View(form);
        }

        // ---------------------------------------------------------------
        // Write actions (request DTO -> command)
        // ---------------------------------------------------------------

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            LeadRequestDto request,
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
                var invalidForm = request.ToFormViewModel(idempotencyKey: formKey);
                await RepopulateOptionsAsync(invalidForm, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new CreateLeadCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(idempotencyKey: formKey);
                await RepopulateOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = $"Lead \"{request.LeadName.Trim()}\" was added.";

            return request.CustomerId.HasValue
                ? RedirectToAction("Details", "Customers", new { id = request.CustomerId.Value })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            LeadRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which lead is changed, never the form body.
            if (!ModelState.IsValid)
            {
                var invalidForm = request.ToFormViewModel(id);
                await RepopulateOptionsAsync(invalidForm, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new UpdateLeadCommand(id, request),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(id);
                await RepopulateOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = $"Lead \"{request.LeadName.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Marks the lead converted and, when it was not linked to a customer
        /// yet, creates one from its details. The list passes a key per row.
        /// </summary>
        [HttpPost("Convert/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Convert(
            int id,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(idempotencyKey));

            var result = await sender.Send(
                new ConvertLeadCommand(id, idempotencyKey),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.SetFlashMessage(result, "Lead converted.");
                return RedirectToAction(nameof(Index));
            }

            // The command returns no data (so the idempotency behavior covers
            // it); read the lead back to find the customer it now points at.
            var lead = await sender.Send(new GetLeadByIdQuery(id), cancellationToken);

            TempData["Success"] = "Lead converted — it is now linked to a customer.";

            return lead?.CustomerID is int customerId
                ? RedirectToAction("Details", "Customers", new { id = customerId })
                : RedirectToAction(nameof(Index));
        }

        private async Task RepopulateOptionsAsync(
            LeadFormViewModel form,
            CancellationToken cancellationToken)
        {
            var options = await sender.Send(new GetLeadFormOptionsQuery(), cancellationToken);
            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));
        }
    }
}
