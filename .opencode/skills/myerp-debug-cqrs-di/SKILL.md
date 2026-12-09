---
name: MyERP CQRS and DI Debugging
description: Use when a MediatR request has no handler, `Unable to resolve service for type` appears, a command "succeeds" but nothing is saved, or a failed command shows no message in the form.
---

# MyERP CQRS + DI debugging

Request flow:

```text
Controller (thin adapter, ISender)
  -> MediatR
     -> IdempotencyBehavior<,> (only for IIdempotentCommand returning exactly Result)
        -> CommandHandler / QueryHandler
           -> entity + *DomainService + *Repository (writes, CommitAsync once)
           -> *QueryRepository + ReadModel (reads, AsNoTracking)
  -> Result or read model back to the controller
```

## Fast triage

1. `dotnet build MyERP.slnx` — handler signature mismatches are compile errors, not runtime ones.
2. Read the exception type: DI resolution vs. handler not found vs. a `Result` failure are three different bugs.
3. Lower EF logging to see the SQL (`appsettings.Development.json`):

```json
"Logging": { "LogLevel": { "Microsoft.EntityFrameworkCore.Database.Command": "Information" } }
```

Fastest check: reproduce in `tests/MyERP.IntegrationTests` (EF InMemory over the real pipeline), then confirm with `dotnet run --project MyERP.Web` and real HTTP. See `docs/TESTING.md`.

## Symptom → cause → fix

| Symptom (searchable text) | Cause | Fix |
|---|---|---|
| `No service for type 'MediatR.IRequestHandler`2[...]' has been registered` or "Handler was not found for request of type" | handler does not implement the matching closed interface, lives outside `MyERP.Application`, or returns the wrong type (`Result` vs `Result<T>`) | make the class implement `ICommandHandler<TCommand>` / `IQueryHandler<TQuery,TResult>` from `Application/Abstractions/Messaging` |
| `Unable to resolve service for type 'MyERP.Infrastructure.Repository.CategoryRepository'` | the class is registered only as its interface (`AsImplementedInterfaces`), but the consumer injects the concrete type | inject `ICategoryRepository` / `IGenericRepository<T>` |
| `Unable to resolve service for type 'IMyThing'` | class name lacks the scanned suffix, or it is in the wrong assembly | rename to `*Repository` / `*Service` / `*DomainService`, or add a manual registration |
| Command returns success but the row is unchanged | handler never called `CommitAsync()`; repositories only stage changes on the shared `ApplicationDbContext` | call `CommitAsync()` once at the end of the handler |
| Form shows the generic "The request could not be completed." | controller ignored `result.Error` | call `this.AddResultError(result.Kind, result.Error, nameof(Dto.Field))` |
| Error appears at the top instead of next to the input | `AddResultError` only maps to a field when `Kind == ErrorKind.Conflict` | pass the right field name, or accept the summary |
| Two different handlers answer the same command | DI keeps the last registration silently | keep one handler class per feature, one `Handle` overload per request |

## DI conventions (Scrutor)

`MyERP.Web/DependencyInjection.cs`:

| Rule | Assembly | Lifetime | Registration |
|---|---|---|---|
| class name ends with `Repository` | Infrastructure | scoped | `AsImplementedInterfaces` |
| implements `ISeeder` | Infrastructure | scoped | `AsImplementedInterfaces` |
| class name ends with `Service` | Application | scoped | `AsImplementedInterfaces` |
| class name ends with `DomainService` | Domain | scoped | `AsSelf` |
| MediatR handlers | Application | transient | `AddApplicationMessaging()` |
| `IIdempotencyStore` → `IdempotencyStore` | Infrastructure | scoped | manual |
| `IGenericRepository<>` → `GenericRepository<>` | Infrastructure | scoped | manual (open generic) |
| `DatabaseSeeder` | Infrastructure | scoped | manual |

Pitfalls:

- `AsImplementedInterfaces` registers **nothing** for a class with zero interfaces, and the `EndsWith("Repository")` filter **skips open generics** because `typeof(GenericRepository<>).Name` is ``GenericRepository`1``. `IGenericRepository<TEntity>` therefore comes from the manual `AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>))` registration; a closed `IGenericRepository<Category>` still resolves to `CategoryRepository` because closed registrations win.
- `*DomainService` also matches `EndsWith("Service")`, but it lives in the Domain assembly, so the Application scan never sees it. Keep it there.
- Scanned classes are registered by interface only. If a consumer needs the concrete class too, add `.AsSelf()` (the domain-service scan is the existing example).
- `services.Scan(...)` is silent when it matches nothing. A typo in a suffix is a runtime error on first request, not a build error.

## Where handlers live

- One class per feature: `CommandHandlers/CategoryCommandHandlers.cs` implements `ICommandHandler<CreateCategoryCommand>`, `ICommandHandler<UpdateCategoryCommand>`, etc., with one `Handle` overload each.
- Handler interfaces: `ICommandHandler<T>` (returns `Result`), `ICommandHandler<T,TResult>`, `IQueryHandler<T,TResult>` (see `MyERP.Application/Abstractions/Messaging/`).
- Queries return read models only. Reads bypass the domain: `ICategoryQueryRepository` projects `AsNoTracking()` rows straight into `ReadModels/<Feature>/`.
- MediatR is pinned to **12.5.0** (last Apache-2.0 release). Do not bump to 13+ without a licensing decision.

## Result semantics

`MyERP.Application/Common/Result.cs`, `MyERP.Domain/Enums/ErrorKind.cs`:

| Factory | Kind | Typical controller response |
|---|---|---|
| `Result.Success()` | `None` | redirect + flash |
| `Result.Failure(string)` | `Validation` | re-show form, `AddResultError` |
| `Result.NotFound(string)` | `NotFound` | `return NotFound()` |
| `Result.Conflict(string)` | `Conflict` | re-show form, error beside the conflicting field |
| `Result.Failure(DomainException)` | `exception.Kind` | same as the kind above |

`DomainException` is thrown by entities/domain services and caught inside the handler (`catch (DomainException e) { return Result.Failure(e); }`). A handler that forgets the `catch` turns a duplicate name into a 500.

## Verify the fix

- `POST /POS/Categories/Create` with a duplicate name → form redisplays with the message beside **Name** and HTTP 200 (not 500).
- `GET /POS/Categories` → rows from `ICategoryQueryRepository`.
- Console shows one `INSERT` per write, not zero.

## Don't

- Don't add manual registrations for `*Repository`, `*Service`, `*DomainService`, `ISeeder`, or MediatR handlers.
- Don't put business rules in handlers or controllers — entities (`Category.Create`, `category.Update`) and `*DomainService` own them.
- Don't split one feature across several handler classes to "organise" it.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
