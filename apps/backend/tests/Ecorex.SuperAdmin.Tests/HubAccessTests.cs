using System.Security.Claims;
using Ecorex.Application.Auth;
using Ecorex.SuperAdmin.RealTime;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Canales en vivo (ADR-0271): sin pase no se entra, y cada quien solo se une a lo de su empresa.</summary>
public sealed class HubAccessTests
{
    private static readonly Guid Empresa = Guid.NewGuid();
    private static readonly Guid Otra = Guid.NewGuid();
    private static readonly Guid Persona = Guid.NewGuid();
    private static readonly Guid MiUsuario = Guid.NewGuid();
    private static readonly Guid MiChat = Guid.NewGuid();

    private sealed class FakeAccess : IHubGroupAccess
    {
        public Task<bool> OwnsConversationAsync(Guid tenantId, Guid conversationId, CancellationToken cancellationToken)
            => Task.FromResult(tenantId == Empresa && conversationId == MiChat);
        public Task<bool> IsSelfAsync(Guid platformUserId, Guid tenantUserId, CancellationToken cancellationToken)
            => Task.FromResult(platformUserId == Persona && tenantUserId == MiUsuario);
    }

    private static ClaimsPrincipal Sesion(params Claim[] extra) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, Persona.ToString()), new Claim("tenant_id", Empresa.ToString()), .. extra], "prueba"));

    private static async Task<(WebApplication App, string Url, HubTickets Tickets)> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSignalR();
        builder.Services.AddSingleton<HubTickets>();
        builder.Services.AddSingleton<IHubGroupAccess, FakeAccess>();
        builder.Services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, HubTicketHandler>(HubTickets.Scheme, null);
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<ChatHub>("/hubs/chat");
        app.MapHub<TaskHub>("/hubs/tasks");
        app.MapHub<NotificationHub>("/hubs/notifications");
        await app.StartAsync();
        var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, url, app.Services.GetRequiredService<HubTickets>());
    }

    private static HubConnection Connect(string url, string? ticket) =>
        new HubConnectionBuilder().WithUrl(url, o => o.AccessTokenProvider = () => Task.FromResult(ticket)).Build();

    [Theory]
    [InlineData("/hubs/chat")]
    [InlineData("/hubs/tasks")]
    [InlineData("/hubs/notifications")]
    public async Task Sin_pase_valido_no_se_conecta(string path)
    {
        var (app, url, tickets) = await StartAsync();
        await using var _ = app;
        foreach (var ticket in new[] { null, "inventado" })
        {
            await using var conexion = Connect(url + path, ticket);
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => conexion.StartAsync());
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, error.StatusCode);
        }
        await using var valida = Connect(url + path, tickets.Issue(Sesion()));
        await valida.StartAsync();
        Assert.Equal(HubConnectionState.Connected, valida.State);
    }

    [Fact]
    public async Task Tareas_solo_de_la_empresa_del_pase()
    {
        var (app, url, tickets) = await StartAsync();
        await using var _ = app;
        await using var conexion = Connect(url + "/hubs/tasks", tickets.Issue(Sesion()));
        var recibidos = new List<string>();
        var llego = new TaskCompletionSource();
        conexion.On<string, string>("TaskChanged", (id, _) => { recibidos.Add(id); if (id == "propia") { llego.SetResult(); } });
        await conexion.StartAsync();

        await Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(() => conexion.InvokeAsync("JoinTenant", Otra.ToString()));
        await conexion.InvokeAsync("JoinTenant", Empresa.ToString());
        var hub = app.Services.GetRequiredService<IHubContext<TaskHub>>();
        await hub.Clients.Group(TaskHub.TenantGroup(Otra.ToString())).SendAsync("TaskChanged", "ajena", "x");
        await hub.Clients.Group(TaskHub.TenantGroup(Empresa.ToString())).SendAsync("TaskChanged", "propia", "x");
        await llego.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(["propia"], recibidos);
    }

    [Fact]
    public async Task Chat_y_avisos_solo_los_propios()
    {
        var (app, url, tickets) = await StartAsync();
        await using var _ = app;
        await using var chat = Connect(url + "/hubs/chat", tickets.Issue(Sesion()));
        await chat.StartAsync();
        await chat.InvokeAsync("JoinConversation", MiChat.ToString());
        await chat.InvokeAsync("JoinTenant", Empresa.ToString());
        await Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(() => chat.InvokeAsync("JoinConversation", Guid.NewGuid().ToString()));
        await Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(() => chat.InvokeAsync("JoinTenant", Otra.ToString()));

        await using var avisos = Connect(url + "/hubs/notifications", tickets.Issue(Sesion()));
        await avisos.StartAsync();
        await avisos.InvokeAsync("JoinUser", MiUsuario.ToString());
        await Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(() => avisos.InvokeAsync("JoinUser", Guid.NewGuid().ToString()));
    }

    [Fact]
    public void Un_externo_o_alguien_sin_sesion_no_recibe_pase()
    {
        var tickets = new HubTickets(new EphemeralDataProtectionProvider());
        Assert.NotNull(tickets.Issue(Sesion()));
        Assert.Null(tickets.Issue(Sesion(new Claim(ExternalAccessRules.ClaimType, "prueba"))));
        Assert.Null(tickets.Issue(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}
