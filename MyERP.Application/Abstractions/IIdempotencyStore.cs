namespace MyERP.Application.Abstractions;

/// <summary>
/// Remembers which idempotency keys have already been used, and with what data.
/// <see cref="Register"/> only stages the key in the current unit of work: it is
/// saved by the same commit as the business change, so both succeed or neither does.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>The request hash saved for this key and scope, or null if the key was never used.</summary>
    Task<string?> FindRequestHashAsync(Guid key, string scope, CancellationToken cancellationToken);

    /// <summary>Stages the key. Nothing is saved until the handler's own commit.</summary>
    void Register(Guid key, string scope, string requestHash);

    /// <summary>Unstages a key that was registered but whose command did not succeed.</summary>
    void Discard(Guid key, string scope);
}
