# AGENTS.md

## Repository
- .NET 10 MVC app in `MyERP.slnx`: `MyERP.Domain` → `MyERP.Application` → `MyERP.Infrastructure` → `MyERP.Web`.
- `MyERP.Web` is the only startup/host project; `Scripts/Scripts.csproj` only carries the PowerShell scripts.
- Tests live in `tests/MyERP.UnitTests`, `tests/MyERP.IntegrationTests`, and `tests/MyERP.SeleniumTests` (xUnit). Verify with `dotnet build MyERP.slnx` and `dotnet test MyERP.slnx`; Selenium is skipped unless `MYERP_E2E=1` + `MYERP_E2E_WRITES=1`. No CI, lint, or formatter.
- Detail (project map, wiring, full conventions): `docs/AGENTS-detail.md`. Structure: `CODE_STRUCTURE.md`.

## Git
- Branch model: `kirk/*` branches belong to the user — never checkout, commit, merge, rebase, or push them. `phase1-5` and lower are history: never write to them either.
- Agent work happens only on `agents/<feature>`, in the `MyERP-agents` worktree. Start each feature with `git fetch origin` and `git switch -c agents/<feature> origin/kirk/agents-review`.
- On an `agents/*` branch you may run `git add -A`, `git commit`, and `git push -u origin agents/<feature>`. One commit per logical change, message `feat(<module>): <what>`; never `--amend` a pushed commit, never `git merge`, never `git rebase`.
- Never push anything except `agents/*`. Never touch `main`, `development`, `staging`, or `uat`.
- Everywhere else (no `agents/*` branch checked out): no `git add` / `git commit` — suggest a message and let the user run it.
- When a feature is done, report the branch name, commit hashes, a one-line diff summary, and the merge command for the user.

## Workflow
1. Read project context: `AGENTS.md`, `CODE_STRUCTURE.md`, and `Memory.md`.
2. Identify the target module (for example CRM Leads or POS Categories).
3. Read only the files relevant to that module.
4. Implement the feature, without rereading unrelated modules.
5. Run targeted tests while iterating: build/test the affected projects, not the whole solution every time.

Targeted tests are for the loop. Before reporting done, still run the full suites required by the hard rules (`dotnet test MyERP.slnx` plus the Selenium gate).

## Memory
- Keep `Memory.md` current: when an assigned task or feature is finished, append an entry (what changed, key files, branch/commits, verification) and end it with `Phase (<n>) End` for the phase it completed.

## Commands (run from the repo root)
- Build: `dotnet build MyERP.slnx` (quiet: add `-v q -nologo` and pipe through `Select-String "error|warning"`).
- Run: `dotnet run --project MyERP.Web` — profile `development`; https://localhost:7025, http://localhost:5164. Profiles/environments/seeding: `docs/RUNNING.md`.
- Smoke (app must be running): `.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild`; manual checklist: `docs/SMOKE-TESTS.md`.
- Tests: `dotnet test MyERP.slnx`; per project `dotnet test tests/<Project>/<Project>.csproj`. Real-data Selenium gate: `.\Scripts\Run-Selenium.ps1` (seeds, starts the app, fails on any skip; expect 10 passed, 0 skipped). Guide: `docs/TESTING.md`.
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
- A finished feature ships with tests: unit tests for entities/handlers, integration tests for routes/forms/JSON, and a real-data Selenium journey that creates records through the UI and verifies them. Run the suites, including `.\Scripts\Run-Selenium.ps1`, before reporting done; see `docs/TESTING.md` and the `myerp-add-tests` skill.

## Debugging skills
- Load the matching skill before debugging: `myerp-debug-startup`, `myerp-debug-cqrs-di`, `myerp-debug-razor-views`, `myerp-debug-ef-migrations`, `myerp-debug-seeding`, `myerp-debug-idempotency`; porting scaffold features: `myerp-port-scaffold-feature`; adding tests: `myerp-add-tests`.
