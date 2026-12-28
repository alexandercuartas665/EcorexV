using System.Security.Claims;
using System.Text.Json;
using Ecorex.Application.Auth;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

namespace Ecorex.SuperAdmin.Auth;

/// <summary>
/// Ultimo paso del ingreso, comun a la clave y a Google (ADR-0270): con una sola empresa entra; con varias pregunta a
/// cual. Mientras elige no hay sesion, solo un comprobante cifrado de 10 minutos.
/// </summary>
public sealed class SignInFlow(ISignInMembershipService memberships, IDataProtectionProvider protection)
{
    public const string ChoosePath = "/elegir-empresa";
    private static readonly TimeSpan TicketLife = TimeSpan.FromMinutes(10);
    // En desarrollo cada instancia usa su sufijo: localhost comparte las cookies entre puertos.
    private static readonly string TicketCookie = ".Ecorex.Empresa" + Environment.GetEnvironmentVariable("ECOREX_COOKIE_SUFFIX");

    private readonly ITimeLimitedDataProtector _protector = protection.CreateProtector("Ecorex.SignIn.Empresa").ToTimeLimitedDataProtector();

    private sealed record Ticket(Guid UserId, bool Remember);

    /// <summary>Con la identidad ya comprobada. Devuelve a donde ir, o null si la persona no puede entrar a ninguna parte.</summary>
    public async Task<string?> CompleteAsync(HttpContext http, PlatformUser user, bool remember, CancellationToken cancellationToken = default)
    {
        http.Response.Cookies.Delete(TicketCookie);
        var companies = await memberships.ListAsync(user.Id, cancellationToken);
        if (user.PlatformRole is not null)
        {
            // Operador de plataforma: entra a la consola, con su empresa interna si tiene. Nunca como externo.
            await SignInAsync(http, user, companies.FirstOrDefault(c => c.Portal is null), remember);
            return "/";
        }
        if (companies.Count == 0) { return null; }
        if (companies.Count == 1) { return await SignInAsync(http, user, companies[0], remember); }

        http.Response.Cookies.Append(TicketCookie, _protector.Protect(JsonSerializer.Serialize(new Ticket(user.Id, remember)), TicketLife), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax, // el regreso desde Google viene de otro sitio
            Secure = http.Request.IsHttps,
            MaxAge = TicketLife,
            Path = "/"
        });
        return ChoosePath;
    }

    /// <summary>Quien esta eligiendo empresa, o null si no hay comprobante vigente.</summary>
    public Guid? PendingUserId(HttpContext http) => ReadTicket(http)?.UserId;

    /// <summary>Segundo paso: la empresa elegida se comprueba de nuevo. null = hay que ingresar otra vez.</summary>
    public async Task<string?> ChooseAsync(HttpContext http, Guid tenantId, Func<Guid, Task<PlatformUser?>> findUser, CancellationToken cancellationToken = default)
    {
        if (ReadTicket(http) is not { } ticket) { return null; }
        var user = await findUser(ticket.UserId);
        if (user is null || user.Status != PlatformUserStatus.Active || user.PlatformRole is not null) { return null; }
        var chosen = (await memberships.ListAsync(user.Id, cancellationToken)).FirstOrDefault(c => c.TenantId == tenantId);
        if (chosen is null) { return ChoosePath; }
        http.Response.Cookies.Delete(TicketCookie);
        return await SignInAsync(http, user, chosen, ticket.Remember);
    }

    public static List<Claim> ClaimsFor(PlatformUser user, SignInMembership? company)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName ?? user.Email),
            new(ClaimTypes.Email, user.Email)
        };
        if (user.PlatformRole is { } platformRole) { claims.Add(new Claim("platform_role", platformRole.ToString())); }
        if (company is not null)
        {
            claims.Add(new Claim("tenant_id", company.TenantId.ToString()));
            // Un externo lleva su portal y ningun rol de la empresa: asi no cumple las policies de administracion.
            claims.Add(company.Portal is { } portal
                ? new Claim(ExternalAccessRules.ClaimType, portal.Key)
                : new Claim("tenant_role", company.TenantRole.ToString()));
        }
        return claims;
    }

    private static async Task<string> SignInAsync(HttpContext http, PlatformUser user, SignInMembership? company, bool remember)
    {
        var identity = new ClaimsIdentity(ClaimsFor(user, company), CookieAuthenticationDefaults.AuthenticationScheme);
        // "Recordar sesion": cookie persistente de 30 dias. Sin marcar, muere al cerrar el navegador.
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), new AuthenticationProperties
        {
            IsPersistent = remember,
            ExpiresUtc = remember ? DateTimeOffset.UtcNow.AddDays(30) : null
        });
        return company?.Portal?.RoutePrefix ?? "/inicio";
    }

    private Ticket? ReadTicket(HttpContext http)
    {
        if (http.Request.Cookies[TicketCookie] is not { Length: > 0 } value) { return null; }
        try { return JsonSerializer.Deserialize<Ticket>(_protector.Unprotect(value)); }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException) { return null; }
    }
}
