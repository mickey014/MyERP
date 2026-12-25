# MyERP Testing

Three xUnit projects under `tests/` cover the app. They are part of
`MyERP.slnx` and run with `dotnet test`.

| Project | What it proves | Speed |
| --- | --- | --- |
| `MyERP.UnitTests` | Entity rules, domain services, command/query handlers, pipeline behaviors, navigation metadata. No database, no HTTP. | Fast |
| `MyERP.IntegrationTests` | The real `MyERP.Web` pipeline over an in-memory database: routing, antiforgery, model binding, CQRS wiring, EF mappings, seeders, authorization, and the Phase 1–12 HTTP flows. | Seconds |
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

- a cookie-aware `HttpClient` with `AllowAutoRedirect = false`; `Client` is
  signed in as the seeded Administrator, while `AnonymousClient` has an empty
  cookie jar and `CreateClient()` returns another isolated client;
- sign-in helpers `SignInAsync(client, email, password)` / `SignOutAsync(client)`
  and `CreateUserAsync(fullName, email, password, role)`;
- a fresh database: `EnsureDeleted` → `EnsureCreated` → `DatabaseSeeder.SeedAsync()`,
  including the Identity `Administrator` (`admin@businesserp.local` /
  `Admin#12345`);
- client-aware helpers to scrape `__RequestVerificationToken` for form posts
  and to send `X-CSRF-TOKEN` for the Terminal's JSON endpoints.

Conventions:

- Use `PostFormAsync(path, token, (...fields))` for MVC forms and
  `PostJsonAsync(path, body, token)` for the Terminal endpoints. Pass a client
  to the client-aware overloads when testing anonymous or role-specific access.
- Clear the change tracker (`Db.ChangeTracker.Clear()`) before asserting on the
  database after an HTTP write, or you may read a stale tracked entity.
- Resolve seeded ids by querying (`Products.Single(p => p.SKU == "BEV-001")`),
  never hardcode identity values.
- Seeded data: categories `Beverages`/`Snacks`/`Household`, eight products
  (`BEV-001` … `HHD-002`), all stock at zero, customers `CUST-DEMO-001/002`,
  sale `INV-DEMO-0001` (₱190.00, lines `BEV-002`×2 and `SNK-001`×3), payment
  method `1` = Cash, and the five Identity roles plus one Administrator.
- Tear-off points that are worth a test: duplicate rejection, idempotent replay
  (same key and payload), over-removal, over-return, voiding restores stock,
  role/policy access, last-administrator protection.

Phase folders (`Phase1/` … `Phase12/`) follow `docs/SMOKE-TESTS.md`, so a
manual smoke step has a matching automated check. `Phase11/` covers the Admin
Audit log page, automatic/explicit audit events, secret redaction, and
best-effort audit failures. `Phase12/` covers the Reports pages and access,
report semantics (sales, inventory, pipeline, customers), date-range
normalization, CSV exports, and export audit entries.

## Selenium tests

The suite is a **real-data end-to-end gate**. Write journeys drive the UI to
create unique records and then prove them by reading them back — a list row, a
details page, the receipt, the stock ledger. The Reports journey is a
read-only page check of the seeded reports (overview, all four reports, selected
date range, export/print controls) and writes nothing; it still uses the same
write gate so `Run-Selenium.ps1` keeps its zero-skip contract.

The app is external, backed by the Development database. Each run leaves
`E2E <guid>` rows behind; that is intentional, so reruns never collide. Run the
runner instead of assembling the pieces by hand:

```powershell
.\Scripts\Run-Selenium.ps1
```

It builds, seeds, reuses or starts the app on `-BaseUrl`, runs the journeys with
the gates enabled, writes `tests/MyERP.SeleniumTests/TestResults/selenium.trx`,
prints per-class counts, and **fails on any failure or skip**. It stops only the
app it started.

Useful options: `-SkipBuild`, `-SkipSeed`, `-Browser edge`,
`-BaseUrl http://localhost:5000`, `-Filter "FullyQualifiedName~PosJourneyTests"`.

Every journey signs in through `/Account/Login`; `E2EJourney.Open` does this
automatically with `MYERP_E2E_EMAIL` / `MYERP_E2E_PASSWORD` (defaulting to the
seeded `admin@businesserp.local` / `Admin#12345`) whenever a visit redirects to
the login page. The Admin journey also signs out and back in as the user it
creates.

Manual run (seed once, then start the app in another terminal):

```powershell
dotnet run --project MyERP.Web -- --seed                      # exits immediately
dotnet run --project MyERP.Web --launch-profile development   # second terminal
$env:MYERP_E2E='1'; $env:MYERP_E2E_WRITES='1'
$env:MYERP_E2E_BASE_URL='http://localhost:5164'; $env:MYERP_E2E_BROWSER='chrome'
dotnet test tests/MyERP.SeleniumTests/MyERP.SeleniumTests.csproj `
  --logger "trx;LogFileName=selenium.trx" --logger "console;verbosity=normal"
Remove-Item Env:\MYERP_E2E*
```

`--seed` short-circuits `Program.Main`, so it never starts a web server; the app
must be started separately. The runner does both.

| Environment variable | Meaning |
| --- | --- |
| `MYERP_E2E=1` | Run the journeys. Without it every Selenium test is skipped. |
| `MYERP_E2E_WRITES=1` | Required as well: every journey creates records. |
| `MYERP_E2E_BASE_URL` | App URL; defaults to `http://localhost:5164`. |
| `MYERP_E2E_BROWSER` | `chrome` (default) or `edge`. |
| `MYERP_E2E_EMAIL` | Sign-in email; defaults to `admin@businesserp.local`. |
| `MYERP_E2E_PASSWORD` | Sign-in password; defaults to `Admin#12345`. |

xUnit v2 cannot skip a test at run time, so `E2EWriteFactAttribute` sets `Skip`
at discovery when either gate is missing. Journeys share the serialized `E2E`
xUnit collection because they write to one database, and `E2EFixture` creates
one headless browser per class. Selenium Manager supplies the driver, cached per
browser under `~/.cache/selenium/`.

### What the suite contains

| Class | Tests | Journeys |
| --- | ---: | --- |
| `PosJourneyTests` | 6 | category create → edit → deactivate; product create + terminal card; stock add + "N left"; sale + payment (sales, details, payments); return + stock restore; void + stock restore |
| `CrmJourneyTests` | 6 | customer create → edit; terminal quick-add customer; opportunity create → edit → move stage → customer tab; activity log + complete and follow-up schedule + complete, visible on the profile tabs; lead + customer note created as the signed-in user; ownership + notifications: a CRM user owns a due-today follow-up, sees it under "Assigned to me", and gets the navbar bell badge and dropdown item |
| `AdminUsersJourneyTests` | 1 | create user with role → edit name/role and reset password → deactivate → reactivate → verify the user actions on `/Admin/AuditLog` → sign in as the user with the reset password |
| `ReportsJourneyTests` | 1 | read-only: open Reports from the launcher → visit overview and Sales/Inventory/Pipeline/Customers → verify default and selected date ranges plus CSV/print controls |
| `DarkModeJourneyTests` | 1 | toggles dark mode, verifies the persisted preference and readable surfaces (including navbar/theme-toggle hover, the Users role pill, and the Audit log details summary) |
| `MainNavProfileJourneyTests` | 1 | opens the Modules dropdown → expands POS System's feature submenu → opens Terminal → profile dropdown → User Profile page → grouped module shortcuts → Reports |

A green full run is **16 passed, 0 skipped**. `Run-Selenium.ps1` treats a skip as
a failure, because under the runner a skip means the gate is misconfigured.

### Proving the variables took effect

The suite never prints its configuration, so a typo shows up only as a skip.
Check each one:

- `MYERP_E2E=1` — `Skipped: 0`. Without it all 16 report *NotExecuted* with
  "Set MYERP_E2E=1…".
- `MYERP_E2E_WRITES=1` — without it all 16 are skipped with
  "Set MYERP_E2E_WRITES=1…"; with it the write journeys create rows on
  `/POS/Categories`, `/POS/Products`, `/POS/Inventory`, `/POS/Sales`,
  `/POS/Payments`, `/CRM/Customers`, `/CRM/Opportunities`, `/CRM/Activities`,
  `/CRM/FollowUps`, and `/Admin/Users`, and read back the recorded user actions
  on `/Admin/AuditLog`. The Reports journey only reads the seeded
  `/Reports`, `/Reports/Sales`, `/Reports/Inventory`, `/Reports/Pipeline`, and
  `/Reports/Customers` pages.
- `MYERP_E2E_BASE_URL` — negative control: set it to an unused port and run one
  journey outside the runner; it must fail with `ERR_CONNECTION_REFUSED`:

  ```powershell
  $env:MYERP_E2E='1'; $env:MYERP_E2E_WRITES='1'
  $env:MYERP_E2E_BASE_URL='http://localhost:5999'
  dotnet test tests/MyERP.SeleniumTests/MyERP.SeleniumTests.csproj `
    --filter "FullyQualifiedName~Product_Journey"
  Remove-Item Env:\MYERP_E2E*
  ```

  Passing on `:5164` then proves the variable is read. (The runner treats
  `-BaseUrl` as the address it should start the app on, so it is not a
  connection-refused control.)
- `MYERP_E2E_BROWSER` — `edge` must actually launch Edge; Selenium Manager then
  caches `msedgedriver` beside `chromedriver`. Anything other than `edge` uses
  Chrome.

Read per-class counts from `TestResults/selenium.trx` — the runner prints the
same table from it: map `UnitTest.testId` → `TestMethod.className` and group
`UnitTestResult.outcome` (`Passed` / `Failed` / `NotExecuted`).

## Adding tests for a finished feature

A feature is not done until the matching tests exist:

1. **Entity/domain change** → unit test in `MyERP.UnitTests`.
2. **New command/query/handler** → unit test in `MyERP.UnitTests/Handlers`.
3. **New route, form, or JSON endpoint** → integration test in the matching
   `Phase` folder.
4. **New user journey** → a real-data Selenium journey that creates unique
   records and reads them back (read-only page checks are limited to reports),
   then `.\Scripts\Run-Selenium.ps1` (all journeys pass, 0 skipped).
5. Run all three suites and `dotnet build MyERP.slnx`.

See the `myerp-add-tests` skill for the concrete templates.
