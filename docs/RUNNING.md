# MyERP — Running Environments and Seeding

Everything you need to start `MyERP.Web` in each environment, and how the
`--seed` command and its per-feature flags work.

Short version, from the repository root:

```powershell
dotnet run --project MyERP.Web --launch-profile development
```

That starts the app in `Development` on:

- `https://localhost:7025`
- `http://localhost:5164`

---

## 1. Prerequisites

- .NET 10 SDK
- SQL Server reachable from the configured connection string
- `ConnectionStrings:DefaultConnection` in `MyERP.Web` user secrets (Development)
- PowerShell 5.1+ for the scripts in `Scripts/`
- `dotnet-ef` 10.0.12 (only for migrations)

The connection string is required at startup. `appsettings.json` ships with an
empty value on purpose, so the app fails fast instead of silently connecting to
the wrong database. See `Scripts/README.md` for the user-secrets commands.

---

## 2. Launch profiles

Profiles live in `MyERP.Web/Properties/launchSettings.json`. The first profile
in the file is the default, so `dotnet run --project MyERP.Web` and
`--launch-profile development` are the same thing.

| Profile | Environment | URLs | Args | Purpose |
| --- | --- | --- | --- | --- |
| `development` | Development | `https://localhost:7025`, `http://localhost:5164` | — | Normal local development (default) |
| `seeder` | Development | `http://localhost:5164` | `--seed` | Seed the development database |
| `staging` | Staging | `https://localhost:7026`, `http://localhost:5165` | — | Staging-like run (no dev exception page) |
| `staging-seeder` | Staging | `http://localhost:5165` | `--seed` | Seed the staging database |
| `production` | Production | `https://localhost:7027`, `http://localhost:5166` | — | Production-like run (HSTS, error page) |
| `production-seeder` | Production | `http://localhost:5166` | `--seed` | **Refused** — proves the seeding guard works |

The seeder profiles never start the web host. The port in the URL is only there
because the profile schema expects one.

---

## 3. Running an environment

### 3.1 Development (day to day)

```powershell
dotnet run --project MyERP.Web --launch-profile development
```

- Uses user secrets for `ConnectionStrings:DefaultConnection`.
- Developer exception page is on.
- Seeding is allowed.
- Stop with `Ctrl+C`.

### 3.2 Staging

```powershell
dotnet run --project MyERP.Web --launch-profile staging
```

- Runs on 7026/5165.
- No developer exception page; `UseExceptionHandler("/Home/Error")` and HSTS are on.
- User secrets are **not** loaded in Staging — supply the connection string
  another way (see section 4).
- Seeding is allowed.

### 3.3 Production

```powershell
dotnet run --project MyERP.Web --launch-profile production
```

- Runs on 7027/5166.
- Same hardened behaviour as Staging.
- Seeding is **refused** (see section 5.1).

This profile is for checking production-like behaviour locally. It is not a
deployment strategy — host the app with your own `ASPNETCORE_ENVIRONMENT`,
`ASPNETCORE_URLS`, and secret store.

### 3.4 Without a launch profile

Launch profiles only apply to `dotnet run`. To control the environment yourself:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Staging"
$env:ASPNETCORE_URLS = "http://localhost:5165"
dotnet run --project MyERP.Web --no-launch-profile
```

`dotnet run --project MyERP.Web --no-launch-profile` also skips the profile's
`commandLineArgs`, so `--seed` must be passed explicitly after `--`:

```powershell
dotnet run --project MyERP.Web --no-launch-profile -- --seed
```

---

## 4. Configuration per environment

Configuration is layered: `appsettings.json`, then
`appsettings.{Environment}.json`, then environment variables.

| Environment | User secrets | Where the connection string comes from |
| --- | --- | --- |
| Development | Loaded | `dotnet user-secrets` (`ConnectionStrings:DefaultConnection`) |
| Staging | Not loaded | `appsettings.Staging.json`, an env var, or a secrets provider |
| Production | Not loaded | A secrets provider / env var — never a committed file |

ASP.NET Core only wires user secrets when the environment is `Development`. A
Staging run that "has no connection string" is almost always this, not a broken
secret.

Set it with an environment variable (note the double underscore for nesting):

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=...;Database=MyERP_Staging;..."
```

Never commit real credentials to `appsettings*.json`, and keep
`appsettings.json` free of sensitive values.

### 4.1 Optional Microsoft Entra ID sign-in

Entra ID sign-in is off by default (`EntraId:Enabled` is `false` in
`appsettings.json`), so local password login works unchanged. To try it in
Development, configure a single-tenant app registration and set user secrets:

```powershell
dotnet user-secrets set "EntraId:Enabled" "true" --project MyERP.Web
dotnet user-secrets set "EntraId:TenantId" "<tenant-guid>" --project MyERP.Web
dotnet user-secrets set "EntraId:ClientId" "<client-guid>" --project MyERP.Web
dotnet user-secrets set "EntraId:ClientSecret" "<secret>" --project MyERP.Web
```

The app registration's Web redirect URI must match
`https://localhost:7025/signin-oidc` for local use. The signing-in directory
user must already exist as a local MyERP user with the same email/UPN; Entra
never creates accounts or supplies local roles. If Entra is enabled but a
required value is missing, startup fails with an `EntraId:*` message by design.
For Azure configuration, Key Vault references and deployment steps, see
`docs/AZURE-DEPLOYMENT.md`. For Windows Server 2022 / IIS (staging first, then
production), including the optional Entra ID add-on and its requirements, see
`docs/IIS-DEPLOYMENT.md`.

---

## 5. Seeding

### 5.1 The `--seed` command

```powershell
dotnet run --project MyERP.Web -- --seed
```

`--seed` (or `--seed` through the `seeder` profile) short-circuits `Program.Main`:

1. Refuses to run unless the environment is `Development` or `Staging`
   (logs a warning, sets exit code `1`, never starts the host).
2. Resolves `DatabaseSeeder` from a service scope.
3. Runs every registered seeder in `Order`, respecting the flags.
4. Exits — no web server is started.

Equivalent profile command:

```powershell
dotnet run --project MyERP.Web --launch-profile seeder
```

Guard check (expected to be refused):

```powershell
dotnet run --project MyERP.Web --launch-profile production-seeder
```

### 5.2 Registered seeders

| Order | Feature | Class | What it adds |
| ---: | --- | --- | --- |
| 10 | `Categories` | `CategorySeeder` | Beverages, Snacks, Household |
| 20 | `Products` | `ProductSeeder` | 8 demo SKUs with prices and reorder levels |
| 30 | `Inventory` | `InventorySeeder` | A zero-stock row for any product missing one |
| 40 | `PosDemo` | `PosDemoSeeder` | Two demo customers and one completed demo sale |

Each seeder is safe to run repeatedly and checks for its own data before
inserting, so a second `--seed` adds nothing.

### 5.3 Seeder flags

Every seeder is gated by a row in `SeederFlags` (primary key = feature name):

| Column | Meaning |
| --- | --- |
| `Feature` | Matches `SeederFeatures` / `ISeeder.Feature` |
| `IsEnabled` | `false` skips the seeder without a code change |
| `LastRunAtUtc` | Set after the seeder finishes |

`DatabaseSeeder` creates any missing flag **enabled**, so a new seeder runs by
default on the next `--seed`. To skip one, disable its row; to let it be
recreated enabled, delete the row.

Inspect the flags:

```sql
SELECT Feature, IsEnabled, LastRunAtUtc
FROM platform.SeederFlags
ORDER BY Feature;
```

Disable or re-enable a feature:

```sql
UPDATE platform.SeederFlags SET IsEnabled = 0 WHERE Feature = 'PosDemo';
UPDATE platform.SeederFlags SET IsEnabled = 1 WHERE Feature = 'PosDemo';
```

### 5.4 What the demo data looks like

`PosDemoSeeder` is guarded by the fixed invoice `INV-DEMO-0001`, so it is
idempotent even if run outside the flag system.

| Item | Value |
| --- | --- |
| Customer 1 | `CUST-DEMO-001` — Maria Santos, `0917-000-0001` |
| Customer 2 | `CUST-DEMO-002` — Juan Dela Cruz, `0917-000-0002` |
| Sale | `INV-DEMO-0001`, status `Completed` |
| Lines | 2 × Cola 1.5L (`BEV-002`, ₱65.00) + 3 × Potato Chips 50g (`SNK-001`, ₱20.00) |
| Total | ₱190.00 |
| Payment | Cash ₱200.00 → ₱10.00 change |

Because seeded products start at zero stock, the seeder tops up only what the
sale needs and writes an `Adjustment` ledger row for that top-up, so the
inventory ledger still reconciles. It also writes one `Sale` ledger row per
line. If the demo SKUs are missing, it logs a warning and skips the sale rather
than failing the run.

### 5.5 Verifying a seed run

```sql
SELECT s.InvoiceNumber, s.Status, s.TotalAmount,
       pm.Name AS Method, p.Amount
FROM pos.Sales AS s
JOIN pos.Payments AS p ON p.SaleID = s.SaleID
JOIN pos.PaymentMethods AS pm ON pm.PaymentMethodID = p.PaymentMethodID
WHERE s.InvoiceNumber = 'INV-DEMO-0001';
```

Expected: `Completed`, `190.00`, `Cash`, `200.00`.

Recent stock movements (the ledger):

```sql
SELECT TOP (20)
    t.InventoryTransactionID, p.SKU, t.TransactionType,
    t.Quantity, t.ReferenceNumber, t.Remarks, t.TransactionDate
FROM inventory.InventoryTransactions AS t
JOIN pos.Products AS p ON p.ProductID = t.ProductID
ORDER BY t.TransactionDate DESC;
```

Expected: an `Adjustment` top-up followed by `Sale` rows carrying the invoice
number.

### 5.6 Production first administrator (`--bootstrap-admin`)

Production refuses `--seed`. The only supported Production account bootstrap is
the one-time command below; it is refused in every other environment:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:Bootstrap__AdminPassword = '<STRONG_ONE_TIME_PASSWORD>'
dotnet MyERP.Web.dll --bootstrap-admin
```

- Only runs when the database has **no users**; it creates the five Identity
  roles and one `Administrator`, with no demo data and no `SeederFlags`.
- `Bootstrap__AdminEmail` is optional; the default
  `admin@businesserp.local` is the protected super admin. Any other email creates
  a regular Administrator.
- Clear `Bootstrap__AdminPassword` after the run, sign in, change the password at
  `/Account/ChangePassword`, and remove the one-time secret.

See `docs/IIS-DEPLOYMENT.md` (Milestone 6) for the full Production procedure.

---

## 6. Migrations and smoke test

Apply schema changes before running or seeding against a new database:

```powershell
.\Scripts\Update-Database.ps1
```

Check the model has no unmigrated changes:

```powershell
dotnet ef migrations has-pending-model-changes `
    --project .\MyERP.Infrastructure\MyERP.Infrastructure.csproj `
    --startup-project .\MyERP.Web\MyERP.Web.csproj `
    --context ApplicationDbContext
```

New migration:

```powershell
.\Scripts\Add-Migration.ps1 -Name DescriptiveName
```

### 6.1 Module schemas

The database uses one schema per module. The schema names live in
`MyERP.Infrastructure/Persistence/Schemas.cs`, and every entity configuration
maps its table explicitly with `builder.ToTable("TableName", Schemas.<Module>)`.
`ApplicationDbContext` throws at model-build time if a MyERP entity is left
without a known schema.

| Schema | Tables |
| --- | --- |
| `shared` | `Customers`, `CustomerContacts`, `CustomerNotes`, `Tags`, `CustomerTags` |
| `admin` | `AspNetUsers`, `AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`, `AuditLogs` |
| `pos` | `Categories`, `Products`, `ProductPrices`, `Sales`, `SaleItems`, `PaymentMethods`, `Payments`, `SaleReturns`, `SaleReturnItems` |
| `crm` | `LeadSources`, `LeadStatuses`, `Leads`, `OpportunityStages`, `Opportunities`, `ActivityTypes`, `Activities`, `FollowUps` |
| `inventory` | `Inventory`, `InventoryTransactions` |
| `platform` | `IdempotencyRecords`, `SeederFlags` |

`reports` is read-only and has no tables today; `purchasing`, `accounting`,
`hr`, `payroll`, and `portal` are reserved schema names for future modules.
`__EFMigrationsHistory` remains in `dbo` as EF metadata. When writing manual
SQL or connecting external tools, qualify module tables with their schema (for
example `pos.Sales`, `shared.Customers`, or `admin.AspNetUsers`).

Read-only route check (app must be running):

```powershell
.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild
```

Manual write-path checks (checkout, void, return, replay) are in
`docs/SMOKE-TESTS.md`.

### 6.2 Selenium end-to-end gate

The Selenium journeys create real records through the UI and verify them, so
they need the seeded Development database and a running app:

```powershell
dotnet run --project MyERP.Web -- --seed                       # exits; starts no server
dotnet run --project MyERP.Web --launch-profile development    # second terminal
.\Scripts\Run-Selenium.ps1 -SkipBuild -SkipSeed                # third terminal
```

`Run-Selenium.ps1` with no switches does all three steps itself: build, seed,
start (or reuse) the app, run the journeys, write
`tests/MyERP.SeleniumTests/TestResults/selenium.trx`, and fail on any failure
**or skip**. Expect **10 passed, 0 skipped**. The only side effect is new
`E2E <guid>` rows in the Development database, which is intended.

---

## 7. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| Startup throws about `DefaultConnection` | No connection string for the current environment | Set the user secret (Development) or an env var (Staging/Production) |
| Staging run cannot find the connection string | User secrets are Development-only | Set `ConnectionStrings__DefaultConnection` or `appsettings.Staging.json` |
| `--seed` logs a warning and exits with code 1 | Environment is not Development/Staging | Use the `seeder` profile, or run with `ASPNETCORE_ENVIRONMENT=Development` |
| `--bootstrap-admin` exits with code 1 | Environment is not Production, `Bootstrap__AdminPassword` is missing/invalid, or a user already exists | Use `ASPNETCORE_ENVIRONMENT=Production` and a strong one-time password on an empty database; read the logged error and do not force a rerun |
| `--seed` runs but a feature inserts nothing | Its `SeederFlags` row is disabled | Enable the row or delete it so it is recreated enabled |
| A second `--seed` still adds rows | A seeder lost its existence check | Restore the idempotency check; compare counts across two runs |
| Nothing listens after `dotnet run` | Port already in use | Stop the other instance, or run with a different profile/URLs |
| `--seed` fails with `Connection Timeout Expired` / login timeout | Slow local SQL Server login; the default 15 s is tight | Add `Connect Timeout=60` to the user-secret connection string (local only) |
| Browser warns about the HTTPS certificate | Local dev certificate is not trusted | Trust it (`dotnet dev-certs https --trust`), or use the `http://` URL |
| Wrong environment on startup | Profile not passed, or env var overridden | Pass `--launch-profile <name>`, check `ASPNETCORE_ENVIRONMENT` |

---

## 8. Quick reference

| Task | Command |
| --- | --- |
| Run (default = development) | `dotnet run --project MyERP.Web` |
| Run development explicitly | `dotnet run --project MyERP.Web --launch-profile development` |
| Run staging | `dotnet run --project MyERP.Web --launch-profile staging` |
| Run production-like | `dotnet run --project MyERP.Web --launch-profile production` |
| Seed development | `dotnet run --project MyERP.Web -- --seed` |
| Seed staging | `dotnet run --project MyERP.Web --launch-profile staging-seeder` |
| Prove the seeding guard | `dotnet run --project MyERP.Web --launch-profile production-seeder` |
| Apply migrations | `.\Scripts\Update-Database.ps1` |
| Add migration | `.\Scripts\Add-Migration.ps1 -Name DescriptiveName` |
| Check pending model changes | `dotnet ef migrations has-pending-model-changes --project .\MyERP.Infrastructure\MyERP.Infrastructure.csproj --startup-project .\MyERP.Web\MyERP.Web.csproj --context ApplicationDbContext` |
| Smoke test | `.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164 -SkipBuild` |
| Selenium real-data gate | `.\Scripts\Run-Selenium.ps1` |

---

**MyERP Running Guide**

Use `development` for day-to-day work, mirror `staging` when you need a
non-development environment, and only ever seed Development or Staging
databases. Keep secrets out of source control.
