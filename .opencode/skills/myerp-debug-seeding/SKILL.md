---
name: MyERP Seeding Debugging
description: Use when `--seed` exits cleanly but inserts nothing, a seeder is skipped or disabled, seeding is refused by the environment guard, or a duplicate seeder feature throws.
---

# MyERP seeding debugging

Seeding is an explicit command, not part of startup:

```powershell
dotnet run --project MyERP.Web -- --seed
dotnet run --project MyERP.Web --launch-profile seeder
```

`Program.Main` handles `--seed` **before** starting the web host and returns immediately.

## Guard rails

- Allowed only when `app.Environment.IsDevelopment()` or `IsStaging()`.
- Otherwise it logs `Seeding is only allowed in Development or Staging. Current environment: X.`, sets `Environment.ExitCode = 1`, and returns without starting the host.
- The `seeder` profile sets `ASPNETCORE_ENVIRONMENT=Development`; running the built DLL directly does not.

## How it runs

`MyERP.Infrastructure/Seeding/DatabaseSeeder.cs`:

1. Resolve `IEnumerable<ISeeder>` (auto-registered by `AssignableTo<ISeeder>()` from the Infrastructure assembly) and sort by `Order`.
2. Load all `SeederFlags` into a dictionary keyed by `Feature`.
3. For every seeder with no flag, insert one with `IsEnabled = true`.
4. `SaveChangesAsync` once.
5. For each seeder: skip when `IsEnabled == false` (log `Seeder 'X' is disabled; skipping.`), otherwise `SeedAsync(db, ct)`, then set `LastRunAtUtc` and save.

Current seeders:

| Seeder | Feature | Order | Guard |
|---|---|---|---|
| `CategorySeeder` | `SeederFeatures.Categories` | 10 | skips names that already exist |
| `ProductSeeder` | `SeederFeatures.Products` | 20 | skips existing SKUs; skips products whose category is missing |

Both are safe to re-run. `ProductSeeder` depends on `CategorySeeder` having run first (hence `Order`).

## Symptom → cause → fix

| Symptom | Cause | Fix |
|---|---|---|
| Exit code 0, `Seeding finished.`, but no new rows | data already exists and the seeder skips it, or the flag is disabled | inspect `SeederFlags`; delete rows or re-enable the flag |
| `Seeder 'Products' is disabled; skipping.` | `SeederFlags.IsEnabled = false` | `UPDATE SeederFlags SET IsEnabled = 1 WHERE Feature = 'Products'` |
| Flag row exists but the seeder never appears in the log | seeder is not discovered: wrong assembly, does not implement `ISeeder`, or `AddInfrastructureLayer` was not called | put it in Infrastructure, implement `ISeeder` |
| `ArgumentException: An item with the same key has already been added` | two seeders return the same `Feature` string | make `Feature` unique |
| `Invalid object name 'SeederFlags'` (or `Categories`) | migrations not applied | `.\Scripts\Update-Database.ps1` — seeding never creates schema |
| `Unable to resolve service for type 'DatabaseSeeder'` | the `--seed` branch ran without the infrastructure registration | ensure `AddInfrastructureLayer` is called before `builder.Build()` |
| Products skipped with `category 'Beverages' does not exist` | `CategorySeeder` did not run (wrong order, disabled flag, or categories deleted) | fix categories first, then re-run |
| Warning about environment + exit code 1 | not Development/Staging | use the `seeder` profile |

## Verify

```sql
SELECT Feature, IsEnabled, LastRunAtUtc FROM SeederFlags ORDER BY Feature;
SELECT COUNT(*) FROM Categories;
SELECT COUNT(*) FROM Products;
```

Expected after a clean first run: three categories, eight products, both flags enabled with `LastRunAtUtc` set.

Headers are not involved; the seeder writes directly through `ApplicationDbContext`.

## Don't

- Don't enable seeding in Production.
- Don't rely on `--seed` to create tables — it runs after migrations and assumes the schema exists.
- Don't make seeders non-idempotent; `ISeeder` requires them to be safe to run repeatedly.
- Don't reorder `Order` values casually: `ProductSeeder` needs `CategorySeeder` first.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
