using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.FollowUps;
using MyERP.Application.Dtos.FollowUps;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.FollowUps;
using MyERP.Application.ReadModels.FollowUps;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.CRM.ViewModels.FollowUps;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for CRM follow-up reminders. Reads send a query and
    /// show a view model; writes bind a request DTO, send it inside a command,
    /// and turn the outcome into a view, redirect or 404.
    /// </summary>
    [Authorize(Policy = AppPolicies.CrmFull)]
    [Route("/CRM/FollowUps")]
    public class FollowUpsController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? status,
            string? search,
            bool mine = false,
            CancellationToken cancellationToken = default)
        {
            var followUps = await sender.Send(
                new GetFollowUpListQuery(status, search, mine, User.GetUserId()),
                cancellationToken);

            return View(followUps.ToListViewModel());
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(
            int? customerId,
            int? leadId,
            int? opportunityId,
            CancellationToken cancellationToken)
        {
            // A fresh key per page view: this page may schedule one follow-up, however often it is submitted.
            var form = new FollowUpFormViewModel
            {
                IdempotencyKey = Guid.NewGuid(),

                // Default to tomorrow, which is the usual "reach back out" reminder.
                DueDate = Domain.Common.BusinessTime.Today.AddDays(1),
                CustomerID = customerId is > 0 ? customerId : null,
                LeadID = leadId is > 0 ? leadId : null,
                OpportunityID = opportunityId is > 0 ? opportunityId : null,

                // New work starts with whoever schedules it; change it on the form.
                AssignedTo = User.GetUserId()
            };

            var options = await sender.Send(
                new GetFollowUpFormOptionsQuery(customerId, leadId, opportunityId),
                cancellationToken);

            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));

            return View(form);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var followUp = await sender.Send(
                new GetFollowUpByIdQuery(id),
                cancellationToken);

            if (followUp is null)
            {
                return NotFound();
            }

            var form = followUp.ToFormViewModel();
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
            FollowUpRequestDto request,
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
                await RepopulateLinkOptionsAsync(invalidForm, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new CreateFollowUpCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(idempotencyKey: formKey);
                await RepopulateLinkOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = "Follow-up scheduled.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            FollowUpRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which follow-up is changed, never the form body.
            var followUp = await sender.Send(
                new GetFollowUpByIdQuery(id),
                cancellationToken);

            if (followUp is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var invalidForm = ApplyStoredLinks(request.ToFormViewModel(id), followUp);
                await PopulateAssigneeOptionsAsync(invalidForm, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new UpdateFollowUpCommand(id, request),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = ApplyStoredLinks(request.ToFormViewModel(id), followUp);
                await PopulateAssigneeOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = "Follow-up updated.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Completes or reopens a follow-up from its row on the list.</summary>
        [HttpPost("SetCompleted/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCompleted(
            int id,
            bool completed,
            string? status,
            bool mine = false,
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            var result = await sender.Send(
                new SetFollowUpCompletedCommand(id, completed),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            this.SetFlashMessage(
                result,
                completed ? "Follow-up completed." : "Follow-up reopened.");

            return RedirectToAction(nameof(Index), new
            {
                status = NormalizeStatus(status),
                mine = mine ? "true" : null,
                search = string.IsNullOrWhiteSpace(search) ? null : search
            });
        }

        private static string NormalizeStatus(string? status) =>
            status?.ToLowerInvariant() switch
            {
                "overdue" => "overdue",
                "completed" => "completed",
                "all" => "all",
                _ => "pending"
            };

        private static FollowUpFormViewModel ApplyStoredLinks(
            FollowUpFormViewModel form,
            FollowUpReadModel followUp)
        {
            // Links cannot be changed from the Edit page, so show what is stored.
            form.CustomerID = followUp.CustomerID;
            form.CustomerName = followUp.CustomerName;
            form.LeadID = followUp.LeadID;
            form.LeadName = followUp.LeadName;
            form.OpportunityID = followUp.OpportunityID;
            form.OpportunityName = followUp.OpportunityName;

            return form;
        }

        private async Task RepopulateLinkOptionsAsync(
            FollowUpFormViewModel form,
            CancellationToken cancellationToken)
        {
            var options = await sender.Send(
                new GetFollowUpFormOptionsQuery(form.CustomerID, form.LeadID, form.OpportunityID),
                cancellationToken);

            form.ApplyOptions(options);
            await PopulateAssigneeOptionsAsync(form, cancellationToken);
        }

        private async Task PopulateAssigneeOptionsAsync(
            FollowUpFormViewModel form,
            CancellationToken cancellationToken)
        {
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));
        }
    }
}
