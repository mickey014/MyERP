# MyERP Code Structure

## Solution

`MyERP.slnx` contains four application projects plus a script project:

```text
MyERP.Domain          no project references (entities, rules, contracts)
    ^
MyERP.Application     references Domain only
    ^
MyERP.Infrastructure  references Application + Domain
    ^
MyERP.Web             references Application + Infrastructure (startup host)
Scripts               placeholder project that carries the PowerShell scripts
```

- Target framework: `net10.0`; nullable and implicit usings are enabled everywhere.
- `MyERP.Web` is the only executable web host. There is no separate API project.
- Tests are three xUnit projects under `tests/`: `MyERP.UnitTests`,
  `MyERP.IntegrationTests` (EF InMemory over `WebApplicationFactory`), and
  `MyERP.SeleniumTests` (opt-in real-data browser journeys). See `docs/TESTING.md`.
- There is no CI workflow, lint config, or formatter config.

## Startup and composition

- `MyERP.Web/Program.cs` is the entry point. It builds the connection string from `ConnectionStrings:DefaultConnection`, registers `ApplicationDbContext` with SQL Server, then calls the three layer registrations.
- `MyERP.Web/DependencyInjection.cs`:
  - `AddPresentationLayer` registers AutoMapper profiles and ASP.NET Core Identity.
  - `AddInfrastructureLayer` registers MVC/Razor, `ModuleViewLocationExpander`, repositories, the idempotency store, and seeders.
  - `AddApplicationLayer` registers application services, domain services, MediatR, and pipeline behaviors.
- `Program.cs` also handles the explicit `--seed` switch before starting the web host. Seeding is allowed only in Development or Staging.
- Launch profiles in `MyERP.Web/Properties/launchSettings.json`: `development`, `seeder`, `staging`, `staging-seeder`.

## Request flow (CQRS)

```text
Controller
  -> command/query sent through MediatR (ISender)
     -> command handler or query handler
        -> entity/domain service/repository (writes)
        -> query repository + read model (reads)
  -> Result or view model returned to the controller
```

- Commands live in `MyERP.Application/Commands/<Feature>/`; command handlers live in `CommandHandlers/`.
- Queries live in `MyERP.Application/Queries/<Feature>/`; query handlers live in `QueryHandlers/`.
- A handler class is grouped by feature, not by request: one class implements several handler interfaces and exposes one `Handle` overload per command/query.
- Commands return `Result` or `Result<T>` from `MyERP.Application/Common/`.
- Expected failures are represented as `Result` values (`Validation`, `Conflict`, `NotFound`). Domain rule violations throw `DomainException` and are converted to a failed `Result`.
- Controllers are thin adapters: bind a request DTO, send a command/query, map the outcome to a view, redirect, or 404. Write DTOs live in `Application/Dtos/<Feature>/`; web view models and mappings live in `MyERP.Web/Modules/<Module>/ViewModels/` and `MyERP.Web/Mappings/`.
- Shared controller result helpers live in `MyERP.Web/Extensions/ControllerResultExtensions.cs`.

## Domain project

`MyERP.Domain/`

- `Entities/`: EF Core entity models and business rules. Entities use private setters for rule-controlled state and factory methods such as `Category.Create(...)`.
- `Services/`: domain services for rules that need multiple entities or a repository, for example `CategoryDomainService`.
- `Exceptions/`: `DomainException` with an `ErrorKind`.
- `Enums/`: shared enums such as `ErrorKind`, `SaleStatus`, and `InventoryTransactionType`.
- `RepositoryInterface/`: write-side contracts such as `IGenericRepository<TEntity>` and `ICategoryRepository`. `UpdateAsync` / `DeleteAsync` / `DetachAsync` take the aggregate; handlers call `CommitAsync()` once.
- `Modules/`: module metadata model.

## Application project

`MyERP.Application/`

- `Commands/<Feature>/`: command records.
- `CommandHandlers/`: command handler classes.
- `Queries/<Feature>/`: query records and read-side repository contracts such as `ICategoryQueryRepository`.
- `QueryHandlers/`: query handler classes.
- `ReadModels/<Feature>/`: read-side result models.
- `Dtos/<Feature>/`: write-side request DTOs with validation attributes.
- `Abstractions/Messaging/`: `ICommand`, `ICommand<T>`, `IQuery<T>`, handler interfaces, and `IIdempotentCommand`.
- `Abstractions/`: cross-cutting contracts such as `IIdempotencyStore`.
- `Behaviors/`: MediatR pipeline behaviors; `IdempotencyBehavior` is the current one.
- `Common/`: `Result` and `Result<T>`.
- `Extensions/MessagingServiceCollectionExtensions.cs`: `AddApplicationMessaging()` registers MediatR and pipeline behaviors.
- `Modules/`: DTOs shared with the web module navigation layer.
- `ApplicationLayerMarker.cs`: assembly marker used for scanning.

The Application project deliberately has no EF Core reference. Reads use read models and query repository contracts; writes use domain repository contracts.

## Infrastructure project

`MyERP.Infrastructure/`

- `Persistence/ApplicationDbContext.cs`: `IdentityDbContext<ApplicationUser>` and all `DbSet`s. It auto-discovers every `IEntityTypeConfiguration<T>` in the assembly, maps Identity tables to `admin`, and enforces module schemas.
- `Persistence/Schemas.cs`: schema name constants (one per module, plus `shared` and `platform`).
- `Persistence/Configurations/`: EF Core entity configurations for domain entities and infrastructure records. Each configuration maps its table to a module schema with `ToTable`.
- `Migrations/`: EF Core migrations and the model snapshot.
- `Repository/`: write-side repositories (`GenericRepository`, `CategoryRepository`) and read-side query repositories (`CategoryQueryRepository`).
- `Idempotency/`: `IdempotencyStore`, which stages keys in the request-scoped `ApplicationDbContext`.
- `Seeding/`: `ISeeder`, `DatabaseSeeder`, feature seeders, and `SeederFeatures`.
- `Razor/`: `ModuleViewLocationExpander` and the optional `[Module]` attribute.
- `Configurations/`: module navigation definitions (`POSNavigation`, `CRMNavigation`) and `ModuleRegistry`.
- `InfraAssemblyMarker.cs`: assembly marker used for repository/seeder scanning.

EF global conventions in `ApplicationDbContext`:

- every `decimal` maps to `decimal(18,2)`;
- every `DateTime` maps to `datetime2`.

## Web project

`MyERP.Web/`

- `Program.cs`: host, database registration, seeding switch, middleware, routing.
- `DependencyInjection.cs`: layer registration described above.
- `Controllers/`: only the root `HomeController`.
- `Modules/<Module>/Controllers/`: module controllers with absolute attribute routes.
- `Modules/<Module>/ViewModels/`: module-specific read/form view models.
- `Modules/<Module>/Views/`: module MVC views.
- `Modules/Module/`: shared dashboard, module card, sidebar, and placeholder view models/views.
- `Views/Shared/`: root layout, navbar, validation partials, breadcrumb, module card, and sidebar view component views.
- `ViewComponents/`: `POSSidebarViewComponent` and `CRMSidebarViewComponent`.
- `Mappings/`: AutoMapper profiles, registered from the presentation assembly.
- `Extensions/`: controller result helpers.
- `wwwroot/`: static assets, including `js/site.js` for theme, toasts, confirmations, and submit-once behavior.

### Module view resolution

ASP.NET Areas are not used. Module controllers live under `Modules/<Module>/Controllers` and rely on the `ModuleViewLocationExpander`, which:

1. reads the module from `[Module("Name")]` or from the controller namespace segment after `Modules`;
2. adds `/Modules/{Module}/Views/{Controller}/{Action}.cshtml`;
3. adds `/Modules/{Module}/Views/Shared/{Action}.cshtml`;
4. keeps the default MVC view locations as fallback.

Each module has its own `_ViewStart.cshtml`: POS uses `_POSLayout.cshtml`, CRM uses `_CRMLayout.cshtml`, and the shared Module area uses the root `_Layout.cshtml`.

### Modules

- POS controllers: `Dashboard`, `Terminal`, `Products`, `Categories`, `Sales`, `Payments`, `Returns`, `Inventory`.
- CRM controllers: `Dashboard`, `Customers`, `Leads`, `Opportunities`, `Activities`, `FollowUps`.
- Module cards are defined in `ModuleRegistry`; sidebar links are defined in `POSNavigation` and `CRMNavigation`.

## Idempotency

- Commands that must not run twice implement `IIdempotentCommand` and carry an `IdempotencyKey`.
- `IdempotencyBehavior<TRequest, TResponse>` checks the key before running the handler.
- `IdempotencyStore` uses the same scoped `ApplicationDbContext`, so the key record is saved by the same commit as the business change.
- A failed command detaches the staged key so the caller can retry with the same key.
- `IdempotencyRecords` has primary key `(IdempotencyKey, Scope)`.
- The current examples are category, product, customer, lead, and opportunity creation, lead conversion, and stock adjustment; each form posts a hidden `IdempotencyKey` and uses `data-submit-once`.

## Seeding

- Run with `dotnet run --project MyERP.Web -- --seed` or the `seeder` launch profile.
- `DatabaseSeeder` orders `ISeeder` implementations by `Order`.
- Each seeder has a feature name; `SeederFlags` rows enable or disable it.
- Missing flags are created enabled on the first seed run.
- Current features: `Categories`, `Products`, `Inventory` (backfills a stock row for products that lack one), `PosDemo`, and `CrmDemo` (demo customers, leads, and opportunities).

## Database workflow

The database uses one schema per module (`shared`, `admin`, `pos`, `crm`,
`inventory`, `platform`; future `reports`, `purchasing`, `accounting`, `hr`,
`payroll`, `portal`). EF Core migrations are created in `MyERP.Infrastructure`
while `MyERP.Web` supplies configuration as the startup project. Manual SQL
must qualify module tables with the schema (for example `pos.Sales`).

From the repository root:

```powershell
dotnet build MyERP.slnx
.\Scripts\Add-Migration.ps1 -Name DescriptiveName
.\Scripts\Update-Database.ps1
.\Scripts\List-Migrations.ps1
.\Scripts\Remove-Migration.ps1
```

The `-Name` parameter is defined by `Scripts/Add-Migration.ps1`. `Scripts/README.md` shows `-MigrationName`, which does not match the script.

## DI conventions

No manual registration is needed for classes following these naming conventions:

- `*Repository` in Infrastructure: registered as implemented interfaces, scoped;
- `ISeeder` implementations in Infrastructure: registered scoped;
- `*Service` in Application: registered as implemented interfaces, scoped;
- `*DomainService` in Domain: registered as self, scoped;
- MediatR handlers in Application: registered by `AddApplicationMessaging()`.

## Extending the app

Adding a feature:

1. Add or extend the domain entity and its rules; add a domain service if the rule needs more than one entity or a repository.
2. Add command/query records and the matching `Handle` methods.
3. Add read models and query repository contracts for the read side.
4. Implement repositories/query repositories and EF configurations in Infrastructure.
5. Add DTOs, view models, mappings, controller actions, and module views in Web.
6. Add a migration if the persistence model changed.
7. Add the matching tests (unit for rules/handlers, integration for routes and
   forms, a real-data Selenium journey) and run `dotnet build MyERP.slnx`,
   `dotnet test MyERP.slnx`, and `.\Scripts\Run-Selenium.ps1`. See
   `docs/TESTING.md`.

Adding a module:

1. Create `MyERP.Web/Modules/<Module>/Controllers`, `ViewModels`, and `Views`.
2. Add a module `_ViewStart.cshtml` and `_ViewImports.cshtml`.
3. Add navigation in `MyERP.Infrastructure/Configurations` and a module card in `ModuleRegistry`.
4. Add sidebar view component/view if the module needs a dedicated sidebar.
