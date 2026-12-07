using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0223 (paginas de Facebook + Instagram conectadas por la empresa) en matriz dual PostgreSQL / SQL Server:
/// - Token manual: valida con Meta, guarda el token DE LA PAGINA cifrado (nunca en claro) y el Instagram vinculado.
/// - Boton OAuth: canje de code, paginas candidatas solo para el mismo tenant y usuario, guardar marca modo OAuth y
///   toma vencimiento/permisos de debug_token; el nonce se consume.
/// - Pausa, ritmo con concurrencia optimista, desconectar (soft-delete que borra el token) y reconectar.
/// - Aislamiento: otro tenant no ve, no usa ni pausa la conexion ajena.
/// </summary>
public abstract class MarketingMetaConnectionTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);
    private const string UserToken = "EAAuser-token-de-prueba-0123456789";
    private const string PageToken = "EAApage-token-de-prueba-0123456789";

    private readonly TenantIsolationDbFixture _fixture;

    protected MarketingMetaConnectionTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task TokenManual_CifradoYAislamiento()
    {
        var tA = await SeedTenantAsync("Meta Manual A");
        var tB = await SeedTenantAsync("Meta Manual B");
        var userA = await SeedUserAsync(tA, "ana");
        var userB = await SeedUserAsync(tB, "beto");
        var graph = new FakeGraph();
        graph.On("v27.0/111222333", _ => Ok("""{"id":"111222333","name":"Posso Digital","access_token":"PAGE","instagram_business_account":{"id":"1784","username":"possodigital"}}"""
            .Replace("PAGE", PageToken)));

        Guid connId;
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var svc = Svc(ctx, tA, userA, graph, new FakeApp(null));

            // Validaciones previas (sin llamar a Meta).
            Assert.False((await svc.ConectarManualAsync(new ConectarMetaManualRequest("abc", UserToken, null, null))).Ok);
            Assert.False((await svc.ConectarManualAsync(new ConectarMetaManualRequest("111222333", "corto", null, null))).Ok);
            Assert.False((await svc.ConectarManualAsync(new ConectarMetaManualRequest("111222333", UserToken, "123", null))).Ok);
            Assert.Empty(graph.Requests);

            var r = await svc.ConectarManualAsync(new ConectarMetaManualRequest(" 111222333 ", UserToken, null, null));
            Assert.True(r.Ok, r.Error);
            connId = r.Id!.Value;
            var pedido = Assert.Single(graph.Requests);
            Assert.Equal(UserToken, pedido.Creds!.AccessToken);
            Assert.Null(pedido.Creds.AppSecret);

            var c = Assert.Single(await svc.ListarAsync());
            Assert.Equal("Posso Digital", c.PageName);
            Assert.Equal("possodigital", c.IgUsername);
            Assert.Equal("Posso Digital / @possodigital", c.Nombre);
            Assert.Equal(MetaConnectionMode.Manual, c.Mode);
            Assert.False(c.HasOwnApp);
            Assert.False(c.Pausada);
            Assert.Equal(3, c.MaxFeedPorDia);
            Assert.Equal(new TimeOnly(21, 0), c.HoraFin);

            // Se guarda el token de la pagina (no el del usuario) y cifrado.
            var (canal, error) = await svc.ResolverAsync(connId);
            Assert.Null(error);
            Assert.Equal(PageToken, canal!.Creds.AccessToken);
            Assert.Equal("v27.0", canal.Version);
        }
        await using (var raw = _fixture.CreateContext(tA))
        {
            var row = await raw.MarketingMetaConnections.SingleAsync(x => x.Id == connId);
            Assert.NotNull(row.AccessTokenEncrypted);
            Assert.DoesNotContain(PageToken, row.AccessTokenEncrypted);
            Assert.StartsWith("enc:", row.AccessTokenEncrypted);
        }

        // Meta rechaza el token: error legible con el codigo, nada guardado.
        graph.On("v27.0/999", _ => new MetaResult(false, 400, null, 190, 463, "Error validating access token"));
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var r = await Svc(ctx, tA, userA, graph, new FakeApp(null)).ConectarManualAsync(new ConectarMetaManualRequest("999", UserToken, null, null));
            Assert.False(r.Ok);
            Assert.Contains("codigo 190", r.Error);
        }

        // Otro tenant: no ve, no resuelve ni pausa la conexion ajena; puede conectar la misma pagina por su cuenta.
        await using (var ctx = _fixture.CreateContext(tB))
        {
            var svcB = Svc(ctx, tB, userB, graph, new FakeApp(null));
            Assert.Empty(await svcB.ListarAsync());
            Assert.Null((await svcB.ResolverAsync(connId)).Canal);
            Assert.False((await svcB.PausarAsync(connId, null)).Ok);
            Assert.False((await svcB.DesconectarAsync(connId)).Ok);
            Assert.True((await svcB.ConectarManualAsync(new ConectarMetaManualRequest("111222333", UserToken, null, null))).Ok);
            Assert.Single(await svcB.ListarAsync());
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var c = Assert.Single(await Svc(ctx, tA, userA, graph, new FakeApp(null)).ListarAsync());
            Assert.False(c.Pausada);
        }
    }

    [Fact]
    public async Task TokenManual_ConAppPropia_FirmaYLeeVencimiento()
    {
        var t = await SeedTenantAsync("Meta App Propia");
        var user = await SeedUserAsync(t, "carla");
        var graph = new FakeGraph();
        graph.On("v27.0/444", _ => Ok("""{"id":"444","name":"Pagina Sin IG"}"""));
        graph.On("v27.0/debug_token", _ => Ok("""{"data":{"is_valid":true,"expires_at":1800000000,"scopes":["pages_manage_posts","pages_read_engagement"]}}"""));
        await using var ctx = _fixture.CreateContext(t);
        var svc = Svc(ctx, t, user, graph, new FakeApp(null));

        var r = await svc.ConectarManualAsync(new ConectarMetaManualRequest("444", UserToken, "5550001", "secreto-propio"));
        Assert.True(r.Ok, r.Error);
        Assert.Equal("secreto-propio", graph.Requests[0].Creds!.AppSecret);
        Assert.Equal("5550001|secreto-propio", graph.Requests[1].Fields!["access_token"]);

        var c = Assert.Single(await svc.ListarAsync());
        Assert.True(c.HasOwnApp);
        Assert.Null(c.IgUsername);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1800000000), c.TokenExpiresAtUtc);
        Assert.Equal("pages_manage_posts,pages_read_engagement", c.Scopes);
        // El token pegado se usa tal cual si Meta no devuelve uno de pagina; el secreto propio firma las llamadas.
        var (canal, _) = await svc.ResolverAsync(c.Id);
        Assert.Equal(UserToken, canal!.Creds.AccessToken);
        Assert.Equal("secreto-propio", canal.Creds.AppSecret);
    }

    [Fact]
    public async Task BotonOAuth_CandidatasPorUsuarioYGuardar()
    {
        var t = await SeedTenantAsync("Meta OAuth");
        var ana = await SeedUserAsync(t, "ana");
        var otro = await SeedUserAsync(t, "otro");
        var cache = new MemoryCache(new MemoryCacheOptions());
        var app = new FakeApp(new MetaAppCredentials("777", "secreto-plataforma", "cfg-1", "v27.0", true));
        var graph = new FakeGraph();
        graph.On("v27.0/oauth/access_token", req => Ok(req.Fields!.ContainsKey("code")
            ? """{"access_token":"EAAcorto-0123456789012345"}"""
            : """{"access_token":"EAAlargo-0123456789012345","expires_in":5183944}"""));
        graph.On("v27.0/me/accounts", _ => Ok("""
            {"data":[
              {"id":"10","name":"Clinica Uno","access_token":"EAApagina-uno-0123456789","tasks":["ANALYZE","ADVERTISE","CREATE_CONTENT","MODERATE"],
               "instagram_business_account":{"id":"1790","username":"clinicauno"}},
              {"id":"20","name":"Solo Analista","access_token":"EAApagina-dos-0123456789","tasks":["ANALYZE"]}
            ]}
            """));
        graph.On("v27.0/debug_token", _ => Ok("""{"data":{"is_valid":true,"expires_at":0,"scopes":["pages_manage_posts","instagram_content_publish"]}}"""));

        string nonce;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, ana, graph, app, cache);
            Assert.True(await svc.OAuthDisponibleAsync());
            var url = await svc.UrlAutorizacionAsync("https://app.test/marketing/meta/callback", "st4te");
            Assert.StartsWith("https://www.facebook.com/v27.0/dialog/oauth?", url);
            Assert.Contains("client_id=777", url);
            Assert.Contains("config_id=cfg-1", url);
            Assert.Contains("state=st4te", url);
            Assert.DoesNotContain("secreto", url);

            var res = await svc.CompletarOAuthAsync("code-xyz", "https://app.test/marketing/meta/callback");
            Assert.True(res.Ok, res.Error);
            nonce = res.Nonce!;
            // me/accounts se pide con el token largo y firmado con el secreto de la plataforma.
            var cuentas = graph.Requests.Single(r => r.Path.EndsWith("me/accounts"));
            Assert.Equal("EAAlargo-0123456789012345", cuentas.Creds!.AccessToken);
            Assert.Equal("secreto-plataforma", cuentas.Creds.AppSecret);

            var cands = await svc.CandidatasAsync(nonce);
            Assert.Equal(2, cands.Count);
            Assert.True(cands.Single(c => c.PageId == "10").PuedePublicar);
            Assert.False(cands.Single(c => c.PageId == "20").PuedePublicar);
            Assert.Equal("clinicauno", cands.Single(c => c.PageId == "10").IgUsername);
        }

        // Otro usuario del mismo tenant no ve ni guarda las paginas de ese nonce.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svcOtro = Svc(ctx, t, otro, graph, app, cache);
            Assert.Empty(await svcOtro.CandidatasAsync(nonce));
            Assert.False((await svcOtro.GuardarCandidatasAsync(nonce, ["10"])).Ok);
        }

        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, ana, graph, app, cache);
            Assert.False((await svc.GuardarCandidatasAsync(nonce, Array.Empty<string>())).Ok);
            var r = await svc.GuardarCandidatasAsync(nonce, ["10"]);
            Assert.True(r.Ok, r.Error);
            var c = Assert.Single(await svc.ListarAsync());
            Assert.Equal(MetaConnectionMode.OAuth, c.Mode);
            Assert.Equal("Clinica Uno / @clinicauno", c.Nombre);
            Assert.Null(c.TokenExpiresAtUtc); // expires_at = 0: no vence
            Assert.Contains("instagram_content_publish", c.Scopes);
            var (canal, _) = await svc.ResolverAsync(c.Id);
            Assert.Equal("EAApagina-uno-0123456789", canal!.Creds.AccessToken);
            Assert.Equal("secreto-plataforma", canal.Creds.AppSecret);

            // El nonce se consume.
            Assert.False((await svc.GuardarCandidatasAsync(nonce, ["10"])).Ok);
            Assert.Empty(await svc.CandidatasAsync(nonce));
        }
    }

    [Fact]
    public async Task Pausa_Ritmo_DesconectarYReconectar()
    {
        var t = await SeedTenantAsync("Meta Ajustes");
        var user = await SeedUserAsync(t, "dora");
        var graph = new FakeGraph();
        graph.On("v27.0/555", _ => Ok("""{"id":"555","name":"Gimnasio"}"""));
        Guid id;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, graph, new FakeApp(null));
            id = (await svc.ConectarManualAsync(new ConectarMetaManualRequest("555", UserToken, null, null))).Id!.Value;

            Assert.True((await svc.PausarAsync(id, null)).Ok);
            var p = Assert.Single(await svc.ListarAsync());
            Assert.True(p.Pausada);
            Assert.Contains("dora", p.PausedReason);
            Assert.True((await svc.ReanudarAsync(id)).Ok);
            Assert.False(Assert.Single(await svc.ListarAsync()).Pausada);

            // Reconectar despausa.
            Assert.True((await svc.PausarAsync(id, "Meta: token invalido (190)")).Ok);
            Assert.True((await svc.ConectarManualAsync(new ConectarMetaManualRequest("555", UserToken, null, null))).Ok);
            var c = Assert.Single(await svc.ListarAsync());
            Assert.False(c.Pausada);
            Assert.Equal(id, c.Id);

            // Ritmo: invalido y version vieja rechazados; valido guardado.
            Assert.False((await svc.GuardarAjustesAsync(new GuardarAjustesMetaRequest(id, c.Version, 0, 5, 45, 10,
                new TimeOnly(7, 0), new TimeOnly(21, 0), true))).Ok);
            Assert.False((await svc.GuardarAjustesAsync(new GuardarAjustesMetaRequest(id, c.Version - 1, 2, 4, 60, 5,
                new TimeOnly(8, 0), new TimeOnly(20, 0), false))).Ok);
            Assert.True((await svc.GuardarAjustesAsync(new GuardarAjustesMetaRequest(id, c.Version, 2, 4, 60, 5,
                new TimeOnly(8, 0), new TimeOnly(20, 0), false))).Ok);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, graph, new FakeApp(null));
            var c = Assert.Single(await svc.ListarAsync());
            Assert.Equal((2, 4, 60, 5), (c.MaxFeedPorDia, c.MaxHistoriasPorDia, c.MinutosEntre, c.MinutosVariacion));
            Assert.Equal((new TimeOnly(8, 0), new TimeOnly(20, 0)), (c.HoraInicio, c.HoraFin));
            Assert.False(c.RevisarPromesasSalud);

            Assert.True((await svc.DesconectarAsync(id)).Ok);
            Assert.Empty(await svc.ListarAsync());
            Assert.Null((await svc.ResolverAsync(id)).Canal);
        }
        await using (var raw = _fixture.CreateContext(t))
        {
            var row = await raw.MarketingMetaConnections.IgnoreQueryFilters().SingleAsync(x => x.Id == id);
            Assert.True(row.IsDeleted);
            Assert.Null(row.AccessTokenEncrypted);
        }
        // La misma pagina se puede volver a conectar (fila nueva).
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, graph, new FakeApp(null));
            var r = await svc.ConectarManualAsync(new ConectarMetaManualRequest("555", UserToken, null, null));
            Assert.True(r.Ok, r.Error);
            Assert.NotEqual(id, r.Id);
        }
    }

    // ---- Helpers ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private static MetaResult Ok(string body) => new(true, 200, body);

    private static MetaConnectionService Svc(EcorexDbContext ctx, Guid tenantId, Usuario user, FakeGraph graph, FakeApp app,
        IMemoryCache? cache = null)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), new ReversibleProtector(), graph, app, new NoFiles(),
            cache ?? new MemoryCache(new MemoryCacheOptions()), new NoAudit(), new FixedClock(Ahora));

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@meta.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    /// <summary>Graph API falsa: respuestas por ruta exacta y registro de cada llamada.</summary>
    private sealed class FakeGraph : IMetaGraphClient
    {
        private readonly Dictionary<string, Func<MetaRequest, MetaResult>> _routes = new(StringComparer.Ordinal);
        public List<MetaRequest> Requests { get; } = new();

        public void On(string path, Func<MetaRequest, MetaResult> handler) => _routes[path] = handler;

        public Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult(_routes.TryGetValue(request.Path, out var h)
                ? h(request)
                : new MetaResult(false, 404, null, 803, null, "ruta no simulada: " + request.Path));
        }
    }

    private sealed class FakeApp(MetaAppCredentials? creds) : IMetaAppConfigService
    {
        public Task<MetaAppConfigDto?> GetAsync(CancellationToken ct = default) => Task.FromResult<MetaAppConfigDto?>(null);
        public Task<string?> SaveAsync(SaveMetaAppConfigRequest request, Guid actorUserId, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task<MetaAppCredentials?> GetCredentialsAsync(CancellationToken ct = default) => Task.FromResult(creds);
        public Task<string> GraphVersionAsync(CancellationToken ct = default) => Task.FromResult(creds?.GraphVersion ?? MetaGraph.DefaultVersion);
    }

    private sealed class ReversibleProtector : ISecretProtector
    {
        public string Protect(string plaintext) => "enc:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plaintext));
        public string Unprotect(string ciphertext) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(ciphertext["enc:".Length..]));
    }

    private sealed class NoAudit : IAuditWriter
    {
        public void Write(Guid actorUserId, string actionName, string entityName, Guid? entityId,
            object? previousValue, object? newValue, Guid? tenantId = null, string? reason = null,
            AuditActorType actorType = AuditActorType.Human)
        {
        }
    }

    /// <summary>Estas pruebas no leen archivos (la prueba oculta se cubre con la cola en la ola 2).</summary>
    private sealed class NoFiles : IFileStorageService
    {
        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(Array.Empty<StoredFileDto>());
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult<StoredFileDto?>(null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult<FileStorageContent?>(null);
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => Task.FromResult<FileStorageContent?>(null);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(false);
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default)
            => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class MarketingMetaConnectionTests_Postgres : MarketingMetaConnectionTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MarketingMetaConnectionTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MarketingMetaConnectionTests_SqlServer : MarketingMetaConnectionTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MarketingMetaConnectionTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
