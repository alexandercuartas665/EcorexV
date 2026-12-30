using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Ecorex.Application.Auth;
using Ecorex.Application.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Pase de los canales en vivo (ADR-0271). Las paginas se conectan desde el servidor, sin la cookie de la persona: llevan
/// este pase cifrado, de corta duracion, que dice quien es y de que empresa. Un usuario externo (ADR-0270) no lo recibe.
/// </summary>
public sealed class HubTickets(IDataProtectionProvider protection)
{
    public const string Scheme = "HubTicket";
    // Se pide uno nuevo en cada conexion y reconexion.
    private static readonly TimeSpan Life = TimeSpan.FromMinutes(2);
    private readonly ITimeLimitedDataProtector _protector = protection.CreateProtector("Ecorex.Hubs.Pase").ToTimeLimitedDataProtector();

    private sealed record Ticket(Guid UserId, Guid? TenantId);

    public string? Issue(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true || user.HasClaim(c => c.Type == ExternalAccessRules.ClaimType)) { return null; }
        if (!Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId)) { return null; }
        var tenantId = Guid.TryParse(user.FindFirst("tenant_id")?.Value, out var tid) ? tid : (Guid?)null;
        return _protector.Protect(JsonSerializer.Serialize(new Ticket(userId, tenantId)), Life);
    }

    public ClaimsPrincipal? Read(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) { return null; }
        try
        {
            if (JsonSerializer.Deserialize<Ticket>(_protector.Unprotect(value)) is not { } ticket) { return null; }
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, ticket.UserId.ToString()) };
            if (ticket.TenantId is { } tenantId) { claims.Add(new Claim("tenant_id", tenantId.ToString())); }
            return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException) { return null; }
    }
}

/// <summary>Esquema de autenticacion de los canales en vivo: solo acepta el pase en la cabecera Authorization.</summary>
public sealed class HubTicketHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, HubTickets tickets)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string Prefix = "Bearer ";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) { return Task.FromResult(AuthenticateResult.NoResult()); }
        return Task.FromResult(tickets.Read(header[Prefix.Length..].Trim()) is { } principal
            ? AuthenticateResult.Success(new AuthenticationTicket(principal, HubTickets.Scheme))
            : AuthenticateResult.Fail("Pase invalido o vencido."));
    }
}

/// <summary>Abre desde una pagina la conexion a un canal en vivo con el pase de quien la esta usando.</summary>
public sealed class LiveConnections(HubTickets tickets, AuthenticationStateProvider auth, NavigationManager navigation)
{
    public HubConnection Create(string path) => new HubConnectionBuilder()
        .WithUrl(navigation.ToAbsoluteUri(path), o => o.AccessTokenProvider = async () => tickets.Issue((await auth.GetAuthenticationStateAsync()).User))
        .WithAutomaticReconnect()
        .Build();
}

/// <summary>Lo que un canal comprueba antes de sumar una conexion a un grupo.</summary>
internal static class HubCallerExtensions
{
    public static Guid? UserId(this HubCallerContext context) =>
        Guid.TryParse(context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    public static Guid? TenantId(this HubCallerContext context) =>
        Guid.TryParse(context.User?.FindFirst("tenant_id")?.Value, out var id) ? id : null;

    /// <summary>El id pedido, solo si es la empresa del pase.</summary>
    public static string RequireOwnTenant(this HubCallerContext context, string tenantId) =>
        Guid.TryParse(tenantId, out var id) && id == context.TenantId() ? id.ToString() : throw new HubException("Sin acceso.");
}

/// <summary>Pertenencia de un chat a una empresa y de un usuario de empresa a una persona.</summary>
public interface IHubGroupAccess
{
    Task<bool> OwnsConversationAsync(Guid tenantId, Guid conversationId, CancellationToken cancellationToken);
    Task<bool> IsSelfAsync(Guid platformUserId, Guid tenantUserId, CancellationToken cancellationToken);
}

/// <remarks>Dentro del canal no hay empresa activa: se consulta sin el filtro global y con la empresa del pase.</remarks>
public sealed class HubGroupAccess(IApplicationDbContext db) : IHubGroupAccess
{
    public Task<bool> OwnsConversationAsync(Guid tenantId, Guid conversationId, CancellationToken cancellationToken) =>
        db.Conversations.IgnoreQueryFilters().AnyAsync(c => c.Id == conversationId && c.TenantId == tenantId, cancellationToken);

    public Task<bool> IsSelfAsync(Guid platformUserId, Guid tenantUserId, CancellationToken cancellationToken) =>
        db.TenantUsers.IgnoreQueryFilters().AnyAsync(u => u.Id == tenantUserId && u.PlatformUserId == platformUserId, cancellationToken);
}
