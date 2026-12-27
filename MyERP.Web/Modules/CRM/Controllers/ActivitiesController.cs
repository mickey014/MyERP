using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Activities;
using MyERP.Application.Dtos.Activities;
using MyERP.Application.Queries.Activities;
using MyERP.Application.Queries.Crm;
using MyERP.Application.ReadModels.Activities;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.CRM.ViewModels.Activities;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for CRM activities. Reads send a query and show a view
    /// model; writes bind a request DTO, send it inside a command, and turn the
    /// outcome into a view, redirect or 404.
    /// </summary>
    [Authorize(Policy = AppPolicies.CrmFull)]
    [Route("/CRM/Activities")]
    public class ActivitiesController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            int? typeId,
            string? status,
            bool mine = false,
            CancellationToken cancellationToken = default)
        {
            var activities = await sender.Send(
                new GetActivityListQuery(search, typeId, status, mine, User.GetUserId()),
                cancellationToken);

            return View(activities.ToListViewModel());
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(
            int? customerId,
            int? leadId,
            int? opportunityId,
            CancellationToken cancellationToken)
        {
            // A fresh key per page view: this page may log one activity, however often it is submitted.
            var form = new ActivityFormViewModel
            {
                IdempotencyKey = Guid.NewGuid(),

                // New work starts with whoever creates it; change it on the form.
                AssignedTo = User.GetUserId()
            };

            var options = await sender.Send(
                new GetActivityFormOptionsQuery(customerId, leadId, opportunityId),
                cancellationToken);

            // New activities start with the first type and the current minute;
            // opening the form from a record pre-selects that link.
            form.ActivityTypeId = options.Types.FirstOrDefault()?.Id;
            form.ActivityDate = TruncateToMinute(MyERP.Domain.Common.BusinessTime.Now);
            form.CustomerID = customerId is > 0 ? customerId : null;
            form.LeadID = leadId is > 0 ? leadId : null;
            form.OpportunityID = opportunityId is > 0 ? opportunityId : null;
            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));

            return View(form);
        }

        [HttpGet("Edit/{id:long}")]
        public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
        {
            var activity = await sender.Send(
                new GetActivityByIdQuery(id),
                cancellationToken);

            if (activity is null)
            {
                return NotFound();
            }

            var form = activity.ToFormViewModel();
            var options = await sender.Send(
                new GetActivityFormOptionsQuery(activity.CustomerID, activity.LeadID, activity.OpportunityID),
                cancellationToken);

            // What an activity is linked to is fixed once it is logged.
            form.ApplyTypeOptions(options);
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
            ActivityRequestDto request,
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
                new CreateActivityCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(idempotencyKey: formKey);
                await RepopulateOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = $"Activity \"{request.Subject.Trim()}\" was logged.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:long}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            long id,
            ActivityRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which activity is changed, never the form body.
            var activity = await sender.Send(
                new GetActivityByIdQuery(id),
                cancellationToken);

            if (activity is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var invalidForm = request.ToFormViewModel(id);
                await RepopulateEditOptionsAsync(invalidForm, activity, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new UpdateActivityCommand(id, request),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(id);
                await RepopulateEditOptionsAsync(failedForm, activity, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = $"Activity \"{request.Subject.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Marks an activity done or open from its row on the list.</summary>
        [HttpPost("SetCompleted/{id:long}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCompleted(
            long id,
            bool completed,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new SetActivityCompletedCommand(id, completed),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            this.SetFlashMessage(
                result,
                completed ? "Activity completed." : "Activity reopened.");

            return RedirectToAction(nameof(Index));
        }

        private static DateTime TruncateToMinute(DateTime value) =>
            new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);

        private async Task RepopulateOptionsAsync(
            ActivityFormViewModel form,
            CancellationToken cancellationToken)
        {
            var options = await sender.Send(
                new GetActivityFormOptionsQuery(form.CustomerID, form.LeadID, form.OpportunityID),
                cancellationToken);

            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));
        }

        private async Task RepopulateEditOptionsAsync(
            ActivityFormViewModel form,
            ActivityReadModel activity,
            CancellationToken cancellationToken)
        {
            // Links cannot be changed from the Edit page, so show what is stored.
            form.CustomerID = activity.CustomerID;
            form.CustomerName = activity.CustomerName;
            form.LeadID = activity.LeadID;
            form.LeadName = activity.LeadName;
            form.OpportunityID = activity.OpportunityID;
            form.OpportunityName = activity.OpportunityName;

            var options = await sender.Send(
                new GetActivityFormOptionsQuery(activity.CustomerID, activity.LeadID, activity.OpportunityID),
                cancellationToken);

            form.ApplyTypeOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));
        }
    }
}
