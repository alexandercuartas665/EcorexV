using System.Net;
using System.Security.Claims;
using Ecorex.Application.Auth;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.SuperAdmin.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Un usuario externo solo consulta su portal; lo demas esta cerrado (ADR-0270).</summary>
public sealed class ExternalAccessTests
{
    private static readonly ExternalPortal Portal = new("prueba", "/prueba-portal", "Mi portal");

    [Theory]
    [InlineData("GET", "/prueba-portal", true)]
    [InlineData("GET", "/prueba-portal/archivo/7", true)]
    [InlineData("HEAD", "/prueba-portal", true)]
    [InlineData("POST", "/prueba-portal", false)]
    [InlineData("DELETE", "/prueba-portal/archivo/7", false)]
    [InlineData("GET", "/prueba-portal2", false)]
    [InlineData("GET", "/prueba", false)]
    [InlineData("GET", "/", false)]
    [InlineData("GET", "/inicio", false)]
    [InlineData("GET", "/archivo/7", false)]
    [InlineData("GET", "/uploads/x.pdf", false)]
    [InlineData("GET", "/api/config", false)]
    [InlineData("GET", "/hubs/tasks", false)]
    [InlineData("GET", "/conectar-ia", false)]
    [InlineData("GET", "/mi-cuenta", false)]
    [InlineData("GET", "/login-google", false)]
    [InlineData("POST", "/_blazor/negotiate", true)]
    [InlineData("POST", "/auth/logout", true)]
    [InlineData("GET", "/elegir-empresa", true)]
    public void Solo_su_portal_y_lo_comun(string method, string path, bool allowed)
        => Assert.Equal(allowed, ExternalAccessMiddleware.IsAllowed(Portal, method, path));

    [Fact]
    public void Con_un_portal_que_no_existe_no_hay_nada_abierto()
    {
        Assert.False(ExternalAccessMiddleware.IsAllowed(null, "GET", "/prueba-portal"));
        Assert.True(ExternalAccessMiddleware.IsAllowed(null, "POST", "/auth/logout"));
    }

    [Theory]
    [InlineData("externo", "/prueba-portal", "text/html", 200)]
    [InlineData("externo", "/actividades", "text/html", 302)]
    [InlineData("externo", "/actividades", "text/html; blazor-enhanced-nav=on", 302)]
    [InlineData("externo", "/archivo/7", "*/*", 403)]
    [InlineData("sin-portal", "/prueba-portal", "text/html", 403)]
    [InlineData("interno", "/actividades", "text/html", 200)]
    [InlineData("interno", "/prueba-portal", "text/html", 200)]
    [InlineData("nadie", "/actividades", "text/html", 200)] // sin sesion decide cada pagina, como siempre
    public async Task En_una_peticion_real(string who, string path, string accept, int status)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddExternalPortal(Portal.Key, Portal.RoutePrefix, Portal.MenuTitle);
        await using var app = builder.Build();
        app.Use((context, next) =>
        {
            if (who != "nadie")
            {
                var claims = new List<Claim> { new("tenant_id", "t") };
                if (who != "interno") { claims.Add(new Claim("external_portal", who == "externo" ? "prueba" : "retirado")); }
                context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "prueba"));
            }
            return next(context);
        });
        app.UseExternalAccess();
        app.Run(context => context.Response.WriteAsync("contenido"));
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();

        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, address + path);
        request.Headers.TryAddWithoutValidation("Accept", accept);
        using var response = await client.SendAsync(request);

        Assert.Equal(status, (int)response.StatusCode);
        if (response.StatusCode == HttpStatusCode.Redirect) { Assert.Equal("/prueba-portal", response.Headers.Location?.ToString()); }
        if (status != 200) { Assert.DoesNotContain("contenido", await response.Content.ReadAsStringAsync()); }
    }

    // ---- Ingreso y eleccion de empresa ----

    private sealed class FakeMemberships(params SignInMembership[] items) : ISignInMembershipService
    {
        public List<SignInMembership> Items { get; } = [.. items];
        public Task<IReadOnlyList<SignInMembership>> ListAsync(Guid platformUserId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SignInMembership>>(Items);
    }

    private sealed class FakeAuth : IAuthenticationService
    {
        public ClaimsPrincipal? SignedIn { get; private set; }
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) { SignedIn = principal; return Task.CompletedTask; }
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }

    private static readonly SignInMembership Interna = new(Guid.NewGuid(), "Empresa A", TenantRole.Admin, null);
    private static readonly SignInMembership Externa = new(Guid.NewGuid(), "Firma B", TenantRole.Advisor, Portal);

    private static PlatformUser User(PlatformRole? role = null)
        => new() { Id = Guid.NewGuid(), Email = "ana@prueba.test", Status = PlatformUserStatus.Active, PlatformRole = role };

    private static (HttpContext Http, FakeAuth Auth) Request(string? cookie = null)
    {
        var auth = new FakeAuth();
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton<IAuthenticationService>(auth).BuildServiceProvider() };
        if (cookie is not null) { http.Request.Headers.Cookie = cookie; }
        return (http, auth);
    }

    private static string TicketFrom(HttpContext http)
        => http.Response.Headers.SetCookie.Last(c => c!.StartsWith(".Ecorex.Empresa", StringComparison.Ordinal))!.Split(';')[0];

    [Fact]
    public async Task Externo_entra_a_su_portal_y_sin_rol_de_empresa()
    {
        var (http, auth) = Request();
        Assert.Equal("/prueba-portal", await new SignInFlow(new FakeMemberships(Externa), new EphemeralDataProtectionProvider()).CompleteAsync(http, User(), false));
        Assert.Equal("prueba", auth.SignedIn!.FindFirst("external_portal")?.Value);
        Assert.Null(auth.SignedIn.FindFirst("tenant_role"));
    }

    [Fact]
    public async Task Con_varias_empresas_no_hay_sesion_hasta_elegir()
    {
        var user = User();
        var memberships = new FakeMemberships(Interna, Externa);
        var flow = new SignInFlow(memberships, new EphemeralDataProtectionProvider());
        var (first, auth) = Request();
        Assert.Equal("/elegir-empresa", await flow.CompleteAsync(first, user, true));
        Assert.Null(auth.SignedIn);
        var ticket = TicketFrom(first);
        Task<PlatformUser?> Find(Guid id) => Task.FromResult(id == user.Id ? user : null);

        // Una empresa que no es suya no entra; vuelve a elegir.
        var (other, otherAuth) = Request(ticket);
        Assert.Equal("/elegir-empresa", await flow.ChooseAsync(other, Guid.NewGuid(), Find));
        Assert.Null(otherAuth.SignedIn);

        var (chosen, chosenAuth) = Request(ticket);
        Assert.Equal("/inicio", await flow.ChooseAsync(chosen, Interna.TenantId, Find));
        Assert.Equal(Interna.TenantId.ToString(), chosenAuth.SignedIn!.FindFirst("tenant_id")?.Value);
        Assert.Equal("Admin", chosenAuth.SignedIn.FindFirst("tenant_role")?.Value);

        // Sin comprobante, con uno alterado o con la cuenta suspendida hay que ingresar otra vez.
        Assert.Null(await flow.ChooseAsync(Request().Http, Interna.TenantId, Find));
        Assert.Null(await flow.ChooseAsync(Request(ticket + "x").Http, Interna.TenantId, Find));
        user.Status = PlatformUserStatus.Suspended;
        Assert.Null(await flow.ChooseAsync(Request(ticket).Http, Interna.TenantId, Find));
    }

    [Fact]
    public async Task Operador_de_plataforma_nunca_entra_como_externo()
    {
        var (http, auth) = Request();
        Assert.Equal("/", await new SignInFlow(new FakeMemberships(Externa, Interna), new EphemeralDataProtectionProvider()).CompleteAsync(http, User(PlatformRole.SuperAdmin), false));
        Assert.Equal(Interna.TenantId.ToString(), auth.SignedIn!.FindFirst("tenant_id")?.Value);
        Assert.Null(auth.SignedIn.FindFirst("external_portal"));
    }

    [Fact]
    public async Task Sin_empresas_vigentes_no_entra()
    {
        var (http, auth) = Request();
        Assert.Null(await new SignInFlow(new FakeMemberships(), new EphemeralDataProtectionProvider()).CompleteAsync(http, User(), false));
        Assert.Null(auth.SignedIn);
    }

    // ---- Sesion ya iniciada ----

    [Fact]
    public void Una_sesion_abierta_toma_o_pierde_la_marca_de_externo()
    {
        var interno = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant_id", "t"), new Claim("tenant_role", "Advisor")], "Cookies"));
        var externo = SessionRevalidator.WithCurrentRoles(interno, new SessionAccess(null, null, "prueba"));
        Assert.Equal("prueba", SessionRevalidator.PortalOf(externo));
        Assert.Null(externo.FindFirst("tenant_role"));
        Assert.Same(externo, SessionRevalidator.WithCurrentRoles(externo, new SessionAccess(null, null, "prueba")));

        var devuelta = SessionRevalidator.WithCurrentRoles(externo, new SessionAccess(null, TenantRole.Advisor));
        Assert.Null(SessionRevalidator.PortalOf(devuelta));
        Assert.Equal("Advisor", devuelta.FindFirst("tenant_role")?.Value);
    }
}
