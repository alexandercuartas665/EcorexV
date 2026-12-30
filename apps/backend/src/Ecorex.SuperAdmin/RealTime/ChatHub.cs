using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>Hub de chat en tiempo real. Los clientes se unen al grupo de una conversacion para
/// recibir los mensajes nuevos (entrantes y salientes) en caliente.</summary>
[Authorize(AuthenticationSchemes = HubTickets.Scheme)]
public sealed class ChatHub(IHubGroupAccess access) : Hub
{
    public async Task JoinConversation(string conversationId)
    {
        if (!Guid.TryParse(conversationId, out var id) || Context.TenantId() is not { } tenantId
            || !await access.OwnsConversationAsync(tenantId, id, Context.ConnectionAborted))
        {
            throw new HubException("Sin acceso.");
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(id.ToString()));
    }

    public Task LeaveConversation(string conversationId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(conversationId));

    /// <summary>El tablero (pipeline) se une al grupo del tenant para recolorear las tarjetas en vivo.</summary>
    public Task JoinTenant(string tenantId)
        => Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(Context.RequireOwnTenant(tenantId)));

    public static string Group(string conversationId) => $"conv-{conversationId}";
    public static string TenantGroup(string tenantId) => $"tenant-{tenantId}";
}
