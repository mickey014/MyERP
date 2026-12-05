namespace MyERP.Infrastructure.Persistence;

/// <summary>
/// "This key was already used for this kind of command, with data that hashes
/// to RequestHash." Saved in the same transaction as the business change.
/// The composite primary key is what makes concurrent double-submits safe.
/// </summary>
public class IdempotencyRecord
{
    public Guid IdempotencyKey { get; set; }

    /// <summary>The command type, so one key can never collide across different commands.</summary>
    public string Scope { get; set; } = string.Empty;

    public string RequestHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
