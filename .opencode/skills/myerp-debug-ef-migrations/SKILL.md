---
name: MyERP EF Migrations Debugging
description: Use when the app throws `Invalid object name` / `Invalid column name`, `dotnet ef` cannot build or find the DbContext, a model change produced an empty migration, or pending model changes are reported.
---

# MyERP EF migrations debugging

Key fact: **nothing applies migrations at runtime.** `Program.cs` never calls `Migrate()` or `EnsureCreated()`, so the database only matches the model after `.\Scripts\Update-Database.ps1` (or `dotnet ef database update`) has been run.

## Layout

- `MyERP.Infrastructure/Persistence/ApplicationDbContext.cs` — `IdentityDbContext<ApplicationUser>`, every `DbSet`, global conventions, and `ApplyConfigurationsFromAssembly`.
- `MyERP.Infrastructure/Persistence/Configurations/` — one `IEntityTypeConfiguration<T>` per entity.
- `MyERP.Infrastructure/Migrations/` — `InitialCreate`, `SyncModelChanges`, `AddIdempotencyRecords`, `AddSeederFlags`, plus `ApplicationDbContextModelSnapshot.cs`.
- `Scripts/*.ps1` — the supported entry points (migrations target Infrastructure, Web is the startup project).

Package versions are **10.0.12** across EF Core, SqlServer, Design, and Tools. Match `dotnet-ef` to that.

## Fast triage

```powershell
dotnet build MyERP.slnx
.\Scripts\List-Migrations.ps1
.\Scripts\Update-Database.ps1
```

Then check history and a table:

```sql
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId DESC;
SELECT TOP 1 * FROM SeederFlags;
```

## Symptom → cause → fix

| Symptom (searchable text) | Cause | Fix |
|---|---|---|
| `Microsoft.Data.SqlClient.SqlException: Invalid object name 'Categories'` (or `IdempotencyRecords`, `SeederFlags`, `AspNetUsers`) | migration not applied to the configured database | `.\Scripts\Update-Database.ps1` |
| `Invalid column name 'X'` after a code change | model edited without a migration, or an older migration was applied | add a migration, then update |
| `Unable to create an object of type 'ApplicationDbContext'` / `dotnet ef` fails before doing anything | startup project cannot build **or** `Program.Main` throws on the missing connection string | `dotnet build`; set `ConnectionStrings:DefaultConnection` in user secrets |
| `dotnet ef` produces an empty migration | the configuration class is not discovered (not public, wrong namespace, not in Infrastructure, does not implement `IEntityTypeConfiguration<T>`) or only conventions changed | fix the configuration; re-add the migration |
| `The model for context has pending changes` / `PendingModelChangesWarning` | model edited, snapshot stale | `.\Scripts\Add-Migration.ps1 -Name <Name>` |
| `dotnet ef` is not recognized | CLI tool missing | `dotnet tool install --global dotnet-ef --version 10.0.12` |
| `Scripts/README.md` example fails with "parameter cannot be found" | README says `-MigrationName`; the script's parameter is `-Name` | use `-Name` |

## Adding a column or table

1. Add/modify the entity in `MyERP.Domain/Entities` (rules as methods, private setters).
2. Add the `DbSet<T>` in `ApplicationDbContext`.
3. Add `Persistence/Configurations/<Entity>Configuration.cs` — auto-discovered, no registration list to update.
4. `.\Scripts\Add-Migration.ps1 -Name DescriptiveName`
5. Read the generated `Up`/`Down` before applying.
6. `.\Scripts\Update-Database.ps1`

Do **not** repeat `HasPrecision(18,2)` on `decimal` or `HasColumnType("datetime2")` on `DateTime`. `ConfigureConventions` already maps every decimal to `decimal(18,2)` and every `DateTime` to `datetime2`. Explicit repeats are redundant and drift when the convention changes.

## Design-time notes

- There is no `IDesignTimeDbContextFactory`. EF runs `Program.Main` and intercepts at `builder.Build()`.
- Because `Program.cs` reads the connection string *before* `builder.Build()`, EF tooling needs `ConnectionStrings:DefaultConnection` present. A missing key throws the startup error; an empty value is tolerated for `migrations add` but fails on `database update`.
- `Microsoft.EntityFrameworkCore.Tools` is referenced from Infrastructure, so Package Manager Console commands also work, but prefer the repo scripts.

## Verify the fix

```powershell
dotnet ef migrations has-pending-model-changes `
  --project .\MyERP.Infrastructure\MyERP.Infrastructure.csproj `
  --startup-project .\MyERP.Web\MyERP.Web.csproj
```

Exit code 0 / "No changes" means the snapshot matches the model.

## Don't

- Don't add `EnsureCreated()` or `Database.Migrate()` to the app to paper over a missing table.
- Don't hand-edit `ApplicationDbContextModelSnapshot.cs` or a generated `*.Designer.cs`.
- Don't run `Update-Database` against a shared or production database.
- Don't delete migrations that have already been applied somewhere.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
