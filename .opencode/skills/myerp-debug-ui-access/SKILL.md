---
name: MyERP UI Access Visibility Debugging
description: Use when a MyERP user can't see a module card, sidebar link, or navbar link they expected, sees links that fail with 403/AccessDenied when clicked, or a role gets redirected to login or the wrong error page.
---

# MyERP UI access and visibility debugging

Navigation visibility and authorization are **three separate layers** in MyERP. A missing link is almost always a policy name or role-matrix mismatch, while a clickable link that fails is a controller-policy mismatch. Check the layer before changing anything.

## The three gates

1. **Policy definitions** — `MyERP.Web/Configuration/AppPolicies.cs` holds the role matrix and is registered once in `DependencyInjection.AddPresentationLayer` via `services.AddAuthorization(AppPolicies.Register)`. Policy name constants live in `MyERP.Domain/Security/PolicyNames.cs`; role names in `MyERP.Domain/Security/AppRoles.cs`.
2. **UI filtering** —
   - `Views/Shared/_Navbar.cshtml` calls `IAuthorizationService.AuthorizeAsync` for `PosEnter`, `CrmEnter`, `ReportsAccess`, `AdminOnly` and hides the matching top-level links.
   - Sidebar view components (`ViewComponents/POSSidebarViewComponent.cs`, `CRMSidebarViewComponent.cs`, `ReportsSidebarViewComponent.cs`) load navigation metadata (`MyERP.Infrastructure/Configurations/POSNavigation.cs`, `CRMNavigation.cs`, `ReportsNavigation.cs`) and drop every item whose `item.Policy` fails authorization.
   - `/Modules` cards are filtered in `ModulesController.Index` from `MyERP.Infrastructure/Configurations/ModuleRegistry.cs` using each module's `RequiredPolicy`. Modules with `IsEnabled = false` (currently Inventory, Purchasing, Accounting, HR & Payroll) still appear only if permitted, with a disabled button and "Coming Soon" badge.
   - `_ModuleSidebar.cshtml` highlights the active item: exact match for roots `/POS`, `/CRM`, `/Reports`; `StartsWith` for all other URLs.
3. **Server enforcement** — each controller/action declares `[Authorize(Policy = AppPolicies.X)]` (for example `TerminalController` uses `PosEnter`; `UsersController`/`AuditLogController` use `AdminOnly`). A global `FallbackPolicy` requires an authenticated user, and `ModulesController` is `[Authorize]`. Cookie auth uses `LoginPath = "/Account/Login"` and `AccessDeniedPath = "/Account/AccessDenied"`.

## Role matrix (`AppPolicies`)

| Policy | Roles allowed | Typical surface |
|---|---|---|
| `POS.Enter` | Administrator, Manager, Cashier, Sales | POS dashboard, Terminal, Sales view |
| `POS.Manage` | Administrator, Manager | Products, Categories, Inventory, Payments, Returns, voiding |
| `CRM.Enter` | Administrator, Manager, Cashier, Sales, CRM User | CRM dashboard and Customers |
| `CRM.Full` | Administrator, Manager, Sales, CRM User | Leads, Opportunities, Activities, Follow-ups |
| `Reports.Access` | Administrator, Manager | Reports pages and exports |
| `Admin.Only` | Administrator | Users and Audit log |

Role strings are exact `AppRoles` values — note `"CRM User"` contains a space.

## Fast triage

1. Identify the signed-in user's role and the exact route/link. Sign out and back in after a role change (the security stamp/claims refresh).
2. Locate the UI element's gate: HTTP 200 HTML for `/Modules`, `/POS`, `/CRM`, `/Reports` — look for the card/link in the rendered HTML.
3. Compare the gating policy name (in nav metadata / `RequiredPolicy`) against `PolicyNames` constants and `AppPolicies.Register`.
4. Check the controller/action's `[Authorize(Policy = ...)]`; if the link shows but clicking hits AccessDenied, the two disagree.
5. Remember `/Account/AccessDenied` returns the 403 page view with **HTTP 200** (`AccountController.AccessDenied` returns `View(...)` without setting status code); `/Error/{code}` via `UseStatusCodePagesWithReExecute("/Error/{0}")` is the middleware-driven page for status-code responses. Debug by page content/route, not status alone.

## Symptom → cause → fix

| Symptom | Cause | Fix |
|---|---|---|
| Role should see a sidebar/navbar link but it is hidden | Wrong `Policy` on the item (`POSNavigation`/`CRMNavigation`/`ReportsNavigation`) or the policy matrix excludes that role; or a typo not matching `PolicyNames` (authorization just fails) | Use the `PolicyNames` constant; update the role list in `AppPolicies.Register` if the matrix is wrong |
| Module card missing from `/Modules` for a role | `ModuleRegistry.RequiredPolicy` fails authorization (or is a wrong/typo policy name) — `ModulesController` silently skips it | Compare `RequiredPolicy` with `PolicyNames` and the role matrix; check the rendered HTML as that role |
| Card shows a disabled "Coming Soon" button | `IsEnabled = false` in `ModuleRegistry` (placeholder modules) | Expected; enable only when routes/controllers exist |
| Card/link visible, click lands on `/Account/AccessDenied` (or shows 403 page) | Controller action requires a stricter policy than the nav item's `Policy` (e.g. link gated `PosEnter`, action `PosManage`), or user lacks the role | Align the action's `[Authorize(Policy = ...)]` and the UI policy; never weaken the action just to make the link work |
| Anonymous user is redirected to `/Account/Login?ReturnUrl=...` | Expected — cookie `LoginPath` plus the global fallback policy | Sign in; only `[AllowAnonymous]` endpoints (Login, AccessDenied, TimedOut, Error pages) should bypass |
| User signs in and gets the wrong menu | Claims/role mismatch, wrong seeded role, or stale cookie after role change | Verify role in Identity; sign out/in; compare against `AppPolicies` |
| Clicking an allowed URL renders an empty/unfriendly error or raw 404/403 | `UseStatusCodePagesWithReExecute("/Error/{0}")` not reached (e.g. exception in Development shows DeveloperExceptionPage) or `ErrorController` is not `[AllowAnonymous]` | Check `Program.cs` middleware order; `ErrorController` is intentionally anonymous and maps `/Error/{code:int}` |
| Sidebar active state highlights Dashboard on every sub-page, or never highlights | Root items must be exact `/POS`, `/CRM`, `/Reports`; other items use `StartsWith` — URLs in metadata must match actual routes | Fix URLs in the navigation configuration; keep root URLs exact |
| API/JSON request (Terminal checkout or quick-add) fails with 400 instead of 403 | Usually missing/bad antiforgery (`X-CSRF-TOKEN` header, `[ValidateAntiForgeryToken]`) or bad JSON binding, not authorization | Check policy first (403/AccessDenied), then token/body; see `myerp-debug-ui-scripts` |

## Verify the fix

- Manual: sign in as a user in each affected role (seeded roles: Administrator, Manager, Cashier, Sales, CRM User) and check the navbar, sidebar, module cards, and direct URL.
- Integration tests exercise role/policy access through the real pipeline — run:

```powershell
dotnet test tests/MyERP.IntegrationTests/MyERP.IntegrationTests.csproj
```

Use `IntegrationTestBase` helpers (`SignInAsync(client, email, password)`, `CreateUserAsync(fullName, email, password, role)`, `AnonymousClient`) rather than hand-rolling cookies. Then run the full suite and `.\Scripts\Run-Selenium.ps1` before finishing a feature.

## Don't

- Don't scatter role checks in views or hard-code `User.IsInRole(...)`; reference policy names and let `AppPolicies` own the matrix.
- Don't rely on hiding a link for security — every controller/action must still carry the matching `[Authorize(Policy = ...)]`.
- Don't use `[AllowAnonymous]` to "fix" an access-denied redirect; fix the policy or role assignment instead.
- Don't assume a 200 status means `AccessDenied` succeeded or failed — check the route/view content at `/Account/AccessDenied`.
- Don't hand-register authorization filters or policies outside `AppPolicies.Register`; it is called once from `AddPresentationLayer`.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
