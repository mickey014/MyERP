---
name: MyERP Razor View Debugging
description: Use when Razor reports `The view 'X' was not found`, a module page renders without its layout or tag helpers, or a route returns 404 even though a controller action exists.
---

# MyERP Razor view debugging

MVC Areas are **not** used. Module controllers live under `MyERP.Web/Modules/<Module>/Controllers` and views under `MyERP.Web/Modules/<Module>/Views`.

## How a view is found

`MyERP.Infrastructure/Razor/ModuleViewLocationExpander.cs` computes the module, then injects:

```text
/Modules/{Module}/Views/{Controller}/{Action}.cshtml
/Modules/{Module}/Views/Shared/{Action}.cshtml
```

…then appends the default MVC locations as fallback.

Module name comes from:

1. `[Module("Name")]` on the controller, if present;
2. otherwise the namespace segment immediately after `Modules`.

`MyERP.Web.Modules.POS.Controllers.CategoriesController` → `POS` → `/Modules/POS/Views/Categories/Index.cshtml`.
`MyERP.Web.Modules.Module.Controllers.ModulesController` → module `Module` → `/Modules/Module/Views/Modules/Index.cshtml`.

## Fast triage

1. Copy the searched-locations list from the exception verbatim and compare each path with disk, including case (`POS`, not `Pos`).
2. Confirm the controller namespace contains the segment after `Modules`.
3. Confirm the file is under `Modules/<Module>/Views/...`, not root `Views/`.
4. Confirm the layout path in the module `_ViewStart.cshtml` resolves.

## Symptom → cause → fix

| Symptom (searchable text) | Cause | Fix |
|---|---|---|
| `InvalidOperationException: The view 'Index' was not found. The following locations were searched:` and the list lacks `/Modules/POS/...` | module not inferred: namespace does not contain a segment after `Modules`, or `[Module]` is misspelled | fix the namespace or add `[Module("POS")]` |
| The list *does* contain the module path but the file is missing | wrong folder (`View` vs `Views`), wrong controller folder, wrong file name/case | create the `.cshtml` at the listed path |
| Page renders raw HTML with no sidebar/CSS | module `_ViewStart.cshtml` missing, or `Layout` points at a non-existent file | POS → `~/Modules/POS/Views/Shared/_POSLayout.cshtml`, CRM → `~/Modules/CRM/Views/Shared/_CRMLayout.cshtml`, Module → `~/Views/Shared/_Layout.cshtml` |
| `asp-for`, `asp-action`, `asp-validation-for` render as literal attributes or throw | the module `_ViewImports.cshtml` is missing `@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers` | add it (all three module folders already have one) |
| `The name 'X' does not exist in the current context` inside a module view | module views do **not** inherit `Views/_ViewImports.cshtml`; only their own `_ViewImports.cshtml` applies | add `@using ...` to the module imports or to the view (e.g. `@using MyERP.Domain.Entities`) |
| 404 on `/POS/Categories` | it is an attribute-route match problem (`[Route("/POS/Categories")]`), not a view problem | check the route template and HTTP verb |

## View imports and starts

- Root `MyERP.Web/Views/_ViewImports.cshtml` → `@using MyERP.Web` + tag helpers. Applies only to views physically under root `Views/`.
- Module `Modules/<Module>/Views/_ViewImports.cshtml` applies to that module's views. `Modules/POS/Views/_ViewImports.cshtml` currently imports `MyERP.Web.Modules.Module.Controllers` and `MyERP.Web.Modules.Module.ViewModels` only.
- Consequence: module views must use fully-qualified `@model` and add any other `@using` themselves.
- `_ViewStart.cshtml` exists at `Views/`, `Modules/POS/Views/`, `Modules/CRM/Views/`, `Modules/Module/Views/`.

## Folder layout

```text
MyERP.Web/
  Views/                       root layout, shared partials, sidebar components
    Shared/_Layout.cshtml
    Shared/Error.cshtml        view exists, but no HomeController.Error action (see startup skill)
    Shared/Components/POSSidebar/Default.cshtml
    Shared/Components/CRMSidebar/Default.cshtml
  Modules/
    POS/Controllers | Views/{Controller} | Views/Shared/_POSLayout.cshtml
    CRM/Controllers | Views/{Controller} | Views/Shared/_CRMLayout.cshtml
    Module/Controllers | Views/Modules | Views/Shared
```

## Verify the fix

```powershell
dotnet run --project MyERP.Web
curl -k https://localhost:7025/POS/Categories
```

A correct 200 means a `.cshtml` was found; check the HTML for the layout markers (sidebar, CSS links) to confirm `_ViewStart` also worked.

## Don't

- Don't move module views to the root `Views/` folder.
- Don't introduce Areas — the expander and routes assume none.
- Don't duplicate the layout path in every view; `_ViewStart.cshtml` owns it.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
