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
6. Refresh the knowledge graph after the final code change: run `graphify update .`, then verify the new feature appears (`graphify def <Feature>Controller` or `graphify query "<Feature>"`). If the feature added or changed docs, run `/graphify --update` to refresh semantic document nodes.

Targeted tests are for the loop. Before reporting done, still run the full suites required by the hard rules (`dotnet test MyERP.slnx` plus the Selenium gate).

## Memory
- Keep `Memory.md` current: when an assigned task or feature is finished, append an entry (what changed, key files, branch/commits, verification including the `graphify update .` refresh) and end it with `Phase (<n>) End` for the phase it completed.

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
- A finished feature refreshes the knowledge graph: after the final code change and tests, run `graphify update .` and confirm the new feature appears (for example `graphify def <Feature>Controller` or `graphify query "<Feature>"`). Do not assume auto-update — hooks may be absent. If feature docs were added or changed, run `/graphify --update` to refresh semantic document nodes.

## Debugging skills
- Load the matching skill before debugging: `myerp-debug-startup`, `myerp-debug-cqrs-di`, `myerp-debug-razor-views`, `myerp-debug-ef-migrations`, `myerp-debug-seeding`, `myerp-debug-idempotency`; UI styling: `myerp-debug-ui-styling`; UI scripts/behaviour: `myerp-debug-ui-scripts`; UI role/policy visibility: `myerp-debug-ui-access`; porting scaffold features: `myerp-port-scaffold-feature`; adding tests: `myerp-add-tests`.

## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

When the user types `/graphify`, use the installed graphify skill or instructions before doing anything else.

Rules:
- When graphify-out/graph.json exists, use the graph before your first grep, search or source-file read for a codebase question, and put this rule in every subagent prompt that explores code. For a precise structural lookup, run a terse `file:line` command — `graphify def NAME`, `graphify callers NAME` / `graphify callees NAME` (add `--depth 3` for callers of callers), `graphify chain FROM TO`, `graphify importers FILE`, `graphify tests NAME`, or `graphify outline FILE`; `callers` already cross-checks with rg, so do not grep again to confirm. Use `graphify query "<question>"` for a broad question about how a feature spans files. Read raw files only for the lines these commands point to. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. When the answer is under a Markdown heading, `graphify section "<heading>"` prints that section's text, so the .md need not be opened. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- Dirty graphify-out/ files are expected after hooks or incremental updates; dirty graph files are not a reason to skip graphify. Only skip graphify if the task is about stale or incorrect graph output, or the user explicitly says not to use it.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code — and always at the end of a feature before reporting done — run `graphify update .` (AST-only, no API cost) and verify the new feature appears in the graph, e.g. `graphify def <Feature>Controller` or `graphify query "<Feature>"`. Do not rely on automatic hooks; they may not be installed. For new or changed Markdown/docs, run `/graphify --update` to refresh semantic document nodes.
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn or suggest skipping the graph rebuild or its hooks.
