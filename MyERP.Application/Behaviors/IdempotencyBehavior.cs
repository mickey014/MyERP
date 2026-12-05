using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using MyERP.Application.Abstractions;
using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Common;

namespace MyERP.Application.Behaviors;

/// <summary>
/// MediatR pipeline step that makes <see cref="IIdempotentCommand"/>s safe to repeat.
///
///  * first use of a key  -> run the command; the key is saved in the SAME commit
///  * repeat, same data   -> do not run the command again; answer with success
///  * repeat, other data  -> Conflict (the key was meant for a different request)
///  * failed command      -> the key is NOT consumed, so the caller can fix the
///                           input and send again with the same key
///  * two identical requests at the same moment -> the database's primary key lets
///    exactly one commit; the other is recognised below and answered as a repeat
/// Requests that are not idempotent commands pass through untouched.
/// </summary>
public sealed class IdempotencyBehavior<TRequest, TResponse>(IIdempotencyStore store)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IIdempotentCommand command || typeof(TResponse) != typeof(Result))
        {
            return await next();
        }

        if (command.IdempotencyKey == Guid.Empty)
        {
            return Reply(Result.Failure("A valid idempotency key is required."));
        }

        var key = command.IdempotencyKey;
        var scope = typeof(TRequest).Name;
        var requestHash = Hash(request);

        var stored = await store.FindRequestHashAsync(key, scope, cancellationToken);
        if (stored is not null)
        {
            return Reply(Repeat(stored, requestHash));
        }

        store.Register(key, scope, requestHash);

        try
        {
            var response = await next();

            if (response is Result { Succeeded: false })
            {
                store.Discard(key, scope);
            }

            return response;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            store.Discard(key, scope);

            // Did a twin of this request commit first? Then this is just a repeat.
            var committed = await store.FindRequestHashAsync(key, scope, cancellationToken);
            if (committed is null)
            {
                throw; // a genuine failure: let the caller see it
            }

            return Reply(Repeat(committed, requestHash));
        }
    }

    private static Result Repeat(string storedHash, string requestHash) =>
        storedHash == requestHash
            ? Result.Success()
            : Result.Conflict("This idempotency key was already used with different data.");

    private static TResponse Reply(Result result) => (TResponse)(object)result;

    private static string Hash(TRequest request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));
}
