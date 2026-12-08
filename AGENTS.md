# AGENTS.md

## Repository
- .NET 10 MVC app in `MyERP.slnx`: `MyERP.Domain` → `MyERP.Application` → `MyERP.Infrastructure` → `MyERP.Web`.
- `MyERP.Web` is the only startup/host project; `Scripts/Scripts.csproj` only carries the PowerShell scripts.
- No CI, lint, formatter, or test project. Verify with `dotnet build MyERP.slnx`; there is no `dotnet test` target.
- Detail (project map, wiring, full conventions): `docs/AGENTS-detail.md`. Structure: `CODE_STRUCTURE.md`.

## Git
- Never run `git add` or `git commit`. When the work is done, suggest a commit message and let the user run it.

## Commands (run from the repo root)
- Build: `dotnet build MyERP.slnx` (quiet: add `-v q -nologo` and pipe through `Select-String "error|warning"`).
- Run: `dotnet run --project MyERP.Web` — profile `development`; https://localhost:7025, http://localhost:5164. Profiles/environments/seeding: `docs/RUNNING.md`.
- Smoke (app must be running): `.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild`; manual checklist: `docs/SMOKE-TESTS.md`.
- Seed: `dotnet run --project MyERP.Web -- --seed` — Development/Staging only; features gated by `SeederFlags` rows.
- Migrations (dotnet-ef 10.0.12, Infrastructure with Web as startup): `.\Scripts\Add-Migration.ps1 -Name <Name>`, `Update-Database.ps1`, `List-Migrations.ps1`, `Remove-Migration.ps1`.
- Connection string: `ConnectionStrings:DefaultConnection` in `MyERP.Web` user secrets. `appsettings.json` is intentionally empty; startup fails until this is set.

## Hard rules
- CQRS: commands return `Result`/`Result<T>`, queries return read models only. Handlers orchestrate and call `CommitAsync()` once; controllers stay thin.
- Business rules belong on entities or domain services, never in handlers, controllers, or views.
- Do not hand-register `*Repository`, `*Service`, `*DomainService`, `ISeeder`, or MediatR handlers — Scrutor and `AddApplicationMessaging()` scan them.
- New entity = `DbSet` + `IEntityTypeConfiguration<T>` in Infrastructure, then a migration. Global conventions: `decimal` → `(18,2)`, `DateTime` → `datetime2`.
- Idempotent creates implement `IIdempotentCommand`; the form posts a hidden `IdempotencyKey` and uses `data-submit-once`. Reference: `POS/Categories`.
- Module code lives in `MyERP.Web/Modules/<Module>/…` with absolute attribute routes; MVC Areas are not used. Module views stay in the module folder, never the root `Views/`.
- MediatR is pinned to 12.5.0 — do not upgrade to 13+ without a licensing review.

## Debugging skills
- Load the matching skill before debugging: `myerp-debug-startup`, `myerp-debug-cqrs-di`, `myerp-debug-razor-views`, `myerp-debug-ef-migrations`, `myerp-debug-seeding`, `myerp-debug-idempotency`; porting scaffold features: `myerp-port-scaffold-feature`.
