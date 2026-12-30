using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Hub de notificaciones in-app (#4b). La campana del workspace se une al grupo de SU TenantUser para
/// recibir el evento "NotificationAdded" y refrescar el contador sin recargar.
/// </summary>
[Authorize(AuthenticationSchemes = HubTickets.Scheme)]
public sealed class NotificationHub(IHubGroupAccess access) : Hub
{
    public async Task JoinUser(string tenantUserId)
    {
        if (!Guid.TryParse(tenantUserId, out var id) || Context.UserId() is not { } userId
            || !await access.IsSelfAsync(userId, id, Context.ConnectionAborted))
        {
            throw new HubException("Sin acceso.");
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id.ToString()));
    }

    public Task LeaveUser(string tenantUserId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(tenantUserId));

    public static string UserGroup(string tenantUserId) => $"notif-user-{tenantUserId}";
}
