# MyERP — Project Memory

Running log of every task or feature assigned to the agent. Newest entries go at
the bottom.

Every entry **must** end with the phase it completed, written as
`Phase (<n>) End`. Use the latest completed phase number; docs-only or tooling
tasks inherit the phase they follow. Do not leave the placeholder `(*)` in a
finished entry.

## Phase status

| Phase | Scope | Status |
| --- | --- | --- |
| Phase 1 | Foundation — solution, layers, startup, layout, `/Modules` launcher | Done |
| Phase 2 | POS and CRM module shells — dashboards, placeholder routes, layouts, sidebars | Done |
| Phase 3 | Database and seeding — EF migrations, lookup seeders, `SeederFlags`, idempotent seeding | Done |
| Phase 4 | POS catalog and stock — Categories, Products, Inventory, POS dashboard | Done |
| Phase 5 | POS terminal and sales — Terminal checkout, Sales, Payments, Returns | Done |
| Phase 6 | CRM customers — CRUD, profile history, notes, live dashboard | Done |
| Phase 7 | CRM leads — pipeline, conversion, profile tab | Done |
| Phase 8 | CRM opportunities — pipeline board, forms, profile tab | Done |
| Phase 9 | CRM activities and follow-ups — lists, forms, completion, links | Done |
| Phase 10 | Sign-in and access control — auth flows, idle timeout, roles/policies, Admin Users, error pages | Done |
| Phase 11 | Audit log — automatic/explicit auditing, Admin Audit log page, filters and field diffs | Done |
| Phase 12 | Reports — overview, Sales, Inventory, Pipeline, Customers, CSV exports, print, role-gated access | Done |
| Testing | Unit, integration, real-data Selenium gate, smoke scripts | Done |

All phases 1–12 are complete.

## Log

### 2026-10-03 — Phase 1: foundation

- Scope: layered solution (`Domain` → `Application` → `Infrastructure` → `Web`),
  startup/composition, root layout and navbar, `/Modules` launcher, module
  registry and navigation metadata.
- Key files: `MyERP.Web/Program.cs`, `MyERP.Web/DependencyInjection.cs`,
  `MyERP.Infrastructure/Configurations/ModuleRegistry.cs`,
  `MyERP.Web/Views/Shared/_Layout.cshtml`.
- Commit: `45c50a4`.
- Verification: solution build; `/Modules` launcher renders.
Phase (1) End

### 2026-11-06 — Phase 2: module shells

- Scope: POS and CRM module folders, per-module layouts, dashboards, sidebars,
  module view-location expansion, and placeholder pages for later features.
- Key files: `MyERP.Web/Modules/POS`, `MyERP.Web/Modules/CRM`,
  `MyERP.Infrastructure/Razor/ModuleViewLocationExpander.cs`,
  `POSNavigation.cs`, `CRMNavigation.cs`.
- Commits: `ae45d3a`, `7a65171`, `b21992f`, `ad74921`.
- Verification: every shell route returns 200; sidebars and dashboards render.
Phase (2) End

### 2026-12-05 — Phase 3: database and seeding

- Scope: EF Core `ApplicationDbContext` with migration history, global
  `decimal(18,2)` / `datetime2` conventions, `SeederFlags`-gated feature
  seeders, lookup/demo data, and idempotent seeding.
- Key files: `MyERP.Infrastructure/Persistence/ApplicationDbContext.cs`,
  `MyERP.Infrastructure/Migrations/`, `MyERP.Infrastructure/Seeding/`.
- Commits: `405f776`, seeding and migration follow-ups.
- Verification: `--seed` run in Development, seed rows present, rerun does not
  duplicate.
Phase (3) End

### 2026-12-08 — Phase 4: POS catalog and stock

- Scope: Category management (list/create/edit/deactivate, idempotent create),
  Product catalog, inventory stock adjustments with ledger, real POS dashboard
  totals.
- Key files: `MyERP.Web/Modules/POS/Controllers/{Categories,Products,Inventory,Dashboard}Controller.cs`,
  `MyERP.Domain/Entities/{Category,Product,InventoryTransaction}.cs`.
- Commits: `d05422c`, `ab29b1f`, plus CQRS refactor `7a9f1c0`.
- Verification: manual smoke checklist Phase 4; category/product/stock writes
  persist and replay-safe creates reject duplicate keys.
Phase (4) End

### 2026-12-08 — Phase 5: terminal, sales, payments, returns

- Scope: POS terminal checkout (JSON endpoints), sale creation and voiding,
  payment recording, returns with stock restoration, sales/payments/returns
  history pages.
- Key files: `MyERP.Web/Modules/POS/Controllers/{Terminal,Sales,Payments,Returns}Controller.cs`,
  `MyERP.Domain/Entities/Sale.cs`, `MyERP.Domain/Entities/SalePayment.cs`.
- Commit: `47e6762`.
- Verification: smoke test `Phase 1-5 Smoke Tests Success` (`2992a8b`);
  checkout, payment, and return journeys pass.
Phase (5) End

### 2026-12-09 — Test suites

- Scope: added `MyERP.UnitTests`, `MyERP.IntegrationTests` (real pipeline over
  EF InMemory), and `MyERP.SeleniumTests` (opt-in browser journeys), plus the
  read-only smoke script.
- Key files: `tests/`, `Scripts/Smoke-Test.ps1`.
- Commit: `5355f54`.
- Verification: `dotnet test MyERP.slnx`; Selenium remains skipped unless the
  E2E gates are set.
Phase (6) End

### 2026-12-10 — Phase 6: CRM customers

- Scope: customer CRUD (create/update/activate/deactivate), profile history and
  notes, live CRM dashboard counts, demo customer seeding.
- Key files: `MyERP.Web/Modules/CRM/Controllers/{Customers,Dashboard}Controller.cs`,
  `MyERP.Domain/Entities/Customer.cs`, `CustomerNote.cs`.
- Commit: `1d26059`.
- Verification: Phase 6 integration tests and manual smoke checklist; customer
  records created through the UI are listed and open on the profile page.
Phase (6) End

### 2026-12-11 — Phase 7: CRM leads

- Scope: leads pipeline (create/edit, statuses), lead-to-customer conversion,
  leads tab on the customer profile, lead demo seeding.
- Key files: `MyERP.Web/Modules/CRM/Controllers/LeadsController.cs`,
  `MyERP.Domain/Entities/Lead.cs`, `MyERP.Domain/Services/LeadDomainService.cs`.
- Commit: `54ac8c4`; integrated into `kirk/agents-review` by `3cfba68`.
- Verification: Phase 7 integration tests; lead conversion creates a customer
  and preserves history.
Phase (7) End

### 2026-12-12 — Real-data Selenium gate

- Scope: Selenium journeys now create unique `E2E <guid>` records through the
  UI and verify them by reading them back; `Run-Selenium.ps1` seeds, starts the
  app, and fails on any skip.
- Key files: `Scripts/Run-Selenium.ps1`, `tests/MyERP.SeleniumTests/`.
- Commits: `13a70a0`, `a78dd83`.
- Verification: `.\Scripts\Run-Selenium.ps1` — 8 passed, 0 skipped.
Phase (7) End

### 2026-12-13 — Project memory log

- Scope: added this `Memory.md` and a rule in `AGENTS.md` so every finished
  task or feature is logged with its phase marker.
- Branch: `agents/project-memory`.
- Verification: docs-only change; no build or test impact.
Phase (7) End

### 2026-12-13 — Token-efficient workflow

- Scope: documented the agent workflow in `AGENTS.md`: read project context,
  identify the target module, read only relevant files, implement without
  rereading unrelated modules, and run targeted builds/tests while iterating.
  Full suites plus the Selenium gate still run before reporting done.
- Branch: `agents/project-memory`.
- Verification: docs-only change; no build or test impact.
Phase (7) End

### 2026-12-13 — Phase 8: CRM opportunities

- Scope: opportunity pipeline board (stage columns, open/won totals, overdue
  marker, search), idempotent create/edit forms, move-stage from a card, the
  customer profile's Opportunities tab, live `Open Opportunities` dashboard
  tile, and six demo deals seeded across every stage. Activities and Follow-ups
  stay placeholders.
- Key files: `MyERP.Web/Modules/CRM/Controllers/OpportunitiesController.cs`,
  `MyERP.Domain/Entities/Opportunity.cs`,
  `MyERP.Domain/Services/OpportunityDomainService.cs`,
  `MyERP.Infrastructure/Repository/OpportunityQueryRepository.cs`,
  `MyERP.Infrastructure/Seeding/CrmDemoSeeder.cs`,
  `tests/MyERP.IntegrationTests/Phase8/CrmOpportunitiesTests.cs`.
- Branch / commits: `agents/crm-opportunities` — `54c7ae9` (feature).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  249 unit + 83 integration passed; `has-pending-model-changes` clean; seeding
  twice adds no duplicates; `Smoke-Test.ps1` 32 passed; `Run-Selenium.ps1`
  9 passed, 0 skipped.

Phase (8) End

### 2026-12-15 — Phase 9: CRM activities and follow-ups

- Scope: real Activities and Follow-ups lists, idempotent create forms and
  edit forms, completion toggles that post the desired state, the customer
  profile's Activities/Follow-ups tabs, lead-row and opportunity-card quick
  actions, a live `Pending Follow-ups` dashboard tile, and demo records seeded
  idempotently (three activities, one completed; three follow-ups, one overdue
  and one completed). Links live in `CrmLinkDomainService`, so at least one of
  customer/lead/deal is required and the three cannot contradict each other.
- Key files: `MyERP.Domain/Entities/Activity.cs`,
  `MyERP.Domain/Entities/FollowUp.cs`,
  `MyERP.Domain/Services/CrmLinkDomainService.cs`,
  `MyERP.Application/Commands/CRM/Activities/`,
  `MyERP.Application/Commands/CRM/FollowUps/`,
  `MyERP.Web/Modules/CRM/Controllers/ActivitiesController.cs`,
  `MyERP.Web/Modules/CRM/Controllers/FollowUpsController.cs`,
  `MyERP.Infrastructure/Repository/ActivityQueryRepository.cs`,
  `MyERP.Infrastructure/Repository/FollowUpQueryRepository.cs`,
  `MyERP.Infrastructure/Seeding/CrmDemoSeeder.cs`,
  `tests/MyERP.IntegrationTests/Phase9/CrmActivitiesFollowUpsTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/CrmJourneyTests.cs`.
- Branch / commits: `agents/crm-activities-followups` — `32dda2f` (feature).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  310 unit + 107 integration passed; `has-pending-model-changes` clean; seeding
  twice adds no duplicates; `Smoke-Test.ps1` 38 passed; `Run-Selenium.ps1`
  10 passed, 0 skipped.

Phase (9) End

### 2026-12-15 — Phase 10: sign-in and access control

- Scope: cookie-based Identity sign-in/sign-out, lockout, remembered-email
  cookie, password change, sliding idle timeout with cross-tab warning modal,
  friendly 403/404/500 error pages, role policies (`POS.Enter`, `POS.Manage`,
  `CRM.Enter`, `CRM.Full`, `Admin.Only`) enforced on controllers and reflected
  in module cards, navbars, sidebars, sale actions, and customer profile tabs;
  Admin Users list/create/edit/password-reset/deactivate/reactivate with
  idempotent create, self-deactivation and last-administrator guards; explicit
  `Identity` seeder creating the five roles and first Administrator
  (`admin@businesserp.local` / `Admin#12345`).
- Key files: `MyERP.Domain/Security/AppRoles.cs`,
  `MyERP.Web/Configuration/AppPolicies.cs`,
  `MyERP.Web/Controllers/AccountController.cs`,
  `MyERP.Web/Controllers/ErrorController.cs`,
  `MyERP.Application/Services/Security/UserAdminService.cs`,
  `MyERP.Infrastructure/Repository/UserAdminRepository.cs`,
  `MyERP.Infrastructure/Seeding/IdentitySeeder.cs`,
  `MyERP.Web/Modules/Admin/Controllers/UsersController.cs`,
  `MyERP.Web/wwwroot/js/idle-timeout.js`,
  `tests/MyERP.IntegrationTests/Phase10/`,
  `tests/MyERP.SeleniumTests/Journeys/AdminUsersJourneyTests.cs`.
- Branch / commits: `agents/auth-access-control` — `780b746` (security layer
  and identity seeding), `7c35c71` (auth/access-control web), `63aa88f`
  (admin user management), `e49f5cb` (tests, scripts, docs).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  363 unit + 218 integration passed, 11 Selenium skipped by default;
  `--seed` run twice with no duplicates; `has-pending-model-changes` clean;
  `Smoke-Test.ps1` 41 passed; `Run-Selenium.ps1` 11 passed, 0 skipped.

Phase (10) End

### 2026-12-16 — Current-user attribution follow-up

- Scope: sign-in user attribution completed across POS and CRM. Web
  controllers pass `User.GetUserId()` into commands via optional actor
  parameters (keeping existing command callers source-compatible) and handlers
  stamp `Sale.CashierUserID`, `SaleReturn.CreatedBy`,
  `InventoryTransaction.CreatedBy` (remarks stored as `"{Mode}: {Remarks}"`),
  `CustomerNote.CreatedBy`, and default `AssignedTo` on Lead, Opportunity,
  Activity, and FollowUp creations. No schema change.
- Key files: `MyERP.Application/Commands/{Sales,Inventory,Customers,Leads,Opportunities,Activities,FollowUps}/`,
  `MyERP.Application/CommandHandlers/`,
  `MyERP.Web/Modules/POS/Controllers/`,
  `MyERP.Web/Modules/CRM/Controllers/`,
  `tests/MyERP.IntegrationTests/Phase10/CurrentUserAttributionTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/CrmJourneyTests.cs`.
- Branch / commits: `agents/current-user-attribution` — `ea4868d` (POS
  attribution), `6307b73` (CRM attribution), `05cb65d` (integration and
  Selenium coverage).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  372 unit + 227 integration passed, 12 Selenium skipped by default;
  `has-pending-model-changes` clean; seeding twice adds no rows;
  `Smoke-Test.ps1` 41 passed; `Run-Selenium.ps1` 12 passed, 0 skipped.

Phase (10) End

### 2026-12-16 — Phase 11: audit logging

- Scope: append-only `AuditLog` entity and `AuditLogs` table with migration;
  automatic create/update/deactivate/reactivate auditing through
  `AuditSaveChangesInterceptor` for Category, Product, Customer, CustomerNote,
  Lead, Opportunity, Activity, FollowUp, Sale, and SaleReturn (ignoring
  `UpdatedAt`, with `Voided Sale`, `Completed/Reopened Follow-up`, and friendly
  display names); explicit `IAuditTrail` events for sign-in/out, failed
  sign-in, inactivity sign-out, own-password change, and user-management
  actions without passwords, hashes, or security stamps; best-effort writes
  through a fresh scope that never fail the audited operation; Admin-only
  `/Admin/AuditLog` page with search, entity filter, local-date range, paging,
  and before/after field details; Admin tabs linking Users and Audit log.
- Key files: `MyERP.Domain/Entities/AuditLog.cs`,
  `MyERP.Infrastructure/Persistence/Auditing/`,
  `MyERP.Infrastructure/Repository/AuditLogQueryRepository.cs`,
  `MyERP.Infrastructure/Migrations/20261216130412_AddAuditLogs.cs`,
  `MyERP.Web/Modules/Admin/Controllers/AuditLogController.cs`,
  `MyERP.Web/Modules/Admin/Views/AuditLog/Index.cshtml`,
  `MyERP.Application/Services/Security/UserAdminService.cs`,
  `MyERP.Web/Controllers/AccountController.cs`,
  `tests/MyERP.IntegrationTests/Phase11/`,
  `tests/MyERP.UnitTests/Domain/AuditLogTests.cs`,
  `tests/MyERP.UnitTests/Handlers/AuditLogQueryHandlerTests.cs`,
  `tests/MyERP.UnitTests/Services/AuditJsonTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/AdminUsersJourneyTests.cs`,
  `Scripts/Smoke-Test.ps1`, `docs/SMOKE-TESTS.md`, `docs/TESTING.md`.
- Branch / commits: `agents/audit-log` — `33a23b3` (feature, tests, scripts,
  docs).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  380 unit + 245 integration passed, 12 Selenium skipped by default;
  `has-pending-model-changes` clean; `--seed` run twice adds no rows;
  `Smoke-Test.ps1` 42 passed; `Run-Selenium.ps1` 12 passed, 0 skipped.

Phase (11) End

### 2026-12-19 — Phase 12: reports

- Scope: role-gated Reports module (`Administrator` and `Manager` only) with
  `/Reports` overview plus Sales, Inventory, Pipeline, and Customers reports;
  local calendar-date range selection with last-30-day default, date swap, and
  366-day cap; consistent sales totals (voided excluded from live figures,
  returns by return date, cash change deducted, daily rows for every day),
  inventory value and low-stock lists, pipeline snapshot and period lists,
  customer top-15/full CSV lists; UTF-8 BOM CSV exports with invariant
  formatting and injection protection; print-friendly views; export audit
  entries with report name and date range; launcher card, navbar, and sidebar
  visibility.
- Key files: `MyERP.Domain/ValueObjects/ReportPeriod.cs`,
  `MyERP.Application/Queries/Reports/`, `MyERP.Application/QueryHandlers/ReportQueryHandlers.cs`,
  `MyERP.Application/Services/Reports/ReportExportService.cs`,
  `MyERP.Application/Common/CsvBuilder.cs`,
  `MyERP.Infrastructure/Repository/ReportQueryRepository.cs`,
  `MyERP.Web/Modules/Reports/`, `MyERP.Web/Views/Shared/_Navbar.cshtml`,
  `MyERP.Web/Modules/Module/Views/Shared/_ModuleSidebar.cshtml`,
  `MyERP.Web/wwwroot/css/reports.css`,
  `tests/MyERP.UnitTests/`, `tests/MyERP.IntegrationTests/Phase12/`,
  `tests/MyERP.SeleniumTests/Journeys/ReportsJourneyTests.cs`,
  `Scripts/Smoke-Test.ps1`, `docs/SMOKE-TESTS.md`, `docs/TESTING.md`.
- Branch / commits: `agents/reports` (based on `agents/audit-log`) —
  `b8836ff` (module, queries, exports), `322fd0b` (tests and Selenium check),
  `2bd3b39` (smoke script and docs).
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  418 unit + 328 integration passed, 13 Selenium skipped by default;
  `has-pending-model-changes` clean; `--seed` run twice adds no rows;
  `Smoke-Test.ps1` 47 passed; `Run-Selenium.ps1` 13 passed, 0 skipped.

Phase (12) End

### 2026-12-19 — UI debugging skills

- Scope: added three project-local OpenCode debugging skills covering UI
  diagnostics: `myerp-debug-ui-styling` (layout CSS chain, CDN/local assets,
  dark-mode variables, responsive/print rules), `myerp-debug-ui-scripts`
  (script load order, `_Layout` vs `_AuthLayout`, Bootstrap/jQuery/validation,
  `site.js` confirm/submit-once/toast/dark-mode, `idle-timeout.js`,
  `terminal.js`), and `myerp-debug-ui-access` (three authorization gates,
  `AppPolicies` role matrix, navbar/sidebar/module-card filtering,
  `AccessDenied` HTTP 200 behavior). Updated the repo debugging-skills lists in
  `AGENTS.md` and `docs/AGENTS-detail.md`. Docs/skills only; no app code
  changes.
- Key files: `.opencode/skills/myerp-debug-ui-styling/SKILL.md`,
  `.opencode/skills/myerp-debug-ui-scripts/SKILL.md`,
  `.opencode/skills/myerp-debug-ui-access/SKILL.md`, `AGENTS.md`,
  `docs/AGENTS-detail.md`.
- Branch / commits: `agents/ui-debug-skills` — `b7849ad`
  (`feat(ui): add UI debugging skills`).
- Verification: `dotnet test MyERP.slnx` passed 418 unit + 328 integration,
  13 Selenium skipped by default. `Run-Selenium.ps1` (with and without
  `-SkipBuild`) failed all 13 journeys at `E2EJourney.SignIn` timeout; manual
  login POST against `http://localhost:5164` returned "This account is locked
  or deactivated", showing the seeded admin account is locked/deactivated in
  the local Development database (environment/login state, not caused by the
  docs/skills change; gate not green). `graphify update .` succeeded; ran the
  semantic `/graphify --update` flow for changed Markdown docs (6 documents,
  subagent extraction, merge, cluster, labels, HTML export) and verified the
  three skills appear in `graphify-out/graph.json` and `graphify query`
  (4874 nodes, 13667 edges, 284 communities after refresh; 2 self-loop edges
  diagnostic warning reported by graph health check).

Phase (12) End

### 2026-12-19 — Login page static assets blocked by fallback policy

- Scope: anonymous requests for `/css/site.css`, `/css/auth.css`, scripts,
  and fonts were challenged by `FallbackPolicy` (RequireAuthenticatedUser)
  because `MapStaticAssets()` endpoints had no anonymous metadata; the
  browser followed the login redirect and received HTML instead of CSS, so
  the login page rendered unstyled. Marked the static-asset endpoints
  `AllowAnonymous()` in `Program.cs`; all other MVC routes still fall under
  the fallback policy. Added an integration test covering anonymous CSS/JS
  delivery.
- Key files: `MyERP.Web/Program.cs`,
  `tests/MyERP.IntegrationTests/Phase10/AuthFlowTests.cs`.
- Branch / commits: `agents/ui-login-css` — `419946b`
  (`fix(web): allow anonymous access to static assets for login page`).
- Verification: `dotnet test MyERP.slnx` passed 418 unit + 331 integration
  (13 Selenium skipped by default); `.\Scripts\Run-Selenium.ps1 -SkipBuild`
  passed 13/13. `graphify update .` refreshed the graph (4883 nodes, 13667
  edges, 286 communities) and the new test node plus `AllowAnonymous` query
  result are present.

Phase (12) End

### 2026-12-20 — dark-mode text and hover contrast

- Scope: filled the dark-theme token gap in `site.css` (added `--erp-ink`,
  `--erp-ink-soft`, `--erp-text`, `--erp-text-muted`, `--erp-text-faint`),
  switched `.icon-btn:hover` / `.filter-pill:hover` to
  `--erp-muted-bg-hover` + `--text-primary`, added a dark
  `icon-btn--danger:hover` override, and added dark terminal overrides for
  the category pill, totals labels, and disabled product card. Fixes invisible
  dark-mode text on Terminal, Products, Categories, Customers, Leads,
  Opportunities, Activities and Follow-ups pages.
- Key files: `MyERP.Web/wwwroot/css/site.css`,
  `MyERP.Web/wwwroot/css/tables.css`, `MyERP.Web/wwwroot/css/pos.css`,
  `tests/MyERP.IntegrationTests/Phase10/DarkModeStylesTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/DarkModeJourneyTests.cs`.
- Branch / commits: `agents/ui-dark-mode-fixes` — `d56183b`
  (`fix(ui): restore dark-mode text and hover contrast`).
- Verification: `dotnet build MyERP.slnx` 0 errors (pre-existing NuGet
  advisory warnings only); `dotnet test MyERP.slnx` 418 unit + 334 integration
  passed, 14 Selenium skipped by default; `.\Scripts\Run-Selenium.ps1`
  14 passed, 0 skipped; `graphify update .` rebuilt the graph (4903 nodes,
  13715 edges, 274 communities) and `graphify def DarkModeStylesTests` /
  `graphify def DarkModeJourneyTests` confirmed the new tests appear.

Phase (12) End

### 2026-12-20 — Phase 13 validation sweep

- Scope: ported the scaffold Phase 13 validation sweep into MyERP's layered
  design. Added shared numeric/date/phone limits in
  `ValidationLimits`, DataAnnotations and query guards for DTOs/view models,
  entity/domain-service rules across POS and CRM, active customer and payment
  method checks during checkout, historical overdue follow-up support, global
  antiforgery validation, and unit/integration coverage. Updated the Selenium
  phone generator to produce digits-only values accepted by the new contact
  phone rule. No schema change or migration.
- Key files: `MyERP.Domain/Common/ValidationLimits.cs`,
  `MyERP.Application/Validation/ValidationAttributes.cs`,
  `MyERP.Application/Validation/QueryGuard.cs`,
  `MyERP.Domain/Entities/Sale.cs`, `MyERP.Domain/Entities/FollowUp.cs`,
  `MyERP.Domain/Services/SaleDomainService.cs`,
  `MyERP.Web/DependencyInjection.cs`,
  `tests/MyERP.IntegrationTests/Phase13/ValidationSweepTests.cs`,
  `tests/MyERP.UnitTests/Validation/`,
  `tests/MyERP.SeleniumTests/Infrastructure/E2EJourney.cs`.
- Branch / commits: `agents/validation-sweep` — `c88717b`
  (`feat(validation): port Phase 13 validation sweep`).
- Verification: `dotnet build MyERP.slnx` 0 errors (96 pre-existing NuGet
  advisory warnings); `dotnet test MyERP.slnx` passed 526 unit + 365 integration
  (14 Selenium skipped by default); `dotnet ef migrations
  has-pending-model-changes` reported no changes; `--seed` run twice added 0
  rows both times; `Smoke-Test.ps1` passed 47/47; `Run-Selenium.ps1
  -SkipBuild -SkipSeed` passed 14/14 with 0 skipped; `graphify update .`
  rebuilt the graph (5134 nodes, 14283 edges, 307 communities) and
  `graphify def ValidationSweepTests` / `graphify query "ValidationSweep"`
  confirmed the new tests appear.

Phase (13) End

### 2026-12-21 — Phase 15 CRM ownership and follow-up notifications

- Scope: ported the scaffold Phase 15 ownership + navbar notification bell into
  MyERP's layered design. Shared `AppRoles.CrmFull` drives `AppPolicies.CrmFull`
  and assignee eligibility; `AssigneeDomainService` rejects new inactive,
  ineligible, or unknown owners with "Choose someone from the list." while
  allowing clearing and unchanged inactive owners. Lead, Opportunity, Activity,
  and FollowUp create/edit forms gained an "Assigned to" dropdown (blank posts
  Unassigned; Create GET preselects the signed-in user; deactivated current
  owners stay as "(no longer active)"). Lists/cards show owner names, including
  deactivated accounts; `mine=true` filters rows while Lead and Follow-up counts
  stay global; Follow-up completion redirect preserves `status`, `mine`, and
  `search`. Added the shared navbar bell (CRM-full users only, overdue red vs
  amber badge, `9+` cap, five oldest due/overdue follow-ups with link context
  and "See all my follow-ups", failures logged to an empty bell). No schema
  change or migration (`AssignedTo` already existed).
- Key files: `MyERP.Domain/Services/AssigneeDomainService.cs`,
  `MyERP.Domain/RepositoryInterface/IAssigneeRepository.cs`,
  `MyERP.Infrastructure/Repository/AssigneeRepository.cs`,
  `MyERP.Infrastructure/Repository/FollowUpQueryRepository.cs`,
  `MyERP.Application/QueryHandlers/AssigneeQueryHandlers.cs`,
  `MyERP.Application/QueryHandlers/FollowUpQueryHandlers.cs`,
  `MyERP.Web/Modules/CRM/ViewModels/Shared/AssigneeOptionMappings.cs`,
  `MyERP.Web/Modules/CRM/Controllers/FollowUpsController.cs`,
  `MyERP.Web/ViewComponents/NotificationsViewComponent.cs`,
  `MyERP.Web/Views/Shared/Components/Notifications/Default.cshtml`,
  `tests/MyERP.IntegrationTests/Phase15/OwnershipAndNotificationsTests.cs`,
  `tests/MyERP.UnitTests/Services/AssigneeDomainServiceTests.cs`,
  `tests/MyERP.UnitTests/Handlers/OwnershipReadSideTests.cs`,
  `tests/MyERP.UnitTests/Modules/NotificationsViewModelTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/CrmJourneyTests.cs`,
  `docs/TESTING.md`.
- Branch / commits: `agents/ownership-notifications` — `ee5a601`
  (`feat(crm): port Phase 15 ownership and follow-up notifications`), plus this
  memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors (only pre-existing NuGet
  advisory warnings); `dotnet test MyERP.slnx --no-build` passed 549 unit + 374
  integration (15 Selenium skipped by default); `.\Scripts\Run-Selenium.ps1
  -SkipBuild` passed 15/15 with 0 skipped (Pos 6, Crm 6, DarkMode 1, AdminUsers
  1, Reports 1); `dotnet ef migrations has-pending-model-changes` reported no
  changes; `graphify update .` rebuilt the graph (5339 nodes, 14826 edges, 330
  communities) and `graphify def NotificationsViewComponent` /
  `graphify def AssigneeDomainService` / `graphify def AssigneeRepository` /
  `graphify query "OwnershipAndNotificationsTests"` confirmed the new symbols
  and tests appear.

### 2026-12-22 — UI enhancements: main-nav dropdowns, User Profile page, dark mode contrast

- Scope: the top navbar's "Modules" item is now a dropdown whose POS/CRM
  module rows open nested feature submenus sourced from `POSNavigation` /
  `CRMNavigation` and policy-filtered per role (feature links highlight the
  current page; mobile renders the submenu indented and click-to-expand; the
  top-level dropdown keeps open while a submenu is toggled). Reports and Users
  moved out of the main nav into a new `/Account/Profile` page (linked from the
  avatar dropdown) with grouped sections: User & Access Management, Security &
  Monitoring, Data Management (empty sections hidden). Notification bell items
  and footer now use the same light fill on hover/focus/active instead of
  Bootstrap blue; dark mode brightens `mainNav` links and `themeToggle` on
  hover, and lightens the Users `status-pill--info` text and Audit log
  `audit-details summary`.
- Key files: `MyERP.Web/ViewComponents/MainNavViewComponent.cs`,
  `MyERP.Web/ViewModels/MainNavViewModel.cs`,
  `MyERP.Web/Views/Shared/Components/MainNav/Default.cshtml`,
  `MyERP.Web/ViewModels/UserProfileViewModel.cs`,
  `MyERP.Web/Controllers/AccountController.cs`,
  `MyERP.Web/Views/Account/Profile.cshtml`,
  `MyERP.Web/Views/Shared/_Navbar.cshtml`,
  `MyERP.Web/Views/Shared/_Layout.cshtml`,
  `MyERP.Web/wwwroot/css/navbar.css`, `MyERP.Web/wwwroot/css/tables.css`,
  `MyERP.Web/wwwroot/css/profile.css`, `MyERP.Web/wwwroot/js/site.js`,
  `tests/MyERP.IntegrationTests/Phase10/ProfileAndMainNavTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/DarkModeStylesTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/MainNavProfileJourneyTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/DarkModeJourneyTests.cs`,
  `docs/TESTING.md`, `docs/SMOKE-TESTS.md`.
- Branch / commits: `agents/ui-enhancements` (branched from
  `origin/agents/ownership-notifications` so Phase 15's bell markup is present)
  — `0c5a9ea` (`feat(ui): add main-nav module dropdowns, profile page, and dark
  mode contrast fixes`), plus this memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx
  --no-build` passed 549 unit + 388 integration (16 Selenium skipped by
  default); `.\Scripts\Run-Selenium.ps1` passed 16/16 with 0 skipped (Pos 6,
  Crm 6, AdminUsers 1, DarkMode 1, Reports 1, MainNavProfile 1);
  `graphify update .` rebuilt the graph (5406 nodes, 14946 edges, 313
  communities) and `graphify def MainNavViewComponent` /
  `graphify def MainNavViewModel` / `graphify def UserProfileViewModel` /
  `graphify def ProfileAndMainNavTests` confirmed the new symbols and tests
  appear.

### 2026-12-22 — Super admin protection for admin@businesserp.local

- Scope: the built-in account `admin@businesserp.local` is now recognised as
  the super admin through `SystemAccounts.IsSuperAdmin(email)` (case-insensitive).
  `AdminUser` / the Users list view model carry `IsSuperAdmin`, the Users list
  shows a `Super Admin` badge, and the Deactivate/Activate actions are hidden
  for that row. `UserAdminService.SetActiveAsync` rejects both deactivation and
  reactivation of the super admin server-side before touching Identity. The
  seeder uses the shared `SystemAccounts.SuperAdminEmail` constant and logs
  when the seeded admin is the protected super admin.
- Key files: `MyERP.Domain/Security/SystemAccounts.cs`,
  `MyERP.Infrastructure/Seeding/IdentitySeeder.cs`,
  `MyERP.Infrastructure/Repository/UserAdminRepository.cs`,
  `MyERP.Application/ReadModels/Security/AdminUser.cs`,
  `MyERP.Application/Services/Security/UserAdminService.cs`,
  `MyERP.Web/Modules/Admin/ViewModels/UserViewModels.cs`,
  `MyERP.Web/Modules/Admin/ViewModels/UserViewModelMappings.cs`,
  `MyERP.Web/Modules/Admin/Views/Users/Index.cshtml`,
  `tests/MyERP.UnitTests/Security/UserAdminServiceTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/AdminUsersTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/AdminUsersJourneyTests.cs`,
  `docs/SMOKE-TESTS.md`.
- Branch / commits: `agents/ui-enhancements` — `d5a5143`
  (`feat(admin): protect super admin account from activate/deactivate`), plus
  this memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx
  --no-build` passed 551 unit + 389 integration (16 Selenium skipped by
  default); `.\Scripts\Run-Selenium.ps1` passed 16/16 with 0 skipped (Pos 6,
  Crm 6, AdminUsers 1, DarkMode 1, Reports 1, MainNavProfile 1); `graphify
  update .` rebuilt the graph (5420 nodes, 14961 edges, 332 communities) and
  `graphify def SystemAccounts` / `graphify def IsSuperAdmin` /
  `graphify def SetActiveAsync` / `graphify query "super admin deactivate
  reactivate"` confirmed the new symbols and tests appear.

### 2026-12-22 — Main navbar: POS and CRM only in the Modules dropdown

- Scope: removed the separate top-level POS and CRM links from the main
  navbar, so the Modules dropdown is the single entry point for both modules
  and their feature submenus. The now-unused navbar authorization injection
  was removed, and the integration test asserts the main nav has no top-level
  `/POS` or `/CRM` links (feature links inside the dropdown are unaffected).
  Updated the AU-04 smoke checklist row.
- Key files: `MyERP.Web/Views/Shared/_Navbar.cshtml`,
  `tests/MyERP.IntegrationTests/Phase10/ProfileAndMainNavTests.cs`,
  `docs/SMOKE-TESTS.md`.
- Branch / commits: `agents/ui-enhancements` — `024eebd`
  (`feat(ui): keep POS and CRM only in the Modules dropdown`), plus this
  memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx
  --no-build` passed 551 unit + 389 integration (16 Selenium skipped by
  default); `.\Scripts\Run-Selenium.ps1 -BaseUrl http://localhost:5165` passed
  16/16 with 0 skipped (Pos 6, Crm 6, AdminUsers 1, DarkMode 1, Reports 1,
  MainNavProfile 1). Port 5165 was used because another checkout already had
  an app listening on the default 5164. `graphify update .` rebuilt the graph
  (5420 nodes, 14961 edges, 328 communities) and `graphify def
  MainNavViewComponent` / `graphify def ProfileAndMainNavTests` confirmed the
  navbar and test symbols still appear.

### 2026-12-22 — Remove Reports/Administration from Modules; super admin edit guard

- Scope: removed the Reports and Administration cards from
  `ModuleRegistry`, so the `/Modules` launcher only shows POS, CRM, and the
  coming-soon placeholders. Reports stays reachable from the Profile page
  shortcut (`/Account/Profile`) and Administration stays on `/Admin/Users`.
  The super admin (`admin@businesserp.local`) can now only be edited by
  itself: `UserAdminService.UpdateAsync` rejects updates when the target is
  the super admin and the actor id is different, returning `The super admin
  account can only be edited by itself.` The actor id flows from
  `UsersController.Edit` through `UpdateUserCommand.ActorId` and
  `UserAdminCommandHandlers` into `IUserAdminService.UpdateAsync`. The Users
  list hides the Edit action for the super admin row unless the current user
  is that super admin. Tests, the Selenium Reports journey (now opens
  `/Reports` directly), and `docs/SMOKE-TESTS.md` were updated (AD-11, RP-02).
- Key files:
  `MyERP.Infrastructure/Configurations/ModuleRegistry.cs`,
  `MyERP.Application/Commands/Security/UserAdminCommands.cs`,
  `MyERP.Application/CommandHandlers/UserAdminCommandHandlers.cs`,
  `MyERP.Application/Abstractions/Security/IUserAdminService.cs`,
  `MyERP.Application/Services/Security/UserAdminService.cs`,
  `MyERP.Web/Modules/Admin/Controllers/UsersController.cs`,
  `MyERP.Web/Modules/Admin/Views/Users/Index.cshtml`,
  `tests/MyERP.UnitTests/Security/UserAdminServiceTests.cs`,
  `tests/MyERP.UnitTests/Modules/NavigationTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/AuthorizationTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/AdminUsersTests.cs`,
  `tests/MyERP.IntegrationTests/Phase12/ReportsPagesAndAccessTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/ReportsJourneyTests.cs`,
  `docs/SMOKE-TESTS.md`.
- Branch / commits: `agents/ui-enhancements` — this feature commit and a
  memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; tests were intentionally
  not run for this request (per user instruction); `graphify update .`
  rebuilt the graph (5428 nodes, 14982 edges, 302 communities) and
  `graphify def UpdateUserCommand` / `graphify def UpdateAsync` /
  `graphify def Super_Admin_Can_Only_Be_Edited_By_Itself` /
  `graphify def Update_SuperAdmin_ByAnotherUser_IsRejected` /
  `graphify def Module_Launcher_Shows_Only_Pos_And_Crm_Cards` confirmed the
  updated symbols and tests appear.

### 2026-12-22 — Fix AdminUsers super admin edit test expectation

- Scope: `Super_Admin_Can_Only_Be_Edited_By_Itself` expected a 302 redirect
  to `/Admin/Users`, but `UsersController.Edit` re-renders the edit form
  (200 OK) with the error in the validation summary, matching the other
  edit-rejection tests. Updated the test to assert 200 OK and the error
  text in the response body.
- Key files: `tests/MyERP.IntegrationTests/Phase10/AdminUsersTests.cs`,
  `MyERP.Web/Modules/Admin/Controllers/UsersController.cs`.
- Branch / commits: `agents/ui-enhancements` — `9d756b0`.
- Verification: `dotnet test MyERP.slnx` passed (553 unit, 390 integration,
  0 failed; Selenium skipped without E2E env); `graphify update .` rebuilt
  the graph (5428 nodes, 14982 edges, 302 communities) and
  `graphify def Super_Admin_Can_Only_Be_Edited_By_Itself` found the test.

### 2026-12-23 — Azure integration: optional Microsoft Entra ID sign-in and deployment guide

- Scope: Added optional Microsoft Entra ID sign-in as an additive OpenID
  Connect external login on top of existing ASP.NET Core Identity. Disabled by
  default (`EntraId:Enabled=false`); existing local password login, local roles,
  idle timeout, lockout/deactivation, audit and authorization policies are
  unchanged. OIDC is registered only when enabled and fails fast when required
  `EntraId:*` settings are missing. Entra identities are matched to a
  pre-existing local `ApplicationUser` by unique email/UPN then persisted in
  `AspNetUserLogins`; users are never auto-provisioned and Entra role claims are
  ignored. Login page shows a conditional "Sign in with Microsoft" button;
  `AccountController.EntraLogin`/`EntraCallback` handle challenge, linking,
  sign-in, external-cookie cleanup and audit entries. Added
  `docs/AZURE-DEPLOYMENT.md` covering Azure App Service, Managed Identity,
  Entra ID app registration, Key Vault references, Azure SQL connectivity and
  migrations, security, publish/deploy, verification and troubleshooting.
  Entra External ID and Azure Service Bus are deliberately excluded (no
  external-facing role model / no asynchronous workflow); rationale documented.
  Key Vault uses App Service Key Vault references with Managed Identity, so no
  SDK package was added. Updated `docs/RUNNING.md` with local Entra user-secrets
  setup. No database schema change.
- Key files:
  `MyERP.Web/Configuration/EntraIdSettings.cs`,
  `MyERP.Web/Configuration/EntraIdAuthentication.cs`,
  `MyERP.Web/Configuration/EntraIdAccountLinker.cs`,
  `MyERP.Web/Controllers/AccountController.cs`,
  `MyERP.Web/DependencyInjection.cs`,
  `MyERP.Web/Views/Account/Login.cshtml`,
  `MyERP.Web/appsettings.json`,
  `docs/AZURE-DEPLOYMENT.md`,
  `docs/RUNNING.md`,
  `tests/MyERP.UnitTests/Security/EntraIdAccountLinkerTests.cs`,
  `tests/MyERP.UnitTests/Security/EntraIdSettingsTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/EntraIdLoginPageTests.cs`,
  `tests/MyERP.IntegrationTests/Infrastructure/EntraEnabledWebFactory.cs`,
  `tests/MyERP.IntegrationTests/Phase10/AuthFlowTests.cs`.
- Branch / commits: `agents/azure-integration` — `c8b1a00` (feature) and the
  following memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors;
  `dotnet test MyERP.slnx` passed 572 unit, 392 integration, 0 failed
  (Selenium skipped without E2E env); `.\Scripts\Run-Selenium.ps1 -BaseUrl
  http://localhost:5168` against a fresh app process passed 16/16 browser
  journeys, 0 skipped; `graphify update .` rebuilt the graph (5525 nodes,
  15221 edges, 315 communities) and `graphify def EntraIdAccountLinker`,
  `graphify def EntraIdAuthentication`, and the new integration test symbol
  were found.

### 2026-12-23 — Microsoft logo on Entra sign-in button; solution lists Azure guide

- Scope: Replaced the generic sign-in icon on the conditional “Sign in with
  Microsoft” button with the four-square Microsoft logo (inline SVG, brand
  colors) and added alignment CSS. Added `docs/AZURE-DEPLOYMENT.md` to the
  `/markdown/` folder in `MyERP.slnx`. Updated the enabled login-page
  integration test to assert the logo is rendered.
- Key files: `MyERP.Web/Views/Account/Login.cshtml`,
  `MyERP.Web/wwwroot/css/auth.css`, `MyERP.slnx`,
  `tests/MyERP.IntegrationTests/Phase10/EntraIdLoginPageTests.cs`.
- Branch / commits: `agents/azure-integration` — `3ef20d0` (feature) and the
  following memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  passed 572 unit and 392 integration, 0 failed (Selenium skipped without E2E
  env); `.\Scripts\Run-Selenium.ps1 -BaseUrl http://localhost:5168` against a
  fresh app passed 16/16, 0 skipped; `graphify update .` rebuilt the graph
  (5526 nodes, 15221 edges, 334 communities).

### 2026-12-24 — Forced session end on deactivation and fixed access expiry

- Scope: Administrators can deactivate a user (existing) and optionally set a
  fixed local-date/time access expiry (stored/compared as UTC in
  `AspNetUsers.AccessExpiresAtUtc`; blank means no fixed expiry). A deactivation
  immediately pushes `SessionEnded` over SignalR to that user's signed-in
  browsers and signs them out through the generic `/Account/SessionEnded` →
  “Session Ended” login message. A 1-second `AccessExpirySweeper` deactivates
  accounts whose expiry passed, audits `Deactivated user (access expired)`, and
  pushes the same generic sign-out; the account stays locked until an
  administrator reactivates it, which clears the expiry and lockout. Cookie
  `OnValidatePrincipal` (`AccountSessionValidator`) remains the authoritative
  backstop on every request; the browser script also checks
  `/Account/SessionStatus` when the hub connection drops. Login and Entra
  sign-in reject expired accounts. Admin forms expose the optional expiry and
  user list shows an “Access expires” column; super-admin and last-active-admin
  guards apply. Added `[IgnoreAntiforgeryToken]` to `ErrorController` so POST
  error re-execution (SignalR anonymous negotiate) returns 401 instead of 400.
- Key files:
  `MyERP.Infrastructure/Persistence/ApplicationUser.cs`,
  `MyERP.Infrastructure/Repository/UserAdminRepository.cs`,
  `MyERP.Infrastructure/Migrations/20261224015930_AddUserAccessExpiry.cs`,
  `MyERP.Application/Services/Security/UserAdminService.cs`,
  `MyERP.Application/Services/Security/AccessExpiryService.cs`,
  `MyERP.Application/Abstractions/Security/ISessionNotifier.cs`,
  `MyERP.Web/Hubs/SessionHub.cs`, `MyERP.Web/Hubs/SignalRSessionNotifier.cs`,
  `MyERP.Web/Configuration/AccountSessionValidator.cs`,
  `MyERP.Web/BackgroundServices/AccessExpirySweeper.cs`,
  `MyERP.Web/Controllers/AccountController.cs`,
  `MyERP.Web/wwwroot/js/session-monitor.js`,
  `MyERP.Web/wwwroot/lib/signalr/signalr.min.js`,
  `MyERP.Web/Modules/Admin/Views/Users/_UserForm.cshtml`,
  `tests/MyERP.UnitTests/Security/UserAdminServiceTests.cs`,
  `tests/MyERP.UnitTests/Security/AccessExpiryServiceTests.cs`,
  `tests/MyERP.IntegrationTests/Phase10/SessionExpiryTests.cs`,
  `tests/MyERP.SeleniumTests/Journeys/SessionExpiryJourneyTests.cs`.
- Branch / commits: `agents/session-expiry` — `9ea0e9b` (feature) and the
  following memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; migration applied with
  `.\Scripts\Update-Database.ps1`; `dotnet test MyERP.slnx --no-build` passed
  581 unit and 400 integration tests, 0 failed (Selenium skipped without E2E
  env); `.\Scripts\Run-Selenium.ps1` passed 18/18 browser journeys, 0 skipped
  (including the new two-browser deactivation push and expiry auto-logout
  journeys); `graphify update .` rebuilt the graph (5811 nodes, 15985 edges,
  338 communities) and `graphify def SessionHub`,
  `graphify def AccessExpirySweeper`, and `graphify def
  SessionExpiryJourneyTests` were found.

### 2026-12-25 — Per-module database schemas with fresh initial migration

- Scope: Moved the database from one flat `dbo` layout to one schema per module
  while keeping a single `ApplicationDbContext` and one migration stream.
  Added `Schemas` constants for `shared`, `admin`, `pos`, `crm`, `inventory`,
  `platform`, and reserved future modules `reports`, `purchasing`, `accounting`,
  `hr`, `payroll`, and `portal`. Every entity configuration now maps its table
  explicitly with `ToTable(...)`; Identity's seven `AspNet*` tables and
  `AuditLogs` map to `admin`, inventory stock/ledger tables map to `inventory`,
  and idempotency/seeder flags map to `platform`. `ApplicationDbContext` now
  fails fast if a MyERP entity is left without a known schema. Because this is a
  fresh project, replaced the seven historical migrations with one fresh
  `InitialCreate`, dropped/recreated the local `MyERP` database, applied the
  migration, and seeded it. Updated SQL examples in docs to use schema-qualified
  names and documented the schema map in `docs/RUNNING.md`,
  `docs/AGENTS-detail.md`, `CODE_STRUCTURE.md`, and `Scripts/README.md`.
- Key files:
  `MyERP.Infrastructure/Persistence/Schemas.cs`,
  `MyERP.Infrastructure/Persistence/ApplicationDbContext.cs`,
  `MyERP.Infrastructure/Persistence/Configurations/*`,
  `MyERP.Infrastructure/Migrations/20261225122816_InitialCreate.cs`,
  `tests/MyERP.UnitTests/Persistence/SchemaMappingTests.cs`,
  `docs/RUNNING.md`, `docs/AGENTS-detail.md`, `docs/SMOKE-TESTS.md`,
  `CODE_STRUCTURE.md`.
- Branch / commits: `agents/module-schemas` — `4552b9c` (feature) and the
  following memory commit.
- Verification: dropped/recreated `MyERP`; `.\Scripts\Update-Database.ps1`
  applied the fresh migration; `dotnet run --project MyERP.Web -- --seed`
  seeded all features; SQL check showed 8 admin, 8 crm, 2 inventory, 2 platform,
  9 pos, 5 shared tables, with only `__EFMigrationsHistory` in `dbo`;
  `dotnet ef migrations has-pending-model-changes` reported no pending changes;
  `dotnet build MyERP.slnx` succeeded; `dotnet test MyERP.slnx` passed 583 unit
  and 400 integration tests, 0 failed (Selenium skipped without E2E env);
  `.\Scripts\Run-Selenium.ps1` passed 18/18 browser journeys, 0 skipped;
  `graphify update .` rebuilt the graph (5802 nodes, 15871 edges, 349
  communities) and `graphify def Schemas` plus
  `graphify def SchemaMappingTests` were found.

Phase (15) End

### 2026-12-27 — Phase 16 stabilization: void guard, stock concurrency, business time, indexes

- Scope: Ported the Phase 16 stabilization work from the scaffold.
  **T1:** a sale with returns can no longer be voided, because returned items
  are already restocked and refunded. `SaleDomainService.EnsureSaleCanBeVoidedAsync`
  checks `ISaleReturnRepository.HasReturnsAsync`; `VoidSaleCommand` enforces it
  before changing stock/status. Sale details carries `HasReturns`, hides the
  Void form, and shows “Has returns — can't be voided” while keeping Process
  Return. **T2:** `Inventory.QuantityOnHand` is an optimistic concurrency token;
  `GenericRepository.CommitAsync` translates `DbUpdateConcurrencyException`
  into `ConcurrencyConflictException`. Checkout, return, and void retry the
  whole attempt up to 3 times from fresh tracked data after
  `IChangeTrackerResetter.ResetForRetry()`, which clears the `DbContext`
  tracker but preserves staged `IdempotencyRecord` rows so the winning attempt
  commits the key. Exhausted retries return “Stock changed while you were
  working. Refresh and try again.”; manual stock adjustments do not retry and
  return “Stock changed while you were editing. Refresh and try again.”
  **T5:** added `BusinessTime` in `MyERP.Domain.Common` (default `Asia/Manila`,
  configurable with `Application:TimeZoneId`, configured at startup) and
  replaced server-local/UTC-date logic for today/ranges across Domain,
  Infrastructure, Seeding, and Web. Stored moments remain UTC; calendar-local
  fields stay as entered; POS/CRM/Admin views show UTC timestamps on the
  business clock. “Today's sales” on the POS dashboard is now the Manila day.
  **T9:** added indexes on `Sales.SaleDate`, `Leads.AssignedTo`,
  `Opportunities.AssignedTo`, `Activities.AssignedTo`, and
  `FollowUps.AssignedTo` with migration `20261227115225_AddPhase16Indexes`.
- Key files:
  `MyERP.Domain/Common/BusinessTime.cs`,
  `MyERP.Domain/Services/SaleDomainService.cs`,
  `MyERP.Domain/ValueObjects/ReportPeriod.cs`,
  `MyERP.Domain/Entities/FollowUp.cs`,
  `MyERP.Application/Common/ConcurrencyConflictException.cs`,
  `MyERP.Application/Abstractions/IChangeTrackerResetter.cs`,
  `MyERP.Application/CommandHandlers/SaleCommandHandlers.cs`,
  `MyERP.Application/CommandHandlers/InventoryCommandHandlers.cs`,
  `MyERP.Infrastructure/Persistence/ChangeTrackerResetter.cs`,
  `MyERP.Infrastructure/Persistence/Configurations/InventoryConfiguration.cs`,
  `MyERP.Infrastructure/Persistence/Configurations/*Configuration.cs`,
  `MyERP.Infrastructure/Migrations/20261227115225_AddPhase16Indexes.cs`,
  `MyERP.Infrastructure/Repository/GenericRepository.cs`,
  `MyERP.Web/Program.cs`, `MyERP.Web/appsettings.json`,
  `MyERP.Web/Modules/POS/Views/Sales/Details.cshtml`,
  `tests/MyERP.UnitTests/Common/BusinessTimeTests.cs`,
  `tests/MyERP.UnitTests/Persistence/ChangeTrackerResetterTests.cs`,
  `tests/MyERP.UnitTests/Persistence/SchemaMappingTests.cs`,
  `tests/MyERP.UnitTests/Services/SaleDomainServiceTests.cs`,
  `tests/MyERP.UnitTests/Handlers/SaleCommandHandlersTests.cs`,
  `tests/MyERP.UnitTests/Handlers/InventoryCommandHandlersTests.cs`,
  `tests/MyERP.IntegrationTests/Phase5/ReturnsTests.cs`.
- Branch / commits: `agents/phase16-stabilization` — `98b4fc6`
  (void guard + stock concurrency), `5067fad` (business time), `6ed0f5d`
  (indexes), and the following memory commit.
- Verification: `dotnet build MyERP.slnx` 0 errors; `dotnet test MyERP.slnx`
  passed 608 unit and 401 integration tests, 0 failed (Selenium skipped without
  E2E env); `.\Scripts\Run-Selenium.ps1 -SkipBuild` passed 18/18 browser
  journeys, 0 skipped; `.\Scripts\Update-Database.ps1` applied
  `AddPhase16Indexes`; seeding twice added 0 rows; `dotnet ef migrations
  has-pending-model-changes` reported no pending changes; `graphify update .`
  rebuilt the graph (5934 nodes, 16123 edges, 352 communities) and
  `graphify def BusinessTime`, `graphify def ChangeTrackerResetter`,
  `graphify def ConcurrencyConflictException`,
  `graphify def EnsureSaleCanBeVoidedAsync`, and
  `graphify def BusinessTimeTests` were found.

Phase (16) End

### 2026-12-29 — Windows Server 2022 / IIS deployment guide (staging first)

- Scope: Added a guide-only, milestone-based deployment guide for Windows
  Server 2022 + IIS. Covers server preparation, first Staging deployment,
  Deploy/Rollback PowerShell script templates, `/health` endpoint prerequisite,
  security (HTTPS, secrets, SQL least privilege, Data Protection, backups),
  GitHub Actions with protected `production` environment, and Staging
  acceptance followed by read-only Production validation. Staging is deployed
  and fully tested first; Production receives no test runs, seeded data or
  test transactions. Production first-Administrator provisioning is documented
  as an open go-live gate because `--seed` is refused in Production. No scripts,
  application code or workflow files were added or changed.
- Key files: `docs/IIS-DEPLOYMENT.md`, `docs/RUNNING.md`, `MyERP.slnx`.
- Branch / commits: `agents/iis-deployment-guide` — `38df2e0` (guide), `661e36e`
  (memory), and the following slnx/memory commit.
- Verification: all 23 PowerShell code blocks in the guide parsed with no
  syntax errors via the PowerShell AST parser; `graphify update .` rebuilt the
  graph (5986 nodes, 16178 edges, 347 communities) and
  `graphify query "Windows Server 2022 IIS deployment milestones staging production"`
  surfaced `docs/IIS-DEPLOYMENT.md` nodes.

### 2026-12-29 — IIS guide: SQL Server Express and Production steps per milestone

- Scope: Updated `docs/IIS-DEPLOYMENT.md` to use SQL Server Express for both
  Staging and Production (10 GB per-database limit, no SQL Server Agent so
  backups run via Windows Task Scheduler + `sqlcmd`, no backup compression,
  fixed TCP port, distinct per-environment server logins), removed
  `WITH COMPRESSION` from the deploy script template, and added Production
  deployment/configuration steps after the Staging gate in Milestones 2–6.
  Testing and drills remain Staging-only; Production gets read-only
  verification only. Added Express troubleshooting and config notes.
- Key files: `docs/IIS-DEPLOYMENT.md`.
- Branch / commits: `agents/iis-deployment-guide` — `197f3d1` and the following
  memory commit.
- Verification: 28 PowerShell code blocks parsed with 0 syntax errors; 58 code
  fences balanced; both JSON config blocks valid; `graphify update .` refreshed
  the graph.

### 2026-12-29 — IIS guide: mandatory Production promotion each milestone

- Scope: Clarified and enforced the promotion rule in `docs/IIS-DEPLOYMENT.md`:
  Milestones 2–6 each end with a mandatory Promote to Production step after the
  Staging gate, with explicit Production promotion sections/titles and exit-gate
  items (deploy in 2, health/automation in 3, security configuration in 4,
  workflow in 5, accepted release/validation in 6). Production remains
  read-only verification only; tests/drills stay on Staging.
- Key files: `docs/IIS-DEPLOYMENT.md`.
- Branch / commits: `agents/iis-deployment-guide` — `c733665` and the following
  memory commit.
- Verification: 58 code fences balanced; 28 PowerShell code blocks parsed with
  0 syntax errors.

### 2026-12-29 — One-time Production administrator bootstrap command

- Scope: Added `--bootstrap-admin` to `Program.Main`. It is allowed only when
  `ASPNETCORE_ENVIRONMENT=Production`, exits without starting the web host, and
  calls `AdminBootstrapper` to create the five Identity roles and one
  `Administrator` only when the database has no users. Email comes from
  `Bootstrap:AdminEmail` (default `admin@businesserp.local`, which is the
  protected super admin) and the one-time password from
  `Bootstrap:AdminPassword` / `Bootstrap__AdminPassword`; passwords are never
  logged. It creates no demo data, `SeederFlags` or other seed output, refuses
  an existing user or missing/invalid password, and removes a half-created user
  if role assignment fails. Updated `docs/IIS-DEPLOYMENT.md` Milestone 6 to
  replace the open go-live gate with the bootstrap procedure, and documented the
  command in `docs/RUNNING.md`.
- Key files: `MyERP.Infrastructure/Seeding/AdminBootstrapper.cs`,
  `MyERP.Web/Program.cs`, `MyERP.Web/DependencyInjection.cs`,
  `tests/MyERP.IntegrationTests/Phase10/ProductionBootstrapTests.cs`,
  `docs/IIS-DEPLOYMENT.md`, `docs/RUNNING.md`.
- Branch / commits: `agents/iis-deployment-guide` — `7c76313` and the following
  memory commit.
- Verification: `dotnet build MyERP.slnx` succeeded with 0 errors;
  `dotnet test MyERP.slnx` passed 608 unit + 406 integration tests;
  `.\Scripts\Run-Selenium.ps1 -BaseUrl http://localhost:5999 -SkipBuild` passed
  18/18 with 0 skipped; manual Development `--bootstrap-admin` run exited 1 with
  the Production-only warning; 29 PowerShell blocks and 58 fences in the guide
  parsed/balanced; `graphify update .` rebuilt the graph (6013 nodes, 16257
  edges, 343 communities) and `graphify def AdminBootstrapper` /
  `BootstrapAsync` resolved the new service.

### 2026-12-29 — IIS guide: Milestone 2 bootstrap copy and command labels

- Scope: Added the one-time “First Production Administrator bootstrap” copy to
  Milestone 2 (new section 2.10), moved the Milestone 2 exit gate to 2.11, and
  updated cross-references (comparison table, 2.9 step 6, 4.6 checklist, 6.2
  prerequisite/step 2, 6.4 exit gate). Milestone 6 now states the bootstrap was
  performed in 2.10 and must not be rerun (its procedure remains only as a
  fallback if 2.10 was deferred). Added a command-label legend and labeled
  every code block: PowerShell, SQL Server / SSMS (or `sqlcmd`), or file content
  (JSON/C#/YAML).
- Key files: `docs/IIS-DEPLOYMENT.md`.
- Branch / commits: `agents/iis-deployment-guide` — `96482da` and the following
  memory commit.
- Verification: docs-only; 36 opening fences all labeled and 72 fences balanced;
  30 PowerShell blocks parsed with 0 syntax errors.

### 2026-12-30 — IIS guide: manual update before Milestone 3 and optional Entra ID

- Scope: Added `docs/IIS-DEPLOYMENT.md` section “Updating the app after
  Milestone 2, before Milestone 3 (manual)” for the scenario where Milestone 2
  is complete but Milestone 3 (`/health`, `Deploy-MyERP.ps1`) is not started:
  build/publish the update, manually stage/backup/migrate/switch/verify on
  Staging first, then promote the same artifact to Production with backup,
  migrations, read-only verification, rollback and backup restore guidance.
  Added the optional “Microsoft Entra ID sign-in (disabled by default)” section
  covering IIS feasibility, no Azure subscription requirement, Entra tenant/app
  registration setup, redirect URIs, config JSON, Staging verification, and
  Production enablement; kept `"EntraId": { "Enabled": false }` for now and
  linked it from 2.2, Appendix A, and `docs/RUNNING.md`. Added Entra
  troubleshooting rows to Appendix E.
- Key files: `docs/IIS-DEPLOYMENT.md`, `docs/RUNNING.md`.
- Branch / commits: `agents/iis-deployment-guide` — `f8caedd` and the following
  memory commit.
- Verification: docs-only; 49 opening fences all labeled and 98 fences balanced;
  41 PowerShell blocks parsed with 0 syntax errors; `EntraId` JSON excerpt
  parsed as valid.

### 2026-12-30 — IIS guide: separate Production server and SQL host

- Scope: Updated `docs/IIS-DEPLOYMENT.md` for Staging and Production on separate
  Windows Server 2022/IIS servers (`<STAGING_SERVER>`, `<PROD_SERVER>`) and
  separate SQL Express hosts (`<STAGING_SQL_SERVER>`, `<PROD_SQL_SERVER>`):
  added the two-server/placeholder model and comparison table, made Milestone 1
  Staging-server preparation explicit with Production server preparation in 2.9,
  scoped all Milestone 2–6 commands/promotions to the named server, updated the
  manual pre-Milestone-3 update path (artifact copied to both servers, Production
  repo checkout/commands on `<PROD_SERVER>`), pointed bootstrap 2.10 and 6.2 at
  `<PROD_SERVER>`, updated backups/ACL/Data Protection/Entra guidance per server,
  and added separate GitHub self-hosted runners/labels (`myerp-iis-staging` on
  Staging, `myerp-iis-production` on Production) with matching workflow jobs,
  rollback guidance and troubleshooting. No application code changes.
- Key files: `docs/IIS-DEPLOYMENT.md`.
- Branch / commits: `agents/iis-deployment-guide` — docs commit and following
  memory commit (see branch history).
- Verification: docs-only; 50 opening fences all labeled and 100 fences balanced;
  42 PowerShell blocks parsed with 0 syntax errors; JSON config blocks valid
  (Entra excerpt remains a JSON fragment); `git diff --check` clean;
  `graphify update .` run.

### 2026-12-30 — IIS guide: DNS setup and Staging lab IP

- Scope: Added a “DNS setup” subsection under Milestone 1.1 in
  `docs/IIS-DEPLOYMENT.md` with hostname choices (`staging.myerp.local` /
  `erp.myerp.local`), Staging lab server details (`WIN-NNLTGBN1GPC`,
  `192.168.125.206`, gateway `192.168.125.1`, DHCP/private-IP/VirtualBox-NAT
  cautions), internal Windows DNS A-record commands, hosts-file fallback,
  public DNS/NAT guidance (never publish the private IP), certificate/binding
  notes, and DNS verification commands. Updated placeholder examples to use
  `staging.myerp.local` / `erp.myerp.local`; Production remains on its own
  separate server/IP.
- Key files: `docs/IIS-DEPLOYMENT.md`.
- Branch / commits: `agents/iis-deployment-guide` — docs commit and following
  memory commit (see branch history).
- Verification: docs-only; 53 opening fences all labeled and 106 fences
  balanced; 44 PowerShell blocks parsed with 0 syntax errors; JSON config blocks
  valid (Entra excerpt validated as a wrapped fragment); `git diff --check`
  clean; `graphify update .` run.

## Entry template

```markdown
### YYYY-MM-DD — <task or feature>

- Scope: <what changed and why>
- Key files: <paths a reader should open first>
- Branch / commits: <agents/... and hashes>
- Verification: <commands run and their result>

Phase (<n>) End
```
