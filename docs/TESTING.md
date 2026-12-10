# MyERP Testing

Three xUnit projects under `tests/` cover the app. They are part of
`MyERP.slnx` and run with `dotnet test`.

| Project | What it proves | Speed |
| --- | --- | --- |
| `MyERP.UnitTests` | Entity rules, domain services, command/query handlers, pipeline behaviors, navigation metadata. No database, no HTTP. | Fast |
| `MyERP.IntegrationTests` | The real `MyERP.Web` pipeline over an in-memory database: routing, antiforgery, model binding, CQRS wiring, EF mappings, seeders, and the Phase 1–6 HTTP flows. | Seconds |
| `MyERP.SeleniumTests` | Real browser journeys against an already-running app. Opt-in, because they need Chrome/Edge and a live server. | Slow |

There is no CI workflow. Run the suites locally before suggesting a commit.

## Commands

```powershell
dotnet build MyERP.slnx

dotnet test tests/MyERP.UnitTests/MyERP.UnitTests.csproj
dotnet test tests/MyERP.IntegrationTests/MyERP.IntegrationTests.csproj
dotnet test tests/MyERP.SeleniumTests/MyERP.SeleniumTests.csproj   # skipped unless enabled
```

Run everything at once with `dotnet test MyERP.slnx`. The Selenium project is
skipped by default, so this is safe without a running server.

## Unit tests

- Location mirrors the source layer: `Domain/`, `Services/`, `Handlers/`,
  `Behaviors/`, `Modules/`, `Common/`.
- One test class per system under test; method names read as sentences
  (`Duplicate_Name_Is_Rejected`).
- Use plain `Assert` from xUnit and `NSubstitute` for interfaces. FluentAssertions
  is intentionally avoided (v8 licensing).
- `Common/TestHelpers.cs` has a reflection `With<T>` helper for setting private
  ids on entities built by factories.
- MediatR 12.5.0 passes a `CancellationToken` to the handler delegate, so test
  lambdas take `_ => ...`.

## Integration tests

`Infrastructure/MyERPWebFactory.cs` boots the real app with
`WebApplicationFactory<Program>` and replaces SQL Server with EF Core
**InMemory**:

- InMemory is required, not a shortcut. The read repositories call `SumAsync`
  over `decimal`, which SQLite cannot translate.
- `Program.Main` reads `ConnectionStrings:DefaultConnection` before `Build()`, so
  the factory sets a dummy value through an environment variable.
- InMemory does not enforce unique indexes or foreign keys. Duplicate detection
  is still covered because `CategoryDomainService` / `ProductDomainService`
  check before saving. Do not rely on the database to reject duplicates in a
  test.

`Infrastructure/IntegrationTestBase.cs` gives each test:

- a cookie-aware `HttpClient` with `AllowAutoRedirect = false`;
- a fresh database: `EnsureDeleted` → `EnsureCreated` → `DatabaseSeeder.SeedAsync()`;
- helpers to scrape `__RequestVerificationToken` for form posts and to send
  `X-CSRF-TOKEN` for the Terminal's JSON endpoints.

Conventions:

- Use `PostFormAsync(path, token, (...fields))` for MVC forms and
  `PostJsonAsync(path, body, token)` for the Terminal endpoints.
- Clear the change tracker (`Db.ChangeTracker.Clear()`) before asserting on the
  database after an HTTP write, or you may read a stale tracked entity.
- Resolve seeded ids by querying (`Products.Single(p => p.SKU == "BEV-001")`),
  never hardcode identity values.
- Seeded data: categories `Beverages`/`Snacks`/`Household`, eight products
  (`BEV-001` … `HHD-002`), all stock at zero, customers `CUST-DEMO-001/002`,
  sale `INV-DEMO-0001` (₱190.00, lines `BEV-002`×2 and `SNK-001`×3), payment
  method `1` = Cash.
- Tear-off points that are worth a test: duplicate rejection, idempotent replay
  (same key and payload), over-removal, over-return, voiding restores stock.

Phase folders (`Phase1/` … `Phase6/`) follow `docs/SMOKE-TESTS.md`, so a manual
smoke step has a matching automated check.

## Selenium tests

The suite drives an app that is already running; it does not start one.

| Environment variable | Meaning |
| --- | --- |
| `MYERP_E2E=1` | Run the read-only journeys. Without it every Selenium test is skipped. |
| `MYERP_E2E_WRITES=1` | Also run journeys that create data. Requires `MYERP_E2E=1`. |
| `MYERP_E2E_BASE_URL` | App URL; defaults to `http://localhost:5164`. |
| `MYERP_E2E_BROWSER` | `chrome` (default) or `edge`. |

```powershell
dotnet run --project MyERP.Web -- --seed        # in one terminal
$env:MYERP_E2E='1'; $env:MYERP_E2E_WRITES='1'
$env:MYERP_E2E_BASE_URL='http://localhost:5164'; $env:MYERP_E2E_BROWSER='chrome'
dotnet test tests/MyERP.SeleniumTests/MyERP.SeleniumTests.csproj `
  --logger "trx;LogFileName=selenium.trx" --logger "console;verbosity=normal"
Remove-Item Env:\MYERP_E2E*
```

xUnit v2 cannot skip a test at run time, so `E2EFactAttribute` /
`E2ETheoryAttribute` / `E2EWriteFactAttribute` set `Skip` at discovery.
`E2EFixture` creates one headless browser per class, lazily, and Selenium
Manager supplies the driver, cached per browser under `~/.cache/selenium/`.

### What the suite contains

| Class | Tests | Needs writes |
| --- | --- | --- |
| `ReadOnlyJourneyTests` | 16 — 11 `Page_Shows_Expected_Content` rows, `Terminal_Renders_The_Product_Grid`, 4 `Crm_Placeholder_Pages_Render` rows | no |
| `WriteJourneyTests` | 2 — create a category, quick-add a customer at the terminal | yes |

Theory rows are separate tests, so a green run is **18 passed**. With writes
enabled each run adds rows to the Development database: unique `E2E <guid>`
categories and `E2E<hex>` customers, so reruns never collide.

### Proving the variables took effect

The suite never prints its configuration, so a typo shows up only as a skip.
Check each one:

- `MYERP_E2E=1` — `Skipped: 0`. Without it all 18 report *NotExecuted* with
  "Set MYERP_E2E=1…".
- `MYERP_E2E_WRITES=1` — both `WriteJourneyTests` are **Passed**, not skipped
  with "Set MYERP_E2E_WRITES=1…", and the new rows show on `/POS/Categories`
  and in the `/POS/Terminal` customer `<select>`.
- `MYERP_E2E_BASE_URL` — negative control: rerun one test against an unused
  port (`http://localhost:5999`) and expect `net::ERR_CONNECTION_REFUSED`.
  Passing on `:5164` then proves the variable is read.
- `MYERP_E2E_BROWSER` — `edge` must actually launch Edge; Selenium Manager then
  caches `msedgedriver` beside `chromedriver`. Anything other than `edge` uses
  Chrome.

Read per-class counts from `TestResults/selenium.trx`, not the console summary:
map `UnitTest.testId` → `TestMethod.className` and group
`UnitTestResult.outcome` (`Passed` / `Failed` / `NotExecuted`).

## Adding tests for a finished feature

A feature is not done until the matching tests exist:

1. **Entity/domain change** → unit test in `MyERP.UnitTests`.
2. **New command/query/handler** → unit test in `MyERP.UnitTests/Handlers`.
3. **New route, form, or JSON endpoint** → integration test in the matching
   `Phase` folder.
4. **New user journey** → Selenium read-only check; add a gated write journey
   only if it is stable and unique.
5. Run all three suites and `dotnet build MyERP.slnx`.

See the `myerp-add-tests` skill for the concrete templates.
