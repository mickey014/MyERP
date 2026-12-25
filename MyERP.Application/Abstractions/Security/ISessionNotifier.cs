namespace MyERP.Application.Abstractions.Security;

/// <summary>
/// Tells a user's open browser sessions that they must end immediately.
/// Implementations are best-effort: the cookie/session validation remains the
/// authoritative backstop when a notification cannot be delivered.
/// </summary>
public interface ISessionNotifier
{
    Task NotifySessionEndedAsync(
        string userId,
        string reason,
        CancellationToken cancellationToken = default);
}
