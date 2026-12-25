namespace MyERP.Application.Abstractions.Messaging;

/// <summary>
/// A command that must take effect at most once, however many times the same
/// request arrives (double-click, retry, refresh). The caller creates the key
/// once per intended action and sends the same key with every repeat.
/// </summary>
public interface IIdempotentCommand
{
    Guid IdempotencyKey { get; }
}
