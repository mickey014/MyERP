# AGENTS detail

Full reference behind `AGENTS.md`. `AGENTS.md` is injected into every request, so it
only carries hard rules and commands. Read this file when you need the reasoning,
the wiring, or the non-obvious conventions.

## Repository

- .NET 10 MVC app in `MyERP.slnx`: `MyERP.Domain` → `MyERP.Application` →
  `MyERP.Infrastructure` → `MyERP.Web`.
- `MyERP.Web` is the only startup/host project. `Scripts/Scripts.csproj` only carries
  the PowerShell migration scripts into the solution; it has no code.
- Tests live in `tests/MyERP.UnitTests`, `tests/MyERP.IntegrationTests`, and
  `tests/MyERP.SeleniumTests`. There is still no CI, lint, or formatter. Verify
  with `dotnet build MyERP.slnx` and `dotnet test MyERP.slnx` (Selenium is
  skipped unless `MYERP_E2E=1` + `MYERP_E2E_WRITES=1`; run the real-data gate
  with `.\Scripts\Run-Selenium.ps1`). Guide: `docs/TESTING.md`.
- See `CODE_STRUCTURE.md` for the detailed project and module map, and `docs/CQRS.md`
  for the request flow.

## Git

Branch model:

- `kirk/*` — the user's branches, including `kirk/agents-review`, the branch the user
  reads and runs. Agents never checkout, commit, merge, rebase, or push these.
- `phase1-5` and earlier — history. Never write to them either.
- `agents/<feature>` — one branch per feature, cut from the latest
  `origin/kirk/agents-review`. Agents commit and push here.

Agent workflow on an `agents/*` branch:

```powershell
git fetch origin
git switch -c agents/<feature> origin/kirk/agents-review
git add -A
git commit -m "feat(<module>): <what>"
git push -u origin agents/<feature>
```

One commit per logical change, never `--amend` a pushed commit, never `git merge`,
never `git rebase`, never push anything except `agents/*`. Never touch `main`,
`development`, `staging`, or `uat`. When the feature is done, report the branch
name, commit hashes, a one-line diff summary, and the merge command the user should
run (`git merge --no-ff agents/<feature>` on `kirk/agents-review`).

Anywhere else — i.e. no `agents/*` branch checked out — the old rule stands: do not
run `git add` or `git commit`; suggest a commit message and let the user run it.

Agents work in a separate worktree, `..\MyERP-agents`, so the user's checkout stays
put:

```powershell
git worktree add --detach ..\MyERP-agents origin/kirk/agents-review
git worktree list
git worktree remove ..\MyERP-agents        # when the folder is no longer needed
```

Because `MyERP.Web` has a fixed `UserSecretsId`, both worktrees resolve the same
`ConnectionStrings:DefaultConnection`. Point the agents worktree at its own database
before running the app or migrations:

```powershell
$env:ConnectionStrings__DefaultConnection = "<same server>;Database=MyERP_Agents;..."
dotnet run --project MyERP.Web                  # https://localhost:7025
dotnet run --project MyERP.Web -- --urls "https://localhost:7125;http://localhost:5264"
```

## Commands (run from the repo root)

- Build: `dotnet build MyERP.slnx`
- Quiet build (preferred when iterating):
  `dotnet build MyERP.slnx -v q -nologo 2>&1 | Select-String "error|warning"`
- Run: `dotnet run --project MyERP.Web` (profile `development`;
  https://localhost:7025, http://localhost:5164)
- Smoke test (read-only routes; app must be running):
  `.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild`
  - Manual Phase 1–4 checklist, including write paths and SQL checks:
    `docs/SMOKE-TESTS.md`
- Tests: `dotnet test MyERP.slnx` (or one project at a time).
  - Unit: `dotnet test tests/MyERP.UnitTests/MyERP.UnitTests.csproj`
  - Integration: `dotnet test tests/MyERP.IntegrationTests/MyERP.IntegrationTests.csproj`
  - Selenium: `.\Scripts\Run-Selenium.ps1` — seeds, starts the app, and fails on
    any skip; expect 10 passed, 0 skipped. The journeys create real records, so
    both `MYERP_E2E=1` and `MYERP_E2E_WRITES=1` are required.
  - Details and environment variables: `docs/TESTING.md`.
- Seed: `dotnet run --project MyERP.Web --launch-profile seeder` or
  `dotnet run --project MyERP.Web -- --seed`
  - Seeding is allowed only in Development/Staging. Seeder features are
    enabled/disabled via `SeederFlags` rows.
- Migrations use `dotnet-ef` 10.0.12 and target Infrastructure with Web as the
  startup project:
  - `.\Scripts\Add-Migration.ps1 -Name <Name>` — the parameter is `-Name`;
    `Scripts/README.md` incorrectly shows `-MigrationName`
  - `.\Scripts\Update-Database.ps1`
  - `.\Scripts\List-Migrations.ps1`
  - `.\Scripts\Remove-Migration.ps1`
- Connection string: `ConnectionStrings:DefaultConnection` in `MyERP.Web` user
  secrets. `appsettings.json` is intentionally empty; the app fails at startup
  until this is configured.

## Architecture and conventions

- CQRS via MediatR: `Commands/<Feature>` + `CommandHandlers/<Feature>CommandHandlers`
  (one class, multiple `Handle` overloads), `Queries/...` + `QueryHandlers/...`,
  read models in `ReadModels/`. See `docs/CQRS.md` for the flow.
- Commands return `Result`/`Result<T>`; queries return read models only. Business
  rules belong on entities or domain services; handlers orchestrate and call
  `CommitAsync()` once. Controllers stay thin adapters.
- Reads use `*QueryRepository` classes projecting `AsNoTracking()` rows directly
  into read models. Writes use `*Repository`/`IGenericRepository`; handlers stage
  the aggregate with `AddAsync` / `UpdateAsync` / `DeleteAsync` and call
  `CommitAsync()` once.
- DI is convention-based: `*Repository`, `*Service`, `*DomainService`, and `ISeeder`
  are auto-registered by Scrutor; MediatR handlers by `AddApplicationMessaging()`.
  Do not add manual registrations for those suffixes — a hand registration usually
  hides a naming or assembly problem instead of fixing it.
- `Program.cs` wires layers through `AddPresentationLayer` (AutoMapper + Identity),
  `AddInfrastructureLayer` (MVC/Razor, repositories, seeders), and
  `AddApplicationLayer` (MediatR, application/domain services).
- EF configurations are `IEntityTypeConfiguration<T>` classes in Infrastructure,
  auto-discovered by `ApplicationDbContext`. Global conventions map every `decimal`
  to `(18,2)` and `DateTime` to `datetime2`. Add a `DbSet` + configuration for each
  new entity, then create a migration.
- The database uses one schema per module, declared in
  `MyERP.Infrastructure/Persistence/Schemas.cs`. Every entity configuration must
  call `builder.ToTable("TableName", Schemas.<Module>)`; `ApplicationDbContext`
  throws at model-build time if a MyERP entity has no known schema. Current
  mapping: `shared` (Customers, contacts, notes, tags), `admin` (Identity tables
  + AuditLogs), `pos`, `crm`, `inventory` (Inventory + InventoryTransactions),
  `platform` (IdempotencyRecords, SeederFlags). `reports` has no tables;
  `purchasing`, `accounting`, `hr`, `payroll`, and `portal` are reserved.
  `__EFMigrationsHistory` stays in `dbo`. Qualify manual SQL with the schema.
- MediatR is pinned to 12.5.0 (last Apache-2.0 release); do not upgrade to 13+
  without a licensing review.
- Idempotent create pattern (see `POS/Categories`): the command implements
  `IIdempotentCommand`; the form posts a hidden `IdempotencyKey` and uses
  `data-submit-once`. The key commits with the business data and is not consumed
  when the command fails.

## Web modules

- POS/CRM code lives under `MyERP.Web/Modules/<Module>/Controllers` and uses
  absolute attribute routes (for example `/POS/Categories`, `/CRM/Leads`); MVC
  Areas are not used.
- Views resolve from `Modules/<Module>/Views/{Controller}/{Action}.cshtml` and
  `Modules/<Module>/Views/Shared`. The module is inferred from the
  `...Modules.<Module>...` namespace or `[Module("Name")]`. Each module's
  `_ViewStart.cshtml` selects its layout. Do not put module views in the root
  `Views/` folder.
- Sidebar configuration: `MyERP.Infrastructure/Configurations/POSNavigation.cs` and
  `CRMNavigation.cs`. Module cards: `ModuleRegistry.cs`. Sidebar view components:
  `MyERP.Web/ViewComponents`.

## Debugging skills

Project-local OpenCode skills live in `.opencode/skills/`. Load the matching one
before debugging rather than re-deriving the rules above:

| Skill | Covers |
|---|---|
| `myerp-debug-startup` | connection string, ports, `--seed` guard |
| `myerp-debug-cqrs-di` | handler resolution, Scrutor conventions, `Result` mapping |
| `myerp-debug-razor-views` | module view location, layouts, imports |
| `myerp-debug-ui-styling` | layout CSS chain, CDN assets, dark mode, responsive/print styling |
| `myerp-debug-ui-scripts` | script load order, Bootstrap/jQuery, validation, confirm/submit-once, Terminal JS, idle timeout |
| `myerp-debug-ui-access` | role/policy visibility: navbar, sidebars, module cards, AccessDenied/403 |
| `myerp-debug-ef-migrations` | schema drift, `dotnet ef` |
| `myerp-debug-seeding` | `SeederFlags`, `--seed` |
| `myerp-debug-idempotency` | `IdempotencyBehavior`, key reuse |
| `myerp-port-scaffold-feature` | porting from the BusinessERP tutorial scaffold: layer-by-layer mapping, view/DI pitfalls, smoke verification |
