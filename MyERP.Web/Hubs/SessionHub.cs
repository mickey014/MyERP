using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MyERP.Web.Hubs;

/// <summary>
/// Push-only channel used to tell signed-in browsers that their session has
/// ended (account deactivated or access expired). It exposes no data or actions.
/// </summary>
[Authorize]
public sealed class SessionHub : Hub
{
}
