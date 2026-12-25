using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Commands.Security;
using MyERP.Application.Queries.Security;
using MyERP.Domain.Enums;
using MyERP.Web.Configuration;
using MyERP.Web.Extensions;
using MyERP.Web.Modules.Admin.ViewModels;

namespace MyERP.Web.Modules.Admin.Controllers;

[Authorize(Policy = AppPolicies.AdminOnly)]
[Route("/Admin/Users")]
public class UsersController(ISender sender) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var currentId = User.GetUserId();
        var users = await sender.Send(new GetAdminUsersQuery(), cancellationToken);

        var model = users
            .Select(user => user.ToListItemViewModel(currentId))
            .ToList();

        return View("~/Modules/Admin/Views/Users/Index.cshtml", model);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        var form = new UserFormViewModel { IdempotencyKey = Guid.NewGuid() };
        form.PopulateRoles();
        return View("~/Modules/Admin/Views/Users/Create.cshtml", form);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel form, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(form.Password))
        {
            ModelState.AddModelError(nameof(form.Password), "Set a starting password.");
        }

        // Showing the form again keeps the SAME key (a failed attempt never
        // uses it up), unless the page came without a usable one.
        var formKey = form.IdempotencyKey == Guid.Empty ? Guid.NewGuid() : form.IdempotencyKey;

        if (ModelState.IsValid)
        {
            var result = await sender.Send(
                new CreateUserCommand(form.ToCreateRequest(), formKey),
                cancellationToken);

            if (result.Succeeded)
            {
                TempData["Success"] = $"{form.FullName} can now sign in as {form.Role}.";
                return RedirectToAction(nameof(Index));
            }

            this.AddResultError(result.Kind, result.Error);
        }

        form.IdempotencyKey = formKey;
        form.PopulateRoles();
        return View("~/Modules/Admin/Views/Users/Create.cshtml", form);
    }

    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var user = await sender.Send(new GetAdminUserQuery(id), cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View("~/Modules/Admin/Views/Users/Edit.cshtml", user.ToEditFormViewModel());
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserFormViewModel form, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await sender.Send(
                new UpdateUserCommand(id, form.ToUpdateRequest(), User.GetUserId()),
                cancellationToken);

            if (result.Kind == ErrorKind.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = $"{form.FullName} was updated.";
                return RedirectToAction(nameof(Index));
            }

            this.AddResultError(result.Kind, result.Error);
        }

        // The route decides which user is edited; keep the stored email shown read-only.
        var existing = await sender.Send(new GetAdminUserQuery(id), cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        form.Id = id;
        form.Email = existing.Email;
        form.PopulateRoles();
        return View("~/Modules/Admin/Views/Users/Edit.cshtml", form);
    }

    [HttpPost("Deactivate/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SetUserActiveCommand(id, Active: false, ActorId: User.GetUserId()),
            cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "User deactivated. They can no longer sign in."
            : result.Error ?? "The request could not be completed.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Activate/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(string id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SetUserActiveCommand(id, Active: true, ActorId: User.GetUserId()),
            cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "User reactivated."
            : result.Error ?? "The request could not be completed.";

        return RedirectToAction(nameof(Index));
    }
}
