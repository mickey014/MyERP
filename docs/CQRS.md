# CQRS in MyERP

Commands (change state) and queries (read data) are separate classes with
separate handlers, dispatched through MediatR. Business rules live in the
Domain layer; handlers only orchestrate.

```
Web  ->  Application (messages + handlers)  ->  Domain (entities, rules, contracts)
                                                  ^
Infrastructure implements the Domain/Application contracts (EF Core)
```

## Application layer folders

```
MyERP.Application/
  Commands/<Feature>/         the request:   CreateCategoryCommand            (ICommand)
  CommandHandlers/            ONE class per feature, one Handle method per command
                              (CategoryCommandHandlers: Create/Update/Activate/Deactivate)
  Queries/<Feature>/          the request:   GetCategoriesQuery               (IQuery<T>)
                              + the read-side contract ICategoryQueryRepository
  QueryHandlers/              ONE class per feature, one Handle method per query
                              (CategoryQueryHandlers: GetCategories, GetCategoryById)
  ReadModels/<Feature>/       what queries return: CategoryReadModel
  Abstractions/Messaging/     ICommand, ICommand<T>, IQuery<T> + handler interfaces (on top of MediatR)
  Common/                     Result / Result<T>
```

One type per file. The handler folders hold one class per feature with a `Handle` overload per request (MediatR allows one class to implement several `IRequestHandler<,>`).

## Domain layer

```
MyERP.Domain/
  Entities/             one model, used directly by EF Core. Business rules and state
                        changes are methods on the entity (Category.Create / Update /
                        Activate / Deactivate, Sale.Voided(), Customer.Deactivate(), ...)
  Services/             rules that need more than one entity or a repository
                        (CategoryDomainService: unique category name)
  Exceptions/           DomainException(ErrorKind, message): thrown when a rule is broken
  Enums/                SaleStatus, InventoryTransactionType, ErrorKind
  RepositoryInterface/  IGenericRepository<TEntity>, ICategoryRepository
  Modules/              Module
```

## How a request flows

1. The controller binds a **request DTO** (`CategoryRequestDto`, Application layer), puts it in a command (`new CreateCategoryCommand(request)`) and calls `sender.Send(...)`.
2. The command handler asks the **entity** to apply the change (`Category.Create(...)` /
   `category.Update(...)`), asks the **domain service** for cross-entity rules
   (`EnsureNameIsAvailableAsync`), stages the aggregate with `AddAsync` / `UpdateAsync`,
   and calls `CommitAsync()` once.
3. A broken rule is a `DomainException`; the handler turns it into `Result.Failure(exception)`
   (kind `Validation` / `Conflict`). A missing row is `Result.NotFound(...)`.
4. For reads, the controller maps the read model to a **view model** (`categories.ToIndexViewModel()`) and returns it to the view.
   For writes, it maps the `Result` to a view, redirect, or 404 with the helpers in
   `MyERP.Web/Extensions/ControllerResultExtensions.cs`.

Queries skip the domain: `ICategoryQueryRepository` projects rows straight into read models
(`AsNoTracking` + `Select`), and the query handler returns them.

## Rules

* No business rule in a controller or handler: put it on the entity, or in a domain service.
* Commands return `Result`; queries return read models and never change state.
* Updating = load the tracked entity, call its method, `UpdateAsync(entity)`, `CommitAsync()`.
  EF saves the change in one transaction. `UpdateAsync` only attaches when the entity is
  detached, so a tracked load still writes just the changed columns.
* Entities have private setters for anything that has rules; create them with factory methods (`Category.Create`).

## Adding a feature

1. Domain: add/extend the entity (rules as methods), a domain service if a rule needs a repository, and a repository interface if needed.
2. Command: `Commands/<Feature>/XxxCommand.cs` + a `Handle` method (and the interface on the class) in `CommandHandlers/<Feature>CommandHandlers.cs`.
3. Query: `Queries/<Feature>/GetXxxQuery.cs` + a `Handle` method (and the interface on the class) in `QueryHandlers/<Feature>QueryHandlers.cs` + `ReadModels/<Feature>/XxxReadModel.cs`.
4. Infrastructure: implement the repository methods you added (`*Repository` classes are registered automatically).
5. Controller: inject `ISender`; write DTOs go under `Application/Dtos/<Feature>/`, view models and their mappings under `Web/.../ViewModels/<Feature>/`.

No DI registration is needed: `AddMediatR` registers every handler in the Application assembly,
`*DomainService` classes are registered by `AddApplicationLayer`, and `*Repository` classes by `AddInfrastructureLayer`.

## MediatR

`ICommand`, `ICommand<T>` and `IQuery<T>` extend MediatR's `IRequest<>`; the handler interfaces extend
`IRequestHandler<,>`. The package is pinned to **12.5.0**, the last Apache-2.0 release. From v13 MediatR
needs a commercial license key (a free community tier exists), so upgrade deliberately.

## DTOs and view models

| | Where | Class | Used by |
|---|---|---|---|
| Write | Application: `Dtos/<Feature>/` | `CategoryRequestDto` (Name, Description + validation attributes) | bound by the Create/Edit POST actions and carried inside the commands (`CreateCategoryCommand(Request)`, `UpdateCategoryCommand(CategoryId, Request)`) |
| Read | Web: `Modules/<Module>/ViewModels/<Feature>/` | `CategoryIndexViewModel`, `CategoryItemViewModel`, `CategoryFormViewModel` | what the list page and the Create/Edit pages display |
| Mapping | Web, next to the view models | `CategoryViewModelMappings` (extension methods) | the only place that builds view models, from a read model or from a posted request DTO |

The write DTO has no `Id`: which category is updated is the command's `CategoryId`, taken from the route. After a failed post the controller shows the form again as a `CategoryFormViewModel` built from the DTO, so the user keeps what they typed.

## Idempotency keys (write actions that must not run twice)

`CreateCategoryCommand` carries an `IdempotencyKey` and implements `IIdempotentCommand`.
Update / activate / deactivate end in the same state however often they run, so they need no key.

How it works (`Application/Behaviors/IdempotencyBehavior.cs`, a MediatR pipeline behavior):

| Situation | Result |
|---|---|
| first use of a key | the handler runs; the key is saved by the **same commit** as the category (`IdempotencyRecords` table) |
| same key, same data again | handler is **not** run again; answered as success |
| same key, different data | `Conflict` |
| empty key | `Validation` failure |
| the command failed | the key is **not** used up; fix the input and resend with the same key |
| two identical requests at the same instant | the table's primary key `(IdempotencyKey, Scope)` lets one commit; the other is recognised and answered as a repeat |
| the database fails | the error reaches the caller; nothing is saved; the key is free for a retry |

The key is issued by the Create page (`Guid.NewGuid()` in a hidden field), kept when the form is shown again after an
error, and posted back as `IdempotencyKey`. `data-submit-once` on the form (see `site.js`) also stops a second click.

To make another command idempotent: add `IIdempotentCommand` to its record and put a key in the form that sends it.
Nothing else changes. A command that must return a value on replay needs the value stored too (add a column).

Not built yet: deleting old rows. `IdempotencyRecords.CreatedAtUtc` is indexed for a cleanup job (e.g. delete rows older than 24 h).

## Tests and smoke checks

Automated coverage lives in `tests/` (see `docs/TESTING.md`):

- `tests/MyERP.UnitTests` — entities, domain services, handlers, idempotency behavior.
- `tests/MyERP.IntegrationTests` — the full MVC pipeline over EF InMemory, including
  idempotent replay and the write flows.
- `tests/MyERP.SeleniumTests` — opt-in real-data browser journeys
  (`MYERP_E2E=1` + `MYERP_E2E_WRITES=1`; run via `.\Scripts\Run-Selenium.ps1`).

Run them with `dotnet test MyERP.slnx`. Beyond that:

- `docs/SMOKE-TESTS.md` — Phase 1–5 manual checklist (routes, writes, seeding, regression) with SQL checks.
- `Scripts/Smoke-Test.ps1` — read-only route checker against a running app:

```powershell
.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164
```

It builds `MyERP.slnx`, requests every Phase 1–5 GET route, checks HTTP 200 and a page marker, prints PASS/FAIL,
and exits non-zero on failure.

A build alone is not enough: also run `--seed` and `dotnet ef migrations has-pending-model-changes` to catch
seeder and schema drift.
