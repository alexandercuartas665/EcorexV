using System.Security.Claims;
using Ecorex.Application.Auth;
using Ecorex.Domain.Enums;
using Ecorex.SuperAdmin.Auth;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Una sesion iniciada deja de valer cuando su duena pierde el acceso, y toma los roles vigentes.</summary>
public sealed class SessionRevalidationTests
{
    private sealed class FakeAccess : ISessionAccessService
    {
        public Func<SessionAccess?> Answer { get; set; } = () => new SessionAccess(null, TenantRole.Admin);
        public int Calls { get; private set; }

        public Task<SessionAccess?> GetAsync(Guid platformUserId, Guid? tenantId, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(Answer());
        }
    }

    private static ClaimsPrincipal User(string tenantRole = "Admin", string? platformRole = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new(ClaimTypes.Name, "Ana"),
            new("tenant_id", Guid.NewGuid().ToString()), new("tenant_role", tenantRole)
        };
        if (platformRole is not null) { claims.Add(new Claim("platform_role", platformRole)); }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    private static SessionRevalidator Build(FakeAccess access)
        => new(new ServiceCollection().AddScoped<ISessionAccessService>(_ => access).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<SessionRevalidator>.Instance);

    [Fact]
    public async Task Activa_y_sin_cambios_conserva_la_sesion_y_consulta_una_vez_por_minuto()
    {
        var access = new FakeAccess();
        var revalidator = Build(access);
        var user = User();
        Assert.Same(user, await revalidator.CheckAsync(user));
        Assert.Same(user, await revalidator.CheckAsync(user));
        Assert.Equal(1, access.Calls);
    }

    [Fact]
    public async Task Sin_acceso_termina_y_al_reactivarla_vuelve_a_entrar_de_inmediato()
    {
        var access = new FakeAccess { Answer = () => null };
        var revalidator = Build(access);
        var user = User();
        Assert.Null(await revalidator.CheckAsync(user));
        access.Answer = () => new SessionAccess(null, TenantRole.Admin);
        Assert.Same(user, await revalidator.CheckAsync(user));
    }

    [Fact]
    public async Task Si_la_base_no_responde_no_saca_a_nadie()
    {
        var user = User();
        Assert.Same(user, await Build(new FakeAccess { Answer = () => throw new InvalidOperationException("sin conexion") }).CheckAsync(user));
    }

    [Fact]
    public async Task Sin_identificador_de_usuario_no_vale()
        => Assert.Null(await Build(new FakeAccess()).CheckAsync(new ClaimsPrincipal(new ClaimsIdentity("Cookies"))));

    [Fact]
    public void Toma_los_roles_vigentes_y_conserva_lo_demas()
    {
        var user = User("Admin", "SuperAdmin");
        var current = SessionRevalidator.WithCurrentRoles(user, new SessionAccess(null, TenantRole.Advisor));
        Assert.Equal("Advisor", current.FindFirst("tenant_role")?.Value);
        Assert.Null(current.FindFirst("platform_role"));
        Assert.Equal(user.FindFirst("tenant_id")?.Value, current.FindFirst("tenant_id")?.Value);
        Assert.True(current.Identity!.IsAuthenticated);
        Assert.Equal("Ana", current.Identity.Name);
    }
}
