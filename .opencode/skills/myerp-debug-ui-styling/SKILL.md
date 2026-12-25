---
name: MyERP UI Styling Debugging
description: Use when a MyERP page loads but looks wrong — unstyled or half-styled pages, missing Bootstrap/FontAwesome or module CSS, dark-mode contrast glitches, sidebar/page-header overlap, table overflow on small widths, or broken print layouts.
---

# MyERP UI styling debugging

Styling comes from **one root layout** plus a **single module stylesheet** pushed by the module layout. Most "the page looks broken" reports are a missing stylesheet in that chain, a blocked CDN asset, or a hard-coded colour.

## Which CSS loads where

| Page | Layout | Stylesheets (in order) |
|---|---|---|
| Root MVC pages (`/Account/ChangePassword`) | `Views/Shared/_Layout.cshtml` | CDN Bootstrap 5.3.3 CSS, CDN FontAwesome 6.5.2 CSS, local `site.css`, `navbar.css`, `modules.css`, `module-shell.css`, `tables.css`, `auth.css`, `@RenderSectionAsync("Styles")` |
| Login (`/Account/Login`) | `Views/Shared/_AuthLayout.cshtml` | CDN Bootstrap CSS, CDN FontAwesome CSS, local `site.css`, `auth.css` — **not** `navbar.css`/`modules.css`/`module-shell.css`/`tables.css`, and no module `Styles` section |
| POS module | `Modules/POS/Views/Shared/_POSLayout.cshtml` → root `_Layout` | root list + `@section Styles` → `pos.css` |
| CRM module | `Modules/CRM/Views/Shared/_CRMLayout.cshtml` → root `_Layout` | root list + `@section Styles` → `crm.css` |
| Reports module | `Modules/Reports/Views/Shared/_ReportsLayout.cshtml` → root `_Layout` | root list + `@section Styles` → `reports.css` |
| Admin (`/Admin/Users`, `/Admin/AuditLog`) | each view sets `Layout = "~/Views/Shared/_Layout.cshtml"` directly (no Admin `_ViewStart`) | root list only; pages use inline `max-width` wrappers |

All local CSS lives in `MyERP.Web/wwwroot/css/`. Fonts are local: `site.css` declares `@font-face` `Poppins` from `/fonts/Poppins/Poppins-Regular.ttf` (present in `wwwroot/fonts/`). Local Bootstrap/jQuery/validation copies also exist under `wwwroot/lib/` if a CDN needs replacing.

## Fast triage

1. Open DevTools → **Network**, filter CSS/JS: any `cdn.jsdelivr.net` / `cdnjs.cloudflare.com` request failing or pending means the shell is half-styled or unstyled.
2. In **Elements**, check `<html>` for `data-bs-theme="dark"` and read the computed value of `--erp-bg`, `--erp-surface`, `--erp-text`, `--erp-border` (defined in `site.css` `:root` and overridden in `[data-bs-theme="dark"]`; `module-shell.css` has its own dark overrides).
3. View source / Elements `<head>` and confirm the expected `<link>` tags are present, including the module one (`pos.css`, `crm.css`, or `reports.css`).
4. Check the view's layout: module views rely on `_ViewStart.cshtml`; a view that overrides `Layout` with the root layout silently loses the module stylesheet.
5. If only one component looks wrong, inspect whether it uses a CSS variable or a hard-coded light colour; dark mode only changes variable values.

## Symptom → cause → fix

| Symptom | Cause | Fix |
|---|---|---|
| Page renders raw/unstyled — plain buttons, no grid, broken spacing | CDN blocked/offline (Bootstrap CSS never loads), or the page uses a layout that does not exist / renders without `_Layout` | Restore network access, or point the layout at the local copies (`~/lib/bootstrap/dist/css/bootstrap.min.css`); verify with `_Layout` rendered (`dotnet run --project MyERP.Web`) |
| Icons render as empty squares / blank gaps | FontAwesome CDN CSS failed | Restore access or add a local FontAwesome stylesheet |
| Page shell styled but module-specific parts wrong (POS terminal grid, CRM accents, report bars) | Module layout missing `@section Styles`, module not using its `_ViewStart`, or view set `Layout = "~/Views/Shared/_Layout.cshtml"` | Use the module layout (`_POSLayout`, `_CRMLayout`, `_ReportsLayout`); confirm `<link href="/css/pos.css">` (etc.) is in the HTML |
| Reports print includes navbar/footer/sidebar or charts lose colour | Print rules live in module `pos.css` / `reports.css` (`@media print` hides `.erp-topbar`, `.erp-footer`, `.module-shell__sidebar`, `.no-print`; `print-color-adjust: exact` for bars) | Include the module stylesheet; mark extra controls `.no-print`; backgrounds in custom print markup need `print-color-adjust: exact` |
| Dark mode toggles nothing, or only part of the page darkens | `site.js` not loaded (e.g. `_AuthLayout` has no `site.js`, so Login has no working theme toggle), or component hard-codes a light colour instead of using a `--erp-*` / `--surface` variable; theme is session-scoped (`sessionStorage["theme"]`) | Load `site.js` via root layout; use CSS variables; add missing values in both `:root` and `[data-bs-theme="dark"]` blocks |
| Sidebar or page header overlaps content, or jumps on scroll | `.page-header` is sticky at `top: 62px; z-index: 1020` above `<=991.98px` it becomes static (`site.css`); sidebar is 230px sticky (`module-shell.css`) | Keep the expected structure (`.erp-topbar` → `main`); avoid nested sticky/overridden z-index; below 900px sidebar stacks by design |
| Wide data table pushes page sideways on phone | Table not wrapped in the table card / fixed widths | Use the shared table wrapper `.data-table-card` (`tables.css` gives horizontal scroll / `min-width: 640px`); don't add inline fixed widths |
| POS terminal controls squeezed or overlapping under ~992px | `pos.css` responsive rules only apply when `pos.css` is loaded | Confirm the view resolves `_POSLayout`; check `@media (max-width: 991.98px)` in `pos.css` |
| Admin pages look narrower/different from module shell | Admin has no `_ViewStart`; each view sets `Layout` explicitly and uses inline `max-width` styles | Expected for Admin views — check the individual view's inline styles rather than the module shell |
| Poppins/display font falls back to Segoe UI/system font | Local `/fonts/Poppins/Poppins-Regular.ttf` missing or static files not served | Ensure the file exists under `wwwroot/fonts/` and static assets are mapped (`MapStaticAssets()` in `Program.cs`) |

## Verify the fix

```powershell
dotnet run --project MyERP.Web   # https://localhost:7025 / http://localhost:5164
```

- DevTools Network shows all CSS/JS 200; Elements shows the stylesheet `<link>` and computed variable values you expect.
- Hard-refresh after CSS edits (assets use `asp-append-version="true"`).
- Browser print preview (`Ctrl+P`) on POS receipt / Reports shows no chrome and coloured bars.
- Regression check: `.\Scripts\Run-Selenium.ps1` for journeys that assert on table rows, receipt modal, and reports.

## Don't

- Don't put module styles in root `Views/` or inline in individual pages — module layouts own `@section Styles`.
- Don't duplicate the layout path in every view; the module `_ViewStart.cshtml` owns it.
- Don't add a new hard-coded light colour when a `--erp-*` / `--surface` variable exists; dark mode only overrides variables.
- Don't assume CDN assets load (offline, blocked, corporate proxy) — local copies exist under `wwwroot/lib/`.
- Don't "fix" responsive layout by deleting the breakpoint; know that `.module-shell__sidebar` stacks below 900px, POS terminal adapts below 991.98px, and `.page-header` stops being sticky below 991px.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
