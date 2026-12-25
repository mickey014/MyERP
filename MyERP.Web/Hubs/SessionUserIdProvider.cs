using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace MyERP.Web.Hubs;

/// <summary>Maps a SignalR connection to the Identity user id from the cookie.</summary>
public sealed class SessionUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => connection.User?.FindFirstValue(ClaimTypes.NameIdentifier);
}
