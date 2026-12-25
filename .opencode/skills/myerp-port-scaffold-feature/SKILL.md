---
name: MyERP Scaffold Feature Porting
description: Use when porting a feature from the BusinessERP tutorial scaffold into MyERP — turning a scaffold controller/service page into MyERP's CQRS layering, module views, idempotent commands, seeders, and smoke checks.
---

# Porting a scaffold feature into MyERP

The scaffold (`D:\projects\tutorials\scaffold\BusinessERP\...`) and MyERP implement the same UI, but not the same
internals. The scaffold puts logic in controllers/services with `DbContext` mixed in. MyERP keeps it in layers:

```
Domain entity rules  ->  Application command/query + handler  ->  Infrastructure repository  ->  thin Web controller -> view
```

Port the **behaviour**, not the code shape. Never copy a scaffold controller or service wholesale.

## 0. Decide the scope first

1. List the scaffold pages/actions for the phase you are porting (for example Phase 4: Products, Inventory, Dashboard).
2. Make sure the knowledge graph is current if code changed since the last graph build: run `graphify update .` (AST-only). Then search MyERP for an existing equivalent before writing anything:
   - `grep "class <Name>Controller" MyERP.Web`
   - `grep "class <Name>" MyERP.Domain/Entities MyERP.Application/ReadModels`
   - graphify: `graphify def <Name>Controller` and `graphify query "<feature> controller handler repository"` (see the graphify rules in `AGENTS.md`)
3. Keep anything already implemented (for example Categories) untouched. Only fill genuine gaps.
4. Note which parts of the scaffold are placeholders (Terminal, Sales, Payments, Returns, most CRM). Leave those as
   MyERP placeholders — do not invent behaviour the scaffold does not have.
5. Read one existing vertical slice end to end before coding. Categories is the canonical example:
   - `MyERP.Web/Modules/POS/Controllers/CategoriesController.cs`
   - `MyERP.Application/CommandHandlers/CategoryCommandHandlers.cs`
   - `MyERP.Infrastructure/Repository/CategoryRepository.cs`
   - `MyERP.Infrastructure/Repository/CategoryQueryRepository.cs`

## 1. Domain layer (`MyERP.Domain`)

| Scaffold pattern | MyERP replacement |
|---|---|
| public setters / `new Product { ... }` | `private` setters + `static Create(...)` + `Update(...)` |
| validation in controller/service | rules inside the entity (and a `*DomainService` for cross-record rules) |
| `throw new Exception("...")` | `throw new DomainException(ErrorKind.Validation \| Conflict \| NotFound, "...")` |
| status flags toggled inline | intent methods: `Deactivate()`, `Activate()`, `ApplyDelta()` |

Rules of thumb:

- Length/range checks and trimming belong in the entity's `SetDetails`-style private method.
- Uniqueness and FK existence belong in a `*DomainService` in `MyERP.Domain/Services` (example:
  `ProductDomainService.EnsureSkuIsAvailableAsync`).
- Keep `const` limits on the entity (`Product.SkuMaxLength`) and reuse them in DTOs and view models; do not repeat
  magic numbers.
- If a set of allowed values appears only in the UI, add an enum under `MyERP.Domain/Enums` (example:
  `StockAdjustmentMode`).
- Business collections that must be created with the aggregate get a factory (`Inventory.CreateFor(product)`).

## 2. Application layer (`MyERP.Application`)

Create one file per concern, following the Categories layout:

| Artefact | Location | Notes |
|---|---|---|
| request DTO | `Dtos/<Feature>/<Feature>RequestDto.cs` | Data-annotation attributes for form validation |
| command(s) | `Commands/<Feature>/` | `sealed record`; `ICommand` |
| query(ies) | `Queries/<Feature>/` | `sealed record`; `IQuery<TResponse>` |
| read model(s) | `ReadModels/<Feature>/` | Flat class the screens need; no navigation properties |
| query repository interface | `Queries/<Feature>/I<Feature>QueryRepository.cs` | Application owns the read contract |
| command handler | `CommandHandlers/<Feature>CommandHandlers.cs` | One class, one `Handle` per command |
| query handler | `QueryHandlers/<Feature>QueryHandlers.cs` | One class, one `Handle` per query |

Handler rules:

- Get the aggregate through the write repository (`GetByIdAsync`), return `Result.NotFound` when null.
- Wrap domain calls in `try { ... } catch (DomainException ex) { return Result.Failure(ex); }`.
- Stage with `AddAsync` / `UpdateAsync`, then `CommitAsync()` **once**.
- Never project read models in a handler; delegate to `I*QueryRepository`.
- No `DbContext` in Application.

Idempotency (see `docs/CQRS.md` and the `myerp-debug-idempotency` skill):

- Add `IIdempotentCommand` + `Guid IdempotencyKey` to commands that create a row or move a balance. Do **not** add it
  to update/activate/deactivate commands — they converge to the same state.
- `IdempotencyBehavior` only intercepts commands that return exactly `Result`. A `Result<T>` command is not covered.
- The key commits with the business data in the same `CommitAsync()`.

## 3. Infrastructure layer (`MyERP.Infrastructure`)

| Artefact | Location | Notes |
|---|---|---|
| write repository | `Repository/<Feature>Repository.cs` | `GenericRepository<T>` + domain interface; tracked reads |
| read repository | `Repository/<Feature>QueryRepository.cs` | `AsNoTracking()` + `Select(...)` straight into the read model |
| EF configuration | `Persistence/Configurations/<Entity>Configuration.cs` | Only if not already present |
| seeder | `Seeding/<Feature>Seeder.cs` | `ISeeder`, unique `Feature`, sensible `Order` |

Details that matter:

- Do not register repositories in DI. Scrutor registers `*Repository`, `*Service`, `*DomainService`, and `ISeeder` by
  name convention when `AddInfrastructureLayer` / `AddApplicationLayer` runs.
- Query repositories start from the table the screen lists and left-join optional companions, so a missing companion
  row renders as zero instead of hiding the parent (example: `InventoryQueryRepository` starts from `Products`).
- Add `DbSet<T>` to `ApplicationDbContext` and an `IEntityTypeConfiguration<T>` for every new entity.
- Only create a migration when the model actually changed:
  `dotnet ef migrations has-pending-model-changes --project MyERP.Infrastructure --startup-project MyERP.Web`.
  If it reports no changes, no migration is needed.
- Seeders must be idempotent. Check existence before inserting, and prefer the entity factory so seeded rows obey the
  same rules as user input.
- If existing rows need a companion row (for example inventory for previously seeded products), add a separate
  backfill seeder with a later `Order` instead of mutating the old seeder.

## 4. Web layer (`MyERP.Web/Modules/<Module>`)

| Artefact | Location | Notes |
|---|---|---|
| controller | `Controllers/<Feature>Controller.cs` | absolute route, `ISender` only, no EF |
| view model | `ViewModels/<Feature>/` | list row, index, form, plus one mapping class |
| list view | `Views/<Feature>/Index.cshtml` | copy layout/classes from the Categories pages |
| form view | `Views/<Feature>/Create.cshtml`, `Edit.cshtml`, `_<Feature>Form.cshtml` | partial shared by Create/Edit |

Controller rules:

- `[Route("/POS/<Feature>")]`, `[HttpGet("")]` for Index, `[HttpGet("Create")]`, `[HttpGet("Edit/{id:int}")]`.
- Reads always go through a query (`sender.Send(new Get...Query(...))`); writes bind a request DTO and send a command.
- Map `Result.Kind == ErrorKind.NotFound` to `NotFound()`; otherwise `this.AddResultError(result.Kind, result.Error)`
  and re-show the form with the submitted values.
- Use `this.SetFlashMessage(result, "...")` for redirect actions.
- Keep one static `*ViewModelMappings` class; it is the only place that builds view models.

View rules (these differ from the scaffold and break silently if copied):

- Do **not** set `Layout = "~/Views/Shared/_POSLayout.cshtml"` and do **not** use explicit partial paths for module
  views. `Modules/<Module>/Views/_ViewStart.cshtml` selects the module layout, and the view-location expander finds the
  module folder. See the `myerp-debug-razor-views` skill.
- Use `<partial name="_ValidationScriptsPartial" />`, not `_ValidationScripts`.
- Validation scripts are already loaded globally in `Views/Shared/_Layout.cshtml`, and the POS/CRM module layouts do
  not render a `Scripts` section. Do **not** add `@section Scripts { ... }` to a module view — it throws
  `The following sections have been defined but have not been rendered by the page`. Only `Styles` is rendered there.
- Confirmation dialogs: use `data-confirm-message` / `data-confirm-text` on the `<form>` (handled by `wwwroot/js/site.js`),
  not the scaffold's `data-confirm-modal`.
- Submit-once: `data-submit-once` on the form plus a hidden `<input type="hidden" name="IdempotencyKey" ...>`
  (write it manually, not with `asp-for`, so a re-render keeps the issued key).
- Create pages issue `Guid.NewGuid()`; keep the same key when re-showing the form after an error.
- Put feature-specific CSS in `wwwroot/css/pos.css`; reuse `module-page-header`, `stat-card`, `data-table-card`,
  `status-pill` classes instead of inventing styles.
- New navigable page? Add it to `MyERP.Infrastructure/Configurations/POSNavigation.cs` (or `CRMNavigation.cs`).

## 5. Dashboard porting

Scaffold dashboards are hardcoded numbers. Replace with a query:

1. `Queries/Dashboard/Get<Module>DashboardQuery.cs` + a `*QueryRepository` interface.
2. `ReadModels/Dashboard/<Name>ReadModel.cs`.
3. Infrastructure query that computes each tile in SQL (`Count`, `Sum`), with filters that match the business meaning:
   UTC day boundaries for "today", exclude `SaleStatus.Voided`, count only active products.
4. A mapping class that turns the read model into the existing `ModuleDashboardPageViewModel`
   (`Modules/Module/ViewModels`) so the module's dashboard view does not change.

## 6. Tests, then verify (both required)

A port is not finished until the feature has tests and the knowledge graph has been refreshed. Before verifying, add:

- unit tests for the new entity rules / domain service / handler in `tests/MyERP.UnitTests`;
- integration tests for every new route, form, and JSON endpoint in the matching
  `tests/MyERP.IntegrationTests/Phase<N>` folder (create, duplicate rejection,
  idempotent replay, edit, activate/deactivate, stock limits);
- a Selenium read-only check for a new navigable page, and a gated write journey
  only if it is stable and uses unique data.

See `docs/TESTING.md` and the `myerp-add-tests` skill.

Then, in this order:

```powershell
dotnet build MyERP.slnx
dotnet test MyERP.slnx                            # Selenium skipped unless MYERP_E2E=1
dotnet run --project MyERP.Web -- --seed          # run twice: second run must add 0 rows
dotnet ef migrations has-pending-model-changes --project MyERP.Infrastructure --startup-project MyERP.Web
```

Then start the app (`dotnet run --project MyERP.Web`, ports 7025/5164) and:

- `.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild` — all routes PASS.
- Walk the write paths in `docs/SMOKE-TESTS.md` for the feature: create, duplicate rejection, edit, deactivate/activate,
  and (for stock) add/remove/over-remove/set plus idempotent double-submit.
- Re-check the previously working feature (Categories) — porting must not change its routes, validation, or seeding.

Finally, refresh and verify the graph before reporting the port done:

```powershell
graphify update .
graphify def <Feature>Controller   # or another new symbol; confirms the feature is indexed
```

- If the feature also added or changed docs, run `/graphify --update` to refresh semantic document nodes.
- Do not report the port complete until the update succeeds and the new controller/handler appears in the graph.

## 7. Pitfalls seen in this repo

| Pitfall | Symptom | Fix |
|---|---|---|
| copying scaffold `Layout = ...` into a module view | page renders without sidebar/layout | rely on module `_ViewStart` |
| `_ValidationScripts` partial name | client validation silently missing | use `_ValidationScriptsPartial` |
| `data-confirm-modal` | confirm dialog does nothing | use `data-confirm-message` on the form |
| `asp-for` on the idempotency key | re-rendered form reuses a consumed key | manual hidden input bound to the model value |
| `Result<T>` on an idempotent command | behavior never runs, duplicates possible | return `Result` and fetch data separately |
| clamping stock instead of rejecting | ledger sum no longer matches balance | reject the over-removal |
| inventory list starting from `Inventory` | products without a stock row disappear | start from `Products` + left join |
| adding a manual DI registration | duplicate/odd resolution | rely on Scrutor naming conventions |
| new entity without `DbSet`/configuration | `Invalid object name` | add both, then migrate |
| non-idempotent seeder | duplicate rows on second `--seed` | existence check per row |

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
