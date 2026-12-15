using MediatR;
using MyERP.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Commands.Products;
using MyERP.Application.Dtos.Products;
using MyERP.Application.Queries.Categories;
using MyERP.Application.Queries.Products;
using MyERP.Application.ReadModels.Categories;
using MyERP.Domain.Enums;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.POS.ViewModels.Products;

namespace MyERP.Web.Modules.POS.Controllers
{
    /// <summary>
    /// Thin HTTP adapter for the product catalog. Reads send queries; writes
    /// bind a request DTO, send it inside a command, and map the outcome.
    /// </summary>
    [Authorize(Policy = AppPolicies.PosManage)]
    [Route("/POS/Products")]
    public class ProductsController(ISender sender) : Controller
    {
        // ---------------------------------------------------------------
        // Read actions (queries -> view models)
        // ---------------------------------------------------------------

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            CancellationToken cancellationToken)
        {
            var products = await sender.Send(
                new GetProductsQuery(search, categoryId, IncludeInactive: true),
                cancellationToken);

            var categories = await LoadCategoriesAsync(cancellationToken);

            return View(products.ToIndexViewModel(categories, search, categoryId));
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var categories = await LoadCategoriesAsync(cancellationToken);

            if (!categories.Any())
            {
                // Product.CategoryID is required, so there is nowhere to point
                // a new product until at least one category exists.
                TempData["Error"] = "Add a category first — every product needs one.";
                return RedirectToAction("Create", "Categories");
            }

            var form = new ProductFormViewModel
            {
                IdempotencyKey = Guid.NewGuid(),
                CategoryOptions = categories.ToCategoryOptions(selectedId: null)
            };

            return View(form);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var product = await sender.Send(
                new GetProductByIdQuery(id),
                cancellationToken);

            if (product is null)
            {
                return NotFound();
            }

            var form = product.ToFormViewModel();
            form.CategoryOptions = (await LoadCategoriesAsync(cancellationToken))
                .ToCategoryOptions(product.CategoryID);

            return View(form);
        }

        // ---------------------------------------------------------------
        // Write actions (request DTO -> command)
        // ---------------------------------------------------------------

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ProductRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(idempotencyKey));

            var formKey = idempotencyKey == Guid.Empty ? Guid.NewGuid() : idempotencyKey;

            if (!ModelState.IsValid)
            {
                return await ShowCreateFormAsync(request, formKey, cancellationToken);
            }

            var result = await sender.Send(
                new CreateProductCommand(request, idempotencyKey),
                cancellationToken);

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);
                return await ShowCreateFormAsync(request, formKey, cancellationToken);
            }

            TempData["Success"] = $"Product \"{request.Name.Trim()}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ProductRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return await ShowEditFormAsync(id, request, cancellationToken);
            }

            var result = await sender.Send(
                new UpdateProductCommand(id, request),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                this.AddResultError(result.Kind, result.Error);
                return await ShowEditFormAsync(id, request, cancellationToken);
            }

            TempData["Success"] = $"Product \"{request.Name.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Deactivate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new DeactivateProductCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Product deactivated.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Activate/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new ActivateProductCommand(id),
                cancellationToken);

            this.SetFlashMessage(result, "Product activated.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private async Task<IReadOnlyList<CategoryReadModel>> LoadCategoriesAsync(
            CancellationToken cancellationToken)
        {
            return await sender.Send(
                new GetCategoriesQuery(IncludeInactive: true),
                cancellationToken);
        }

        private async Task<IActionResult> ShowCreateFormAsync(
            ProductRequestDto request,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
        {
            var categories = await LoadCategoriesAsync(cancellationToken);
            var form = request.ToFormViewModel(idempotencyKey: idempotencyKey);
            form.CategoryOptions = categories.ToCategoryOptions(form.CategoryID);

            return View("Create", form);
        }

        private async Task<IActionResult> ShowEditFormAsync(
            int id,
            ProductRequestDto request,
            CancellationToken cancellationToken)
        {
            var categories = await LoadCategoriesAsync(cancellationToken);
            var form = request.ToFormViewModel(id);
            form.CategoryOptions = categories.ToCategoryOptions(form.CategoryID);

            return View("Edit", form);
        }
    }
}
