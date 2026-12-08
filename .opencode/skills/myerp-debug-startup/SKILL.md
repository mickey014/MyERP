---
name: MyERP Startup Debugging
description: Use when MyERP.Web fails to start or serve - missing or empty DefaultConnection, SQL login failures, wrong port or profile, ASPNETCORE_ENVIRONMENT surprises, `--seed` refusing to run, or a blank error page outside Development.
---

# MyERP startup debugging

`MyERP.Web` is the only host. Run everything from the repo root.

Startup order in `MyERP.Web/Program.cs`:

1. read `ConnectionStrings:DefaultConnection` (throws if the key is missing)
2. `AddDbContext<ApplicationDbContext>` with `UseSqlServer`
3. `AddPresentationLayer` → `AddInfrastructureLayer` → `AddApplicationLayer`
4. `builder.Build()`
5. `--seed` switch (exits before the web host starts)
6. exception handler, HTTPS redirect, routing, static assets

## Fast triage

```powershell
dotnet build MyERP.slnx
dotnet user-secrets list --project MyERP.Web
dotnet run --project MyERP.Web
```

Read the **first** exception in the console. Later ones are usually rethrows from middleware.

## Symptom → cause → fix

| Symptom (searchable text) | Cause | Fix |
|---|---|---|
| `InvalidOperationException: Connection string 'DefaultConnection' wat not found in appsettings.json` — note the typo `wat` | the key is absent entirely, so the `?? throw` on `Program.cs` fires | set the user secret below |
| App starts, then the first DB page throws `The ConnectionString property has not been initialized` or a SQL login/network error | checked-in `appsettings.json` has `"DefaultConnection": ""`; an empty string passes the `??` null check and fails later | set the real value in user secrets |
| `SqlException` login failed for user | secret points at a server/user the machine cannot use | fix the secret; LocalDB: `Server=(localdb)\\MSSQLLocalDB;Database=MyERP;Trusted_Connection=True` |
| `Unable to resolve service for type 'X'` during startup | a DI convention was not met — see `myerp-debug-cqrs-di` | fix registration/name |
| `dotnet run` exits immediately with code 1 and `Seeding is only allowed in Development or Staging` | `--seed` was passed outside Dev/Staging | use the `seeder` profile or set `ASPNETCORE_ENVIRONMENT=Development` |
| Blank or generic error page, no stack trace | environment is not Development, so `UseDeveloperExceptionPage` is skipped | run the `development` profile |
| Browser hangs/refuses on `http://localhost:5164` | `UseHttpsRedirection` always redirects to the https port | open `https://localhost:7025`, or `dotnet dev-certs https --trust` |

## Connection string

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=MyERP;Trusted_Connection=True;TrustServerCertificate=True" --project MyERP.Web
dotnet user-secrets list --project MyERP.Web
```

`<UserSecretsId>` is already set in `MyERP.Web/MyERP.Web.csproj`. Do not put the string in `appsettings.json` — the repo keeps it empty on purpose.

## Profiles and ports

From `MyERP.Web/Properties/launchSettings.json`:

| Profile | Environment | URLs | Notes |
|---|---|---|---|
| `development` (default) | Development | https://localhost:7025, http://localhost:5164 | developer exception page |
| `staging` | Staging | https://localhost:7026, http://localhost:5165 | `UseExceptionHandler("/Home/Error")` + HSTS |
| `seeder` | Development | http://localhost:5164 | `--seed` |
| `staging-seeder` | Staging | http://localhost:5165 | `--seed` |

```powershell
dotnet run --project MyERP.Web --launch-profile development
dotnet run --project MyERP.Web --launch-profile seeder
```

Running the built assembly directly (`dotnet MyERP.Web/bin/Debug/net10.0/MyERP.Web.dll`) **ignores `launchSettings.json`**, so `ASPNETCORE_ENVIRONMENT` is unset and the app behaves as Production.

## Known trap: `/Home/Error` does not exist

Non-Development uses `app.UseExceptionHandler("/Home/Error")`, but `MyERP.Web/Controllers/HomeController.cs` only defines `Index()` (which redirects to `/Modules`). An unhandled exception outside Development therefore re-executes into a 404 and the user sees a blank/generic page instead of `Views/Shared/Error.cshtml`.

Until an `Error` action is added, reproduce the failure with `ASPNETCORE_ENVIRONMENT=Development` to get the real stack trace.

## Verify the fix

- Console shows `Now listening on: https://localhost:7025`.
- `curl -k https://localhost:7025/` → 302 to `/Modules`, then 200.
- A DB-backed page (for example `/POS/Categories`) renders rows rather than throwing.

## Don't

- Don't add `Database.Migrate()` to `Program.cs` to fix "table not found" — schema is applied with `.\Scripts\Update-Database.ps1` (see `myerp-debug-ef-migrations`).
- Don't remove the `?? throw` guard; a missing secret should fail loudly.
- Don't assume `appsettings.json` holds secrets — it is intentionally empty.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
