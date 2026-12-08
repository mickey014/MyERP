---
name: MyERP Idempotency Debugging
description: Use when a POST can be submitted twice, a create request returns "This idempotency key was already used with different data", an empty key is rejected, or duplicate rows appear despite IIdempotentCommand.
---

# MyERP idempotency debugging

`MyERP.Application/Behaviors/IdempotencyBehavior.cs` is an open-generic MediatR pipeline behavior registered by `AddApplicationMessaging()`.

## The gate (read this first)

```csharp
if (request is not IIdempotentCommand command || typeof(TResponse) != typeof(Result))
    return await next();
```

Protection only engages when **both** are true:

1. the request implements `MyERP.Application.Abstractions.Messaging.IIdempotentCommand` (`Guid IdempotencyKey { get; }`);
2. the declared response is exactly `Result`.

`Result<T>` is a separate record (`Common/ResultOfT.cs`) and therefore **silently bypasses the behavior**. A command that returns `Result<T>` gets no duplicate protection, no error, nothing in the log. This is the most common false "it doesn't work" report.

## How a key is processed

| Situation | Behaviour |
|---|---|
| key is `Guid.Empty` | `Result.Failure("A valid idempotency key is required.")` (`Validation`), handler never runs |
| first use | `store.Register` stages an `IdempotencyRecords` row in the scoped `DbContext`; the handler's `CommitAsync()` saves it in the **same transaction** as the business change |
| same key, same payload | handler does not run; returns `Result.Success()` |
| same key, different payload | `Result.Conflict("This idempotency key was already used with different data.")` |
| handler returns a failed `Result` | staged row is **detached**, so the key stays usable for a corrected retry |
| handler/DB throws | same detach, then it re-checks for a committed twin; if found, returns success (concurrent double-submit resolved), otherwise the exception propagates |
| two identical requests race | primary key `(IdempotencyKey, Scope)` lets exactly one commit; the loser is classified as a repeat |

Details:

- `Scope = typeof(TRequest).Name` — renaming the command changes its scope and orphans old rows.
- `RequestHash` is SHA-256 over `JsonSerializer.SerializeToUtf8Bytes(request)`, stored as 64 hex chars.
- `FindRequestHashAsync` uses `AsNoTracking()` so it sees only **committed** keys, never the one staged by the current request.
- Replay returns bare success: no stored response payload. A command that must return a value (new ID) cannot be replayed correctly — `docs/CQRS.md` says this needs an extra column.
- No cleanup job exists; `CreatedAtUtc` is indexed for one.

## Form contract (the category example)

- `CategoriesController.Create` GET issues `Guid.NewGuid()` into `CategoryFormViewModel.IdempotencyKey` (`CategoriesController.cs`).
- `_CategoryForm.cshtml` posts `<input type="hidden" name="IdempotencyKey" value="@Model.IdempotencyKey" />` — deliberately **not** `asp-for`, so a reposted value does not override the freshly issued key.
- The form has `data-submit-once`; `wwwroot/js/site.js` disables submit buttons after the first submit.
- On a failed command the controller re-renders with the **same** key (a failed attempt never consumes it). On a bind failure without a usable key it issues a new one.

## Symptom → cause → fix

| Symptom | Cause | Fix |
|---|---|---|
| Double-click creates two categories | hidden `IdempotencyKey` missing, `data-submit-once` missing, or the POST path generates a new `Guid` per request | post the key issued by GET; never regenerate it inside POST |
| `This idempotency key was already used with different data.` | same key sent with a changed payload (edit after submit, or key reused across actions) | issue one key per intended action; after a real edit, get a new form |
| `A valid idempotency key is required.` | key did not bind (`Guid.Empty`) — missing input, wrong field name, or JS cleared it | field must be named `IdempotencyKey` |
| Second submit is a no-op success, no error | correct behaviour — the first commit owns the key | none |
| Duplicate rows even though the command implements `IIdempotentCommand` | response type is `Result<T>` (gate rejects it), or the handler never calls `CommitAsync()` so the key is never persisted | return `Result`, and commit once |
| `Cannot insert duplicate key row in object 'dbo.IdempotencyRecords' with unique index 'PK_IdempotencyRecords'` | a genuine race that escaped the `catch` classification, or `Scope` differs between the twin requests | investigate the command name/scope and the handler's commit |
| `Invalid object name 'IdempotencyRecords'` | migration not applied | `.\Scripts\Update-Database.ps1` |

## Verify the fix

```sql
SELECT IdempotencyKey, Scope, RequestHash, CreatedAtUtc
FROM IdempotencyRecords
ORDER BY CreatedAtUtc DESC;
```

Reproduce a double submit: open `/POS/Categories/Create`, submit, then resend the exact same POST (DevTools → Network → **Resend**, or temporarily remove JS and press the button twice). Correct result: one category row, one `IdempotencyRecords` row, both responses report success.

## Don't

- Don't add `IIdempotentCommand` to update/activate/deactivate — they are naturally repeat-safe and end in the same state.
- Don't assume `Result<T>` commands are covered; they are not, and nothing warns you.
- Don't store the key in session, TempData, or a `Guid.NewGuid()` inside the POST action.
- Don't delete `IdempotencyRecords` rows that are still inside a user's editing window; without them a retry duplicates the write.

Repo-wide conventions (project map, DI/EF wiring, commands): `docs/AGENTS-detail.md`.
