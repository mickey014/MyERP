---
name: MyERP Add Tests
description: Use when a MyERP feature is finished or being changed and needs test coverage — deciding what belongs in unit vs integration vs Selenium tests, writing the tests, and running the suites.
---

# Adding tests to MyERP

Every finished feature ships with tests. This skill says which suite owns which
behaviour and how to write the tests without fighting the harness.

Full guide: `docs/TESTING.md`. Run order and commands are at the bottom.

## 0. Pick the right suite

| The change is… | Test it in | Why |
|---|---|---|
| entity rule, `*DomainService`, `Result`, idempotency behavior | `MyERP.UnitTests` | no database or HTTP needed |
| command/query handler | `MyERP.UnitTests/Handlers` | mock the repositories |
| route, model binding, antiforgery, EF mapping, seeder, full HTTP flow | `MyERP.IntegrationTests` | real pipeline on EF InMemory |
| a user clicking through a page | `MyERP.SeleniumTests` | real browser against a running app |

If a change spans layers, add one test per layer — do not try to cover an entity
rule only through Selenium.

## 1. Unit tests (`tests/MyERP.UnitTests`)

- Mirror the source folder: `Domain/`, `Services/`, `Handlers/`, `Behaviors/`,
  `Modules/`, `Common/`.
- Name the class `<SystemUnderTest>Tests`; name methods as sentences
  (`Duplicate_Name_Is_Rejected`, `Voided_Sale_Cannot_Be_Returned`).
- Use plain `Assert`; use `NSubstitute` for interfaces. Do not add
  FluentAssertions (v8 licensing).
- Build entities through their factories. Use `TestHelpers.With<T>` only when a
  test needs a specific private id.
- Handlers: assert the result kind and that the repository got the expected
  call, then `CommitAsync` once.
- MediatR 12.5.0: handler delegates take a `CancellationToken`, so use
  `_ => ...` in test lambdas.

Template:

```csharp
public class WidgetTests
{
    [Fact]
    public void Negative_Count_Is_Rejected()
    {
        var result = Assert.Throws<DomainException>(() => Widget.Create(-1));
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }
}
```

## 2. Integration tests (`tests/MyERP.IntegrationTests`)

Derive from `IntegrationTestBase`; each test gets a clean InMemory database that
is reseeded from `DatabaseSeeder`.

Rules that matter:

- **InMemory, not SQLite.** Read repositories `SumAsync` over `decimal`, which
  SQLite cannot translate.
- **Do not test duplicate keys through the database.** InMemory ignores unique
  indexes; duplicates are rejected by domain services before saving, so assert
  the form error (`"already exists"`, `"already uses the SKU"`) instead.
- Forms: `var token = await GetAntiforgeryTokenAsync(path);` then
  `PostFormAsync(path, token, ("Field", "value"), ...)`.
- JSON: `PostJsonAsync(path, body, token)` sends `X-CSRF-TOKEN`.
- Clear tracking before DB assertions: `Db.ChangeTracker.Clear();`.
- Resolve seeded ids with a query, never hardcode.
- `AllowAutoRedirect = false`: assert `HttpStatusCode.Redirect` and the
  `Location` header, or follow with a separate `GetHtmlAsync`.

Phase folders map to `docs/SMOKE-TESTS.md`. Put a new route test in the phase
it belongs to.

Template:

```csharp
[Fact]
public async Task Creating_A_Widget_Persists_It()
{
    var token = await GetAntiforgeryTokenAsync("/POS/Widgets/Create");

    var response = await PostFormAsync(
        "/POS/Widgets/Create", token,
        ("IdempotencyKey", Guid.NewGuid().ToString()),
        ("Name", "Test Widget"));

    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

    Db.ChangeTracker.Clear();
    Assert.NotNull(await Db.Widgets.SingleOrDefaultAsync(w => w.Name == "Test Widget"));
}
```

Cover the tear-off points for the feature: create, duplicate rejection,
idempotent replay (same key + payload adds one row), edit, activate/deactivate,
and stock/return limits where they apply.

## 3. Selenium tests (`tests/MyERP.SeleniumTests`)

The suite is a **real-data gate**: every journey creates unique records through
the UI and then proves them by reading them back (list row, details page,
receipt, stock count). No read-only page-text checks.

- Every journey uses `[E2EWriteFact]`; both `MYERP_E2E=1` and
  `MYERP_E2E_WRITES=1` are required, or the test is skipped at discovery.
- Derive from `E2ETestBase` and mark the class `[Collection("E2E")]` — the
  journeys share one database and must not run in parallel.
- Use the `Journey` helpers (`CreateCategory`, `CreateProduct`, `AddStock`,
  `SellOne`, `OpenSaleDetails`, `CreateCustomer`, `Click`, `Fill`,
  `FillByName`, `WaitForRow`, `WaitForText`). They already wait explicitly;
  never add `Thread.Sleep` or implicit waits.
- Use `E2EJourney.NextCategoryName()` / `NextProductSku()` / `NextLastName()` /
  `NextPhone()` for unique values. Names are `E2E <guid>`; reruns accumulate
  rows on purpose.
- `Journey.Click` scrolls to the element and falls back to a DOM click, which
  handles sticky headers and long accumulated tables. Prefer it over
  `element.Click()`.
- Always wait for client-rendered content (for example
  `.terminal__product-card`) before asserting.

Current suite — a green full run is **10 passed, 0 skipped**:

| Class | Tests | Journeys |
| --- | ---: | --- |
| `PosJourneyTests` | 6 | category create/edit/deactivate, product create + terminal, stock add, sale + payment, return + stock restore, void + stock restore |
| `CrmJourneyTests` | 4 | customer create/edit, terminal quick-add, opportunity create/edit/move stage, activity + follow-up log/complete on the profile tabs |

Adding a journey means bumping the total; report per-class pass/fail/skip and
the records created.

A skipped test is the only symptom of a mistyped variable, so prove the ones you
set: `MYERP_E2E=1` → `Skipped: 0`; `MYERP_E2E_WRITES=1` → the records appear;
`MYERP_E2E_BASE_URL` → set it to `http://localhost:5999` and run one journey
with `dotnet test --filter ...`; it must fail with `ERR_CONNECTION_REFUSED`;
`MYERP_E2E_BROWSER=edge` → an `msedgedriver` appears in
`~/.cache/selenium/`, otherwise Chrome is used.

## 4. Required verification

```powershell
dotnet build MyERP.slnx
dotnet test tests/MyERP.UnitTests/MyERP.UnitTests.csproj
dotnet test tests/MyERP.IntegrationTests/MyERP.IntegrationTests.csproj
.\Scripts\Run-Selenium.ps1        # seeds, starts the app, writes a TRX, fails on a skip
```

The runner expects **10 passed, 0 skipped** and reports per-class counts from
`tests/MyERP.SeleniumTests/TestResults/selenium.trx`. Do not report the work as
done while any of these fails, and never report Selenium as "skipped" when the
runner is available.

## 5. Pitfalls

| Pitfall | Symptom | Fix |
|---|---|---|
| asserting DB state from a tracked context | stale values after an HTTP write | `Db.ChangeTracker.Clear()` first |
| expecting InMemory to enforce a unique index | duplicate row saved in the test | rely on the domain-service check / assert the error message |
| forgetting the antiforgery token | `400 Bad Request` on a form POST | scrape the token from the page you post to |
| reusing a consumed idempotency key with different data | `Conflict` result | replay only with the identical payload |
| hardcoding identity ids | test breaks when seed order changes | query by SKU/name |
| clicking a Bootstrap radio input with `btn-check` | `ElementClickInterceptedException` from its `<label>` | click `label[for='<id>']` |
| clicking a row action deep in a long accumulated table | `ElementClickInterceptedException` at a far-off point | `Journey.Click(element)` (scrolls to centre, DOM fallback) |
| using the Razor expression as an element id | `NoSuchElementException` for `Items[0].X` | tag helper renders `Items_0__X` |
| assuming an input has an `id` | `NoSuchElementException` on the returns lookup box | `Journey.FillByName("invoiceNumber", ...)` |
| `$ErrorActionPreference = "Stop"` around a native tool | script aborts when xUnit writes `[FAIL]` to stderr | wrap `dotnet` calls and check `$LASTEXITCODE` |
| starting the app inside Selenium tests | port clashes, slow suite | let `Scripts/Run-Selenium.ps1` own the lifecycle |
| `Thread.Sleep` in a browser test | flaky on slower machines | explicit `WebDriverWait` |
