using Microsoft.AspNetCore.SignalR;
using MyERP.Application.Abstractions.Security;

namespace MyERP.Web.Hubs;

/// <summary>
/// Pushes the SessionEnded event over SignalR. Delivery is best-effort: the
/// cookie validation check still rejects the user on their next request, and
/// the browser script checks status when the connection drops.
/// </summary>
public sealed class SignalRSessionNotifier(
    IHubContext<SessionHub> hub,
    ILogger<SignalRSessionNotifier> logger) : ISessionNotifier
{
    public async Task NotifySessionEndedAsync(
        string userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await hub.Clients.User(userId).SendAsync("SessionEnded", new { reason }, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not push SessionEnded to user {UserId}; their next request will be rejected.",
                userId);
        }
    }
}
