using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Categories;
using MyERP.Application.Dtos.Categories;
using MyERP.Application.Queries.Categories;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.POS.ViewModels.Categories;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>
    /// Thin HTTP adapter. Read actions send a query and show a view model;
    /// write actions bind a request DTO, send it inside a command, and turn the
    /// outcome into a view, redirect or 404. No business rules, no database access.
    /// </summary>
    [Authorize(Policy = AppPolicies.PosManage)]
    [Route("/POS/Categories")]
    public class CategoriesController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var categories = await sender.Send(
                new GetCategoriesQuery(IncludeInactive: true),
                cancellationToken);

            return View(categories.ToIndexViewModel());
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            // A fresh key per page view: this page may create one category, however often it is submitted.
            return View(new CategoryFormViewModel { IdempotencyKey = Guid.NewGuid() });
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var category = await sender.Send(
                new GetCategoryByIdQuery(id),
                cancellationToken);

            if (category is null)
            {
                return NotFound();
            }

            return View(category.ToFormViewModel());
        }

        // ---------------------------------------------------------------
        // Write actions (request DTO -> command)
        // ---------------------------------------------------------------

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CategoryRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            // A key that is not even a GUID leaves a binding error the form would not show;
            // treat it as "no key" so the user gets the clear message below instead.
            ModelState.Remove(nameof(idempotencyKey));

            // Showing the form again keeps the SAME key (a failed attempt never uses it up),
            // unless the page came without a usable one: then it gets a fresh one.
            var formKey = idempotencyKey == Guid.Empty ? Guid.NewGuid() : idempotencyKey;

            if (!ModelState.IsValid)
            {
                return View(request.ToFormViewModel(idempotencyKey: formKey));
            }

            var result = await sender.Send(new CreateCategoryCommand(request, idempotencyKey), cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error, nameof(CategoryRequestDto.Name));
                return View(request.ToFormViewModel(idempotencyKey: formKey));
            }

            TempData["Success"] = $"Category \"{request.Name.Trim()}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CategoryRequestDto request,
            CancellationToken cancellationToken)
        {
            // The route decides which category is changed, never the form body.
            if (!ModelState.IsValid)
            {
                return View(request.ToFormViewModel(id));
            }

            var result = await sender.Send(new UpdateCategoryCommand(id, request), cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error, nameof(CategoryRequestDto.Name));
                return View(request.ToFormViewModel(id));
            }

            TempData["Success"] = $"Category \"{request.Name.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Deactivate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new DeactivateCategoryCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Category deactivated.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Activate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new ActivateCategoryCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Category activated.");
            return RedirectToAction(nameof(Index));
        }
    }
}
