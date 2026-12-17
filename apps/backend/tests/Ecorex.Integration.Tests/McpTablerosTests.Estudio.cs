using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Mcp;
using Ecorex.Application.Roles;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// MCP del Estudio de contenido (marketing, ADR-0217). Capa delgada sobre
/// IMarketingService, por eso se prueba el cableado del toolset (parseo de args, estado derivado, confirmacion de
/// publicacion hacia afuera, aislamiento por tenant y gateo de permiso), no de nuevo las reglas del servicio.
/// </summary>
public abstract class McpTablerosEstudioTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero); // 10:00 en Bogota

    private readonly TenantIsolationDbFixture _fixture;

    protected McpTablerosEstudioTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Campanas_Piezas_Programar_ViaMcp()
    {
        var t = await SeedTenantAsync("Estudio MCP");
        var user = await SeedUserAsync(t, "ana");
        var evo = await SeedLineAsync(t, WhatsAppProvider.Evolution);
        await using var ctx = _fixture.CreateContext(t);
        var ts = Toolset(ctx, t, user, new MemFiles(), roles: null);
        var actor = Actor(t, user);

        // Campana
        var c = await Call(ts, actor, "estudio_guardar_campana", new { nombre = "Verano", color = "#FF0000" });
        Assert.False(c.IsError, c.Json);
        var campId = GuidProp(c, "campana", "id");
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_campanas", new { }), "total"));

        // Pieza en Listo (texto + campana), sin medios
        var p = await Call(ts, actor, "estudio_guardar_pieza",
            new { titulo = "Promo", texto = "Hola equipo", hashtags = "verano, oferta", campana = campId.ToString(), estado_inicial = "listo" });
        Assert.False(p.IsError, p.Json);
        var pieceId = GuidProp(p, "pieza", "id");
        var version = LongProp(p, "pieza", "version");
        Assert.Equal("Listo", StrProp(p, "pieza", "estado_clave"));
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_tablero", new { }), "total"));

        // Mover manual: Listo -> En desarrollo OK; version vieja rechazada
        Assert.False((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "en_desarrollo", version })).IsError);
        Assert.True((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "listo", version })).IsError);
        var det = await Call(ts, actor, "estudio_pieza", new { pieza = pieceId.ToString() });
        var v2 = LongProp(det, "version");
        Assert.False((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "listo", version = v2 })).IsError);
        // Destino que el sistema controla: rechazado por el parser
        Assert.True((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "publicado" })).IsError);

        // Programar sin confirmar: guard de accion hacia afuera
        var prog0 = await Call(ts, actor, "estudio_programar", new { pieza = pieceId.ToString(), canal = "whatsapp_estado", linea = evo.ToString() });
        Assert.True(prog0.IsError);
        Assert.Contains("confirmar", prog0.Json);

        // Programar con confirmar: entra a la cola y la pieza pasa a Programado
        var prog = await Call(ts, actor, "estudio_programar",
            new { pieza = pieceId.ToString(), canal = "whatsapp_estado", linea = evo.ToString(), confirmar = true });
        Assert.False(prog.IsError, prog.Json);
        var pubId = GuidProp(prog, "publicacion_id");
        Assert.Equal("Programado", StrProp(prog, "pieza", "estado_clave"));
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_publicaciones", new { }), "total"));

        // Cancelar la unica publicacion devuelve la pieza a Listo
        Assert.False((await Call(ts, actor, "estudio_cancelar_publicacion", new { publicacion = pubId.ToString() })).IsError);
        Assert.Equal("Listo", StrProp(await Call(ts, actor, "estudio_pieza", new { pieza = pieceId.ToString() }), "estado_clave"));

        // Subir medio: solo https (sin red); http se rechaza con un error claro
        var up = await Call(ts, actor, "estudio_subir_medio", new { url = "http://example.com/x.png" });
        Assert.True(up.IsError);
        Assert.Contains("https", up.Json);
    }

    [Fact]
    public async Task Aislamiento_ViaMcp_DualTenant()
    {
        var a = await SeedTenantAsync("Estudio A");
        var ua = await SeedUserAsync(a, "ua");
        var b = await SeedTenantAsync("Estudio B");
        var ub = await SeedUserAsync(b, "ub");

        Guid paId;
        await using (var ctxA = _fixture.CreateContext(a))
        {
            var tsA = Toolset(ctxA, a, ua, new MemFiles(), roles: null);
            var pa = await Call(tsA, Actor(a, ua), "estudio_guardar_pieza", new { titulo = "Secreta", texto = "x", estado_inicial = "listo" });
            Assert.False(pa.IsError, pa.Json);
            paId = GuidProp(pa, "pieza", "id");
            Assert.False((await Call(tsA, Actor(a, ua), "estudio_guardar_campana", new { nombre = "CampA" })).IsError);
        }

        await using var ctxB = _fixture.CreateContext(b);
        var tsB = Toolset(ctxB, b, ub, new MemFiles(), roles: null);
        var actorB = Actor(b, ub);
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_tablero", new { }), "total"));
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_campanas", new { }), "total"));
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_publicaciones", new { }), "total"));
        Assert.True((await Call(tsB, actorB, "estudio_pieza", new { pieza = paId.ToString() })).IsError);
    }

    [Fact]
    public async Task SinPermisoMarketing_Rechaza()
    {
        var t = await SeedTenantAsync("Estudio Perm");
        var user = await SeedUserAsync(t, "p");
        await using var ctx = _fixture.CreateContext(t);
        var ts = Toolset(ctx, t, user, new MemFiles(), roles: new DenyRoles());
        var actor = Actor(t, user);

        var r1 = await Call(ts, actor, "estudio_campanas", new { });
        Assert.True(r1.IsError);
        Assert.Contains("permiso", r1.Json);
        var r2 = await Call(ts, actor, "estudio_guardar_campana", new { nombre = "X" });
        Assert.True(r2.IsError);
        Assert.Contains("permiso", r2.Json);
    }

    /// <summary>Facebook e Instagram: cuenta, formato, simulacro, revision de salud y resultados, sin cruzar empresas.</summary>
    [Fact]
    public async Task Redes_Meta_Programar_Simular_Resultados_ViaMcp()
    {
        var t = await SeedTenantAsync("Estudio Redes");
        var user = await SeedUserAsync(t, "red");
        var otra = await SeedTenantAsync("Estudio Redes Otra");
        var uOtra = await SeedUserAsync(otra, "redb");
        var files = new MemFiles();
        await using var ctx = _fixture.CreateContext(t);
        var pub = new FakePublisher();
        var ts = Toolset(ctx, t, user, files, roles: null, pub);
        var actor = Actor(t, user);

        // Sin cuentas: opciones lo dice y programar explica donde conectar.
        var p1 = await PiezaJpgAsync(ctx, t, user, files, ts, actor, "Lanzamiento", "Nuevo catalogo");
        var sin = await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "facebook", confirmar = true });
        Assert.True(sin.IsError);
        Assert.Contains("Conexiones", sin.Json);

        var conIg = await SeedMetaAsync(t, "Pagina Uno", "marcauno");
        var sinIg = await SeedMetaAsync(t, "Pagina Dos", null);

        // El canal es obligatorio; sin confirmar no se programa y se dice donde saldria.
        Assert.True((await Call(ts, actor, "estudio_programar", new { pieza = p1, confirmar = true })).IsError);
        var pre = await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "instagram", formato = "historia" });
        Assert.True(pre.IsError);
        Assert.Contains("@marcauno, historia", pre.Json);
        Assert.Equal(0, IntProp(await Call(ts, actor, "estudio_publicaciones", new { }), "total"));

        // Facebook tiene dos paginas: hay que elegir (por nombre o id). Instagram solo una: se resuelve sola.
        var varias = await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "facebook", confirmar = true });
        Assert.True(varias.IsError);
        Assert.Contains(sinIg.ToString(), varias.Json);
        Assert.True((await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "instagram", cuenta = sinIg.ToString(), confirmar = true })).IsError);

        // Simulacro: pasa por el publicador en modo simulacro y no crea publicaciones.
        var sim = await Call(ts, actor, "estudio_simular", new { pieza = p1, canal = "instagram" });
        Assert.False(sim.IsError, sim.Json);
        Assert.True(Root(sim).GetProperty("ok").GetBoolean());
        Assert.True(pub.Ultima!.Simular);
        Assert.Equal((conIg, MarketingPublicationFormat.Feed), (pub.Ultima.MetaConnectionId!.Value, pub.Ultima.Formato!.Value));
        Assert.False(Root(await Call(ts, actor, "estudio_simular", new { pieza = p1, canal = "instagram", formato = "reel" })).GetProperty("ok").GetBoolean());
        Assert.Equal(0, IntProp(await Call(ts, actor, "estudio_publicaciones", new { }), "total"));

        // Programar en las dos redes la misma pieza.
        var fb = await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "facebook", cuenta = "pagina dos", confirmar = true });
        Assert.False(fb.IsError, fb.Json);
        var ig = await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "instagram", cuenta = "@MarcaUno", formato = "historia", confirmar = true });
        Assert.False(ig.IsError, ig.Json);
        var cola = Root(await Call(ts, actor, "estudio_publicaciones", new { })).GetProperty("publicaciones").EnumerateArray().ToList();
        var cIg = cola.Single(x => x.GetProperty("id").GetString() == GuidProp(ig, "publicacion_id").ToString());
        Assert.Equal(("Instagram", "Historia", conIg.ToString()),
            (cIg.GetProperty("canal").GetString()!, cIg.GetProperty("formato").GetString()!, cIg.GetProperty("cuenta_id").GetString()!));

        // Promesa de salud: queda en revision y solo se aprueba con confirmar=true.
        var p2 = await PiezaJpgAsync(ctx, t, user, files, ts, actor, "Dieta", "Resultados garantizados");
        var salud = await Call(ts, actor, "estudio_programar", new { pieza = p2, canal = "instagram", confirmar = true });
        Assert.False(salud.IsError, salud.Json);
        Assert.Equal("Requiere revision", StrProp(salud, "estado"));
        var saludId = GuidProp(salud, "publicacion_id").ToString();
        Assert.True((await Call(ts, actor, "estudio_aprobar_revision", new { publicacion = saludId })).IsError);
        Assert.False((await Call(ts, actor, "estudio_aprobar_revision", new { publicacion = saludId, confirmar = true })).IsError);

        // Cuenta pausada: se avisa en conexiones y al programar.
        await using (var c2 = _fixture.CreateContext(t))
        {
            var c = await c2.MarketingMetaConnections.FindAsync(conIg);
            c!.PausedAtUtc = Ahora;
            c.PausedReason = "token vencido";
            await c2.SaveChangesAsync();
        }
        Assert.Contains("token vencido", (await Call(ts, actor, "estudio_conexiones", new { })).Json);
        Assert.Contains("PAUSADA", (await Call(ts, actor, "estudio_programar", new { pieza = p1, canal = "instagram" })).Json);

        // Resultados: cifras de Meta + vistas del estado de WhatsApp.
        Guid estado;
        await using (var c3 = _fixture.CreateContext(t))
        {
            var post = Guid.Parse(p1);
            MarketingPublication Pub(MarketingChannel canal, Guid? conn) => new()
            {
                TenantId = t,
                PostId = post,
                Channel = canal,
                MetaConnectionId = conn,
                ScheduledAtUtc = Ahora,
                PublicadaAtUtc = Ahora,
                Formato = conn is null ? null : MarketingPublicationFormat.Feed,
                Status = MarketingPublicationStatus.Publicada,
                Permalink = conn is null ? null : "https://www.facebook.com/x/1"
            };
            var a = Pub(MarketingChannel.Facebook, sinIg);
            var b = Pub(MarketingChannel.WhatsAppEstado, null);
            c3.MarketingPublications.AddRange(a, b);
            c3.MarketingPublicationStats.Add(new MarketingPublicationStats { TenantId = t, PublicationId = a.Id, Vistas = 50, MeGusta = 4, IntentoAtUtc = Ahora, ActualizadoAtUtc = Ahora });
            c3.MarketingPublicationViews.Add(new MarketingPublicationView { TenantId = t, PublicationId = b.Id, ExternalMessageId = "m1", ViewerJid = "573001112233@s.whatsapp.net", ViewerPhone = "573001112233", VistoAtUtc = Ahora });
            await c3.SaveChangesAsync();
            estado = b.Id;
        }
        var res = Root(await Call(ts, actor, "estudio_resultados", new { desde = "2026-11-25", hasta = "2026-12-05" }));
        Assert.Equal(2, res.GetProperty("publicadas").GetInt32());
        var primera = res.GetProperty("publicaciones")[0];
        Assert.Equal((50, 4, "2026-12-01 10:00"), (primera.GetProperty("vistas").GetInt32(), primera.GetProperty("me_gusta").GetInt32(), primera.GetProperty("publicada").GetString()!));
        Assert.Equal("https://www.facebook.com/x/1", primera.GetProperty("enlace").GetString());
        var soloWa = Root(await Call(ts, actor, "estudio_resultados", new { pieza = p1, canal = "whatsapp_estado" }));
        Assert.Equal(1, soloWa.GetProperty("totales")[0].GetProperty("vistas").GetInt32());
        Assert.Contains("573001112233", (await Call(ts, actor, "estudio_vistas", new { publicacion = estado.ToString() })).Json);
        Assert.True((await Call(ts, actor, "estudio_vistas", new { publicacion = GuidProp(fb, "publicacion_id").ToString() })).IsError);

        // Otra empresa: ni cuentas, ni resultados, ni puede aprobar o ver vistas ajenas.
        await using var ctxB = _fixture.CreateContext(otra);
        var tsB = Toolset(ctxB, otra, uOtra, new MemFiles(), roles: null, new FakePublisher());
        var actorB = Actor(otra, uOtra);
        Assert.Equal(0, Root(await Call(tsB, actorB, "estudio_conexiones", new { })).GetProperty("meta").GetArrayLength());
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_resultados", new { desde = "2026-11-25" }), "publicadas"));
        Assert.True((await Call(tsB, actorB, "estudio_vistas", new { publicacion = estado.ToString() })).IsError);
        Assert.True((await Call(tsB, actorB, "estudio_simular", new { pieza = p1, canal = "instagram" })).IsError);
    }

    /// <summary>TikTok: la privacidad la elige el usuario y debe permitirla la cuenta; en fotos no hay duo ni stitch.</summary>
    [Fact]
    public async Task Redes_TikTok_ViaMcp()
    {
        var t = await SeedTenantAsync("Estudio TikTok");
        var user = await SeedUserAsync(t, "tik");
        var files = new MemFiles();
        await using (var seed = _fixture.CreateContext(t))
        {
            seed.MarketingTikTokConnections.Add(new MarketingTikTokConnection
            {
                TenantId = t,
                OpenId = "open-" + Guid.NewGuid().ToString("N")[..8],
                DisplayName = "Marca",
                Username = "marca",
                AccessTokenEncrypted = "x",
                AccessExpiresAtUtc = Ahora.AddHours(1),
                RefreshTokenEncrypted = "y",
                RefreshExpiresAtUtc = Ahora.AddDays(100),
                Scopes = "user.info.basic,video.publish,video.upload"
            });
            await seed.SaveChangesAsync();
        }
        await using var ctx = _fixture.CreateContext(t);
        var ts = Toolset(ctx, t, user, files, roles: null, new FakePublisher());
        var actor = Actor(t, user);
        var p = await PiezaJpgAsync(ctx, t, user, files, ts, actor, "Reto", "Mira esto");

        Assert.Contains("privacidad", (await Call(ts, actor, "estudio_programar", new { pieza = p, canal = "tiktok", confirmar = true })).Json);
        // "todos" no esta entre las que permite la cuenta.
        var todos = await Call(ts, actor, "estudio_programar", new { pieza = p, canal = "tiktok", tiktok = new { privacidad = "todos" }, confirmar = true });
        Assert.True(todos.IsError);
        Assert.Contains("no permite la privacidad", todos.Json);
        Assert.Contains("solo_yo", (await Call(ts, actor, "estudio_conexiones", new { diagnostico = true })).Json);

        var ok = await Call(ts, actor, "estudio_programar",
            new { pieza = p, canal = "tiktok", tiktok = new { privacidad = "solo_yo", permitir_duo = true }, confirmar = true });
        Assert.False(ok.IsError, ok.Json);
        var id = GuidProp(ok, "publicacion_id");
        var op = TikTokOpciones.Parse((await ctx.MarketingPublications.FindAsync(id))!.OpcionesCanal)!;
        Assert.Equal(("SELF_ONLY", false), (op.Privacidad!, op.PermitirDuo));
    }

    // ---- Helpers ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private TableroMcpToolset Toolset(EcorexDbContext ctx, Guid tenantId, Usuario user, IFileStorageService files, IRolService? roles,
        IMarketingChannelPublisher? publisher = null)
    {
        var tenant = new TestTenantContext(tenantId, user.PlatformUserId);
        var clock = new FixedClock(Ahora);
        var audit = new AuditWriter(ctx);
        var marketing = new MarketingService(ctx, tenant, files, clock);
        // Solo se usan para listar (Meta) y consultar la cuenta (TikTok): lo demas va en null.
        return new TableroMcpToolset(ctx, null!, null!, null!, roles: roles, marketing: marketing, audit: audit,
            marketingPublish: publisher is null ? null : new MarketingPublishService(ctx, tenant, [publisher], clock),
            metaConns: new MetaConnectionService(ctx, tenant, null!, null!, null!, files, null!, audit, clock),
            tikTokConns: new TikTokConnectionService(ctx, tenant, new PlainProtector(), new FakeTikTok(), new FakeTikTokApp(), audit, clock));
    }

    /// <summary>Pieza en Listo con una imagen JPG en la biblioteca. Devuelve el id.</summary>
    private static async Task<string> PiezaJpgAsync(EcorexDbContext ctx, Guid tenantId, Usuario user, IFileStorageService files,
        TableroMcpToolset ts, McpActor actor, string titulo, string texto)
    {
        var jpg = new byte[64];
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0 }.CopyTo(jpg, 0);
        var m = await new MarketingService(ctx, new TestTenantContext(tenantId, user.PlatformUserId), files, new FixedClock(Ahora))
            .SubirMedioAsync(new MemoryStream(jpg), "foto.jpg", "image/jpeg", null);
        Assert.True(m.Ok, m.Error);
        var p = await Call(ts, actor, "estudio_guardar_pieza", new { titulo, texto, medios = new[] { m.Id.ToString() }, estado_inicial = "listo" });
        Assert.False(p.IsError, p.Json);
        return GuidProp(p, "pieza", "id").ToString();
    }

    private async Task<Guid> SeedMetaAsync(Guid tenantId, string pagina, string? ig)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var c = new MarketingMetaConnection
        {
            TenantId = tenantId,
            PageId = Guid.NewGuid().ToString("N")[..12],
            PageName = pagina,
            Mode = MetaConnectionMode.Manual,
            AccessTokenEncrypted = "x",
            IgUserId = ig is null ? null : "1784",
            IgUsername = ig
        };
        ctx.MarketingMetaConnections.Add(c);
        await ctx.SaveChangesAsync();
        return c.Id;
    }

    private sealed class FakePublisher : IMarketingChannelPublisher
    {
        public MarketingPublishRequest? Ultima { get; private set; }
        public MarketingChannel Channel => MarketingChannel.Instagram;
        public Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
        {
            Ultima = request;
            return Task.FromResult(new MarketingPublishResult(true, 1, Array.Empty<string>(), null, Detalle: "POST /media"));
        }
    }

    private sealed class FakeTikTok : ITikTokApiClient
    {
        public Task<TikTokResult> SendAsync(TikTokRequest request, CancellationToken ct = default)
            => Task.FromResult(new TikTokResult(true, 200,
                "{\"data\":{\"creator_username\":\"marca\",\"privacy_level_options\":[\"SELF_ONLY\",\"MUTUAL_FOLLOW_FRIENDS\"]},\"error\":{\"code\":\"ok\"}}"));
    }

    private sealed class FakeTikTokApp : ITikTokAppConfigService
    {
        public Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> SaveAsync(SaveTikTokAppConfigRequest request, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokAppCredentials?> GetCredentialsAsync(CancellationToken ct = default)
            => Task.FromResult<TikTokAppCredentials?>(new("ck", "cs", false, true));
        public Task<string?> VerificarPrefijoAsync(string prefijo, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokArchivoFirma?> ArchivoFirmaAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class PlainProtector : ISecretProtector
    {
        public string Protect(string plaintext) => plaintext;
        public string Unprotect(string ciphertext) => ciphertext;
    }

    private static McpActor Actor(Guid tenantId, Usuario user)
        => new(tenantId, user.TenantUserId, user.PlatformUserId, "test", false, Guid.NewGuid());

    private static async Task<McpToolResult> Call(TableroMcpToolset ts, McpActor actor, string tool, object args)
        => await ts.ExecuteAsync(tool, JsonSerializer.Serialize(args), actor);

    private static JsonElement Root(McpToolResult r) => JsonDocument.Parse(r.Json).RootElement;
    private static int IntProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetInt32();
    private static long LongProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetInt64();
    private static long LongProp(McpToolResult r, string a, string b) => Root(r).GetProperty(a).GetProperty(b).GetInt64();
    private static string StrProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetString()!;
    private static string StrProp(McpToolResult r, string a, string b) => Root(r).GetProperty(a).GetProperty(b).GetString()!;
    private static Guid GuidProp(McpToolResult r, string name) => Guid.Parse(Root(r).GetProperty(name).GetString()!);
    private static Guid GuidProp(McpToolResult r, string a, string b) => Guid.Parse(Root(r).GetProperty(a).GetProperty(b).GetString()!);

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
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@estudio.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedLineAsync(Guid tenantId, WhatsAppProvider provider)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var l = new WhatsAppLine { TenantId = tenantId, InstanceName = $"linea-{provider}-{Guid.NewGuid():N}"[..30], Provider = provider, Status = WhatsAppLineStatus.Connected };
        ctx.WhatsAppLines.Add(l);
        await ctx.SaveChangesAsync();
        return l.Id;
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

    /// <summary>Gestor de archivos en memoria (igual que en MarketingModuleTests, suficiente para el MCP).</summary>
    private sealed class MemFiles : IFileStorageService
    {
        private readonly Dictionary<Guid, (StoredFileDto Dto, byte[] Bytes)> _files = new();

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default)
        {
            var dto = new StoredFileDto(Guid.CreateVersion7(), request.Module, request.Ref1, request.Ref2, request.FileName,
                request.ContentType, request.Content.LongLength, DateTimeOffset.UtcNow, "Mem");
            _files[dto.Id] = (dto, request.Content);
            return Task.FromResult(dto);
        }
        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(_files.Values.Select(f => f.Dto).ToList());
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? f.Dto : null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? new FileStorageContent(f.Bytes, f.Dto.ContentType ?? "", f.Dto.FileName) : null);
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => ReadAsync(fileId, ct);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(_files.Remove(fileId));
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default)
            => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
    }

    /// <summary>IRolService que niega todo (sin matriz de marketing): para el test de permiso.</summary>
    private sealed class DenyRoles : IRolService
    {
        public Task<EffectivePermissions> ResolveEffectivePermissionsAsync(Guid platformUserId, CancellationToken ct = default)
            => Task.FromResult(EffectivePermissions.FromPermissions(Guid.NewGuid(), Array.Empty<ModulePermissionDto>()));
        public Task<IReadOnlyList<RolDto>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolDetailDto?> GetAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<RolDto>> SaveAsync(Guid? id, string name, string? description, bool isActive, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> DeleteAsync(Guid id, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> SavePermisosAsync(Guid rolId, IReadOnlyList<ModulePermissionDto> permisos, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ModuloInfo>> GetModuleCatalogAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> AssignRoleToUserAsync(Guid tenantUserId, Guid? rolId, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class McpTablerosEstudioTests_Postgres : McpTablerosEstudioTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public McpTablerosEstudioTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class McpTablerosEstudioTests_SqlServer : McpTablerosEstudioTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public McpTablerosEstudioTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
