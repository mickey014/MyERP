using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Opportunities;
using MyERP.Application.Dtos.Opportunities;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.Opportunities;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.CRM.ViewModels.Opportunities;

namespace MyERP.Web.Modules.CRM.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for the CRM opportunity pipeline. Reads send a query
    /// and show a view model; writes bind a request DTO, send it inside a
    /// command, and turn the outcome into a view, redirect or 404.
    /// </summary>
    [Authorize(Policy = AppPolicies.CrmFull)]
    [Route("/CRM/Opportunities")]
    public class OpportunitiesController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            bool mine = false,
            CancellationToken cancellationToken = default)
        {
            var board = await sender.Send(
                new GetOpportunityBoardQuery(search, mine, User.GetUserId()),
                cancellationToken);

            return View(board.ToBoardViewModel(search));
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(
            int? customerId,
            CancellationToken cancellationToken)
        {
            // A fresh key per page view: this page may create one deal, however often it is submitted.
            var form = new OpportunityFormViewModel
            {
                IdempotencyKey = Guid.NewGuid(),

                // New work starts with whoever creates it; change it on the form.
                AssignedTo = User.GetUserId()
            };

            var options = await sender.Send(
                new GetOpportunityFormOptionsQuery(customerId),
                cancellationToken);

            // Creating from a customer's profile pre-selects them; new deals
            // start at the first stage ("New").
            form.CustomerId = customerId;
            form.OpportunityStageId = options.Stages.FirstOrDefault()?.Id;
            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));

            return View(form);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var opportunity = await sender.Send(
                new GetOpportunityByIdQuery(id),
                cancellationToken);

            if (opportunity is null)
            {
                return NotFound();
            }

            var form = opportunity.ToFormViewModel();
            var options = await sender.Send(
                new GetOpportunityFormOptionsQuery(opportunity.CustomerID),
                cancellationToken);

            form.ApplyOptions(options);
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
            OpportunityRequestDto request,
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
                new CreateOpportunityCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);

                var failedForm = request.ToFormViewModel(idempotencyKey: formKey);
                await RepopulateOptionsAsync(failedForm, cancellationToken);
                return View(failedForm);
            }

            TempData["Success"] = $"Opportunity \"{request.Name.Trim()}\" was added.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            OpportunityRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which deal is changed, never the form body.
            if (!ModelState.IsValid)
            {
                var invalidForm = request.ToFormViewModel(id);
                await RepopulateOptionsAsync(invalidForm, cancellationToken);
                return View(invalidForm);
            }

            var result = await sender.Send(
                new UpdateOpportunityCommand(id, request),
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

            TempData["Success"] = $"Opportunity \"{request.Name.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Moves a deal to another stage from its card on the board.</summary>
        [HttpPost("MoveStage/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveStage(
            int id,
            int stageId,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new MoveOpportunityStageCommand(id, stageId),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            this.SetFlashMessage(result, "Opportunity stage updated.");
            return RedirectToAction(nameof(Index));
        }

        private async Task RepopulateOptionsAsync(
            OpportunityFormViewModel form,
            CancellationToken cancellationToken)
        {
            var options = await sender.Send(
                new GetOpportunityFormOptionsQuery(form.CustomerId),
                cancellationToken);

            form.ApplyOptions(options);
            form.ApplyAssigneeOptions(await sender.Send(
                new GetAssigneeOptionsQuery(form.AssignedTo),
                cancellationToken));
        }
    }
}
