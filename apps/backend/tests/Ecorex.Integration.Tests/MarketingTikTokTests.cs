using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0229: TikTok en matriz dual PG / SQL Server.
/// - Boton OAuth: canje del code, perfil, tokens CIFRADOS, una fila por cuenta (reconectar actualiza) y aislamiento
///   por tenant.
/// - Renovacion: con el token por vencer, ResolverAsync usa el refresh token y guarda los nuevos (TikTok los rota).
/// - Programar exige cuenta conectada y opciones validas; promesas de salud -> "Requiere revision"; la cola pasa la
///   cuenta y las opciones al publicador y muestra la cuenta como @usuario.
/// - Bloqueante: pausa la cuenta, avisa a los administradores y frena lo demas de esa cuenta. Transitorio: reintento.
/// </summary>
public abstract class MarketingTikTokTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero); // 10:00 en Bogota

    private readonly TenantIsolationDbFixture _fixture;

    protected MarketingTikTokTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task OAuth_GuardaCifrado_ActualizaAlReconectar_Y_AislaPorTenant()
    {
        var tA = await SeedTenantAsync("TikTok A");
        var tB = await SeedTenantAsync("TikTok B");
        var ana = await SeedUserAsync(tA, "ana", TenantRole.Admin);
        var beto = await SeedUserAsync(tB, "beto", TenantRole.Admin);
        var api = new FakeApi();

        await using (var ctx = _fixture.CreateContext(tA))
        {
            var svc = Svc(ctx, tA, ana, api);
            var url = await svc.UrlAutorizacionAsync("https://app.test/marketing/tiktok/callback", "st");
            Assert.StartsWith(TikTokApi.AuthorizeUrl, url);
            Assert.Contains("client_key=ck123", url);
            Assert.Contains("video.publish", Uri.UnescapeDataString(url!));

            var r = await svc.CompletarOAuthAsync("code-1", "https://app.test/marketing/tiktok/callback");
            Assert.True(r.Ok, r.Error);
            var token = api.Calls.First(c => c.Url == TikTokApi.TokenUrl);
            Assert.Equal("authorization_code", token.Form!["grant_type"]);
            Assert.Equal("cs-secreto", token.Form["client_secret"]);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var c = await ctx.MarketingTikTokConnections.SingleAsync();
            Assert.Equal("open-777", c.OpenId);
            Assert.Equal("Posso Digital", c.DisplayName);
            Assert.Equal("possodigital", c.Username);
            Assert.NotEqual("act-1", c.AccessTokenEncrypted);
            Assert.StartsWith("enc:", c.AccessTokenEncrypted);
            Assert.StartsWith("enc:", c.RefreshTokenEncrypted);
            Assert.Equal(Ahora.AddSeconds(7200), c.AccessExpiresAtUtc);
            Assert.Equal(Ahora.AddSeconds(15552000), c.RefreshExpiresAtUtc);
            Assert.Contains("video.publish", c.Scopes);
        }

        // Reconectar la misma cuenta actualiza la fila (no duplica).
        await using (var ctx = _fixture.CreateContext(tA))
        {
            Assert.True((await Svc(ctx, tA, ana, api).CompletarOAuthAsync("code-2", "https://app.test/cb")).Ok);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            Assert.Single(await Svc(ctx, tA, ana, api).ListarAsync());
        }
        // Otra empresa no ve la cuenta.
        await using (var ctx = _fixture.CreateContext(tB))
        {
            var svcB = Svc(ctx, tB, beto, api);
            Assert.Empty(await svcB.ListarAsync());
            var idA = (await Svc(_fixture.CreateContext(tA), tA, ana, api).ListarAsync()).Single().Id;
            Assert.Null((await svcB.ResolverAsync(idA)).Canal);
        }
    }

    [Fact]
    public async Task Negocios_OAuth_CanjeaYRenuevaEnLaApiParaNegocios()
    {
        var t = await SeedTenantAsync("TikTok Negocios");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Admin);
        var api = new FakeApi();
        Guid connId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, ana, api, negocios: true);
            var url = await svc.UrlAutorizacionAsync("https://app.test/marketing/tiktok/callback", "st");
            Assert.Contains("user.info.username", Uri.UnescapeDataString(url!));
            Assert.True(await svc.AppAuditadaAsync());
            Assert.True(await svc.ApiNegociosAsync());

            var r = await svc.CompletarOAuthAsync("code-biz", "https://app.test/marketing/tiktok/callback");
            Assert.True(r.Ok, r.Error);
            connId = r.ConnectionId!.Value;
            var canje = Assert.Single(api.Calls, c => c.Url == TikTokApi.BizTokenUrl);
            Assert.Null(canje.Form);
            Assert.Contains("\"auth_code\":\"code-biz\"", canje.JsonBody);
            Assert.Contains("\"client_id\":\"ck123\"", canje.JsonBody);
            var perfil = Assert.Single(api.Calls, c => c.Url.StartsWith(TikTokApi.BizHost + "/business/get/", StringComparison.Ordinal));
            Assert.Equal("biz-act-1", perfil.Headers!["Access-Token"]);
            Assert.Null(perfil.AccessToken);
            Assert.DoesNotContain(api.Calls, c => c.Url.StartsWith(TikTokApi.ApiHost, StringComparison.Ordinal));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var c = await ctx.MarketingTikTokConnections.SingleAsync();
            Assert.Equal("open-888", c.OpenId);
            Assert.Equal("Empresa Demo", c.DisplayName);
            Assert.Equal("empresademo", c.Username);
            Assert.Equal(Ahora.AddSeconds(86400), c.AccessExpiresAtUtc);
            Assert.StartsWith("enc:", c.AccessTokenEncrypted);
            // Se fuerza el vencimiento para probar la renovacion en la API para negocios.
            c.AccessExpiresAtUtc = Ahora.AddMinutes(1);
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var (canal, error) = await Svc(ctx, t, ana, api, negocios: true).ResolverAsync(connId);
            Assert.Null(error);
            Assert.True(canal!.Negocios);
            Assert.Equal("biz-act-2", canal.AccessToken);
            var renov = Assert.Single(api.Calls, c => c.Url == TikTokApi.BizRefreshUrl);
            Assert.Contains("\"refresh_token\":\"biz-ref-1\"", renov.JsonBody);
        }
    }

    [Fact]
    public async Task Negocios_VerificarPrefijo_GuardaLaFirma_Y_QuedaVerificado()
    {
        var api = new FakeApi();
        await using (var ctx = _fixture.CreateContext(null))
        {
            var app = new TikTokAppConfigService(ctx, new ReversibleProtector(), new NoAudit(), api);
            Assert.Null(await app.SaveAsync(new SaveTikTokAppConfigRequest("7620000000000000001", "biz-secreto", false, true, ApiNegocios: true), Guid.Empty));
            Assert.Contains("https", await app.VerificarPrefijoAsync("http://app.test/mk/", Guid.Empty));
            Assert.Null(await app.VerificarPrefijoAsync("https://app.test/mk/", Guid.Empty));

            var alta = Assert.Single(api.Calls, c => c.Url == TikTokApi.BizPropertyAddUrl);
            Assert.Contains("\"property_type\":2", alta.JsonBody);
            Assert.Contains("\"url\":\"https://app.test/mk/\"", alta.JsonBody);
            Assert.Contains("\"secret\":\"biz-secreto\"", alta.JsonBody);
            Assert.Single(api.Calls, c => c.Url == TikTokApi.BizPropertyVerifyUrl);

            var firma = await app.ArchivoFirmaAsync();
            Assert.Equal(new TikTokArchivoFirma("tiktokFirma123.txt", "tiktok-developers-site-verification=abc"), firma);
            var dto = await app.GetAsync();
            Assert.True(dto!.PropiedadVerificada);
            Assert.Equal("https://app.test/mk/", dto.PropiedadUrl);

            // Volver a la app de developers borra la verificacion (era de la otra app).
            Assert.Null(await app.SaveAsync(new SaveTikTokAppConfigRequest("7620000000000000001", null, false, true, ApiNegocios: false), Guid.Empty));
            Assert.Null(await app.ArchivoFirmaAsync());
            Assert.False((await app.GetAsync())!.PropiedadVerificada);
        }
    }

    [Fact]
    public async Task OAuth_SinPermisoDePublicar_NoConecta()
    {
        var t = await SeedTenantAsync("TikTok Scopes");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Admin);
        var api = new FakeApi { Scope = "user.info.basic" };
        await using var ctx = _fixture.CreateContext(t);
        var r = await Svc(ctx, t, ana, api).CompletarOAuthAsync("code-1", "https://app.test/cb");
        Assert.False(r.Ok);
        Assert.Contains("video.publish", r.Error);
        Assert.Empty(await ctx.MarketingTikTokConnections.ToListAsync());
    }

    [Fact]
    public async Task Resolver_RenuevaElToken_Y_GuardaElRefreshNuevo()
    {
        var t = await SeedTenantAsync("TikTok Refresh");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Admin);
        var connId = await SeedConexionAsync(t, venceEn: TimeSpan.FromMinutes(2));
        var api = new FakeApi();

        await using (var ctx = _fixture.CreateContext(t))
        {
            var (canal, error) = await Svc(ctx, t, ana, api).ResolverAsync(connId);
            Assert.Null(error);
            Assert.Equal("act-1", canal!.AccessToken);
            var refresh = Assert.Single(api.Calls, c => c.Url == TikTokApi.TokenUrl);
            Assert.Equal("refresh_token", refresh.Form!["grant_type"]);
            Assert.Equal("ref-viejo", refresh.Form["refresh_token"]);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var c = await ctx.MarketingTikTokConnections.SingleAsync(x => x.Id == connId);
            Assert.Equal(Ahora.AddSeconds(7200), c.AccessExpiresAtUtc);
            Assert.Equal("enc:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("ref-1")), c.RefreshTokenEncrypted);
        }
        // Con el token vigente no se renueva.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var (canal, _) = await Svc(ctx, t, ana, api).ResolverAsync(connId);
            Assert.Equal("act-1", canal!.AccessToken);
            Assert.Single(api.Calls, c => c.Url == TikTokApi.TokenUrl);
        }
    }

    [Fact]
    public async Task Programar_ExigeCuentaYOpciones_Revision_Y_LaColaPasaLasOpciones()
    {
        var t = await SeedTenantAsync("TikTok Programar");
        var user = await SeedUserAsync(t, "eva", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t);
        var pub = new FakeTikTokPublisher();
        var op = new TikTokOpciones("SELF_ONLY", PermitirComentarios: true);
        Guid sano, promesa;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            sano = await PiezaAsync(svc, "Nueva coleccion", "Llego la coleccion de verano");
            promesa = await PiezaAsync(svc, "Promo", "Resultados garantizados en 30 dias");

            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(sano, MarketingChannel.TikTok, null, null, null))).Ok);
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(sano, MarketingChannel.TikTok, null, null, null,
                TikTokConnectionId: Guid.NewGuid(), TikTok: op))).Ok);
            var sinOp = await svc.ProgramarAsync(new ProgramarPublicacionRequest(sano, MarketingChannel.TikTok, null, null, null, TikTokConnectionId: conn));
            Assert.False(sinOp.Ok);
            var sinPriv = await svc.ProgramarAsync(new ProgramarPublicacionRequest(sano, MarketingChannel.TikTok, null, null, null,
                TikTokConnectionId: conn, TikTok: new TikTokOpciones(null)));
            Assert.Contains("quien puede ver", sinPriv.Error);

            Assert.True((await svc.ProgramarAsync(new ProgramarPublicacionRequest(sano, MarketingChannel.TikTok, null, null, null,
                TikTokConnectionId: conn, TikTok: op))).Ok);
            Assert.True((await svc.ProgramarAsync(new ProgramarPublicacionRequest(promesa, MarketingChannel.TikTok, null, null, null,
                TikTokConnectionId: conn, TikTok: op))).Ok);

            var lista = await svc.ListarPublicacionesAsync();
            var s = lista.Single(x => x.PostId == sano);
            Assert.Equal(MarketingPublicationStatus.Programada, s.Status);
            Assert.Equal(conn, s.TikTokConnectionId);
            Assert.Equal("@possodigital", s.LineaNombre);
            Assert.Null(s.Formato);
            Assert.Equal(MarketingPublicationStatus.RequiereRevision, lista.Single(x => x.PostId == promesa).Status);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, Ahora).PublishDueForTenantAsync(Ahora);
        }
        var req = Assert.Single(pub.Requests);
        Assert.Equal(conn, req.TikTokConnectionId);
        Assert.Equal(op, TikTokOpciones.Parse(req.OpcionesCanal));
        Assert.Null(req.MetaConnectionId);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var p = await ctx.MarketingPublications.SingleAsync(x => x.PostId == sano);
            Assert.Equal(MarketingPublicationStatus.Publicada, p.Status);
            Assert.Equal("https://www.tiktok.com/@possodigital/photo/1", p.Permalink);
        }
    }

    [Fact]
    public async Task Cola_Bloqueante_PausaLaCuenta_Y_Transitorio_Reintenta()
    {
        var t = await SeedTenantAsync("TikTok Pausa");
        var user = await SeedUserAsync(t, "fer", TenantRole.Advisor);
        var admin = await SeedUserAsync(t, "duena", TenantRole.Owner);
        var conn = await SeedConexionAsync(t);
        var pub = new FakeTikTokPublisher
        {
            Next = _ => new MarketingPublishResult(false, 0, Array.Empty<string>(), "TikTok dice que la cuenta llego a su tope diario.",
                ErrorKind: PublishErrorKind.Bloqueante)
        };
        var op = new TikTokOpciones("SELF_ONLY");
        Guid a, b;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            a = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(await PiezaAsync(svc, "Uno", "Primera"), MarketingChannel.TikTok,
                null, null, null, TikTokConnectionId: conn, TikTok: op))).Id!.Value;
            b = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(await PiezaAsync(svc, "Dos", "Segunda"), MarketingChannel.TikTok,
                null, null, null, TikTokConnectionId: conn, TikTok: op))).Id!.Value;
            // "a" vence primero para que el orden de la cola sea determinista.
            var pa0 = await ctx.MarketingPublications.SingleAsync(x => x.Id == a);
            pa0.ScheduledAtUtc = Ahora.AddMinutes(-5);
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, Ahora).PublishDueForTenantAsync(Ahora);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var c = await ctx.MarketingTikTokConnections.SingleAsync(x => x.Id == conn);
            Assert.NotNull(c.PausedAtUtc);
            Assert.Contains("tope diario", c.PausedReason);
            var pa = await ctx.MarketingPublications.SingleAsync(x => x.Id == a);
            Assert.Equal(MarketingPublicationStatus.Fallida, pa.Status);
            Assert.Contains("PAUSADA", pa.Error);
            Assert.Contains(await ctx.Notifications.ToListAsync(), n => n.RecipientTenantUserId == admin.TenantUserId && n.Title.Contains("TikTok"));
        }
        // La cuenta pausada frena la otra publicacion (ni siquiera aparece como tenant con vencidas).
        var luego = Ahora.AddHours(2);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, luego).PublishDueForTenantAsync(luego);
            Assert.DoesNotContain(t, await Cola(ctx, t, pub, luego).FindTenantsWithDueAsync(luego));
        }
        Assert.Single(pub.Requests);

        // Reanudar + transitorio: vuelve a Programada con espera de 2 minutos.
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.True((await new TikTokConnectionService(ctx, new TestTenantContext(t, user.PlatformUserId), new ReversibleProtector(),
                new FakeApi(), new FakeApp(), new NoAudit(), new FixedClock(luego)).ReanudarAsync(conn)).Ok);
        }
        pub.Next = _ => new MarketingPublishResult(false, 0, Array.Empty<string>(), "TikTok pidio bajar el ritmo.", ErrorKind: PublishErrorKind.Transitorio);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, luego).PublishDueForTenantAsync(luego);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var pb = await ctx.MarketingPublications.SingleAsync(x => x.Id == b);
            Assert.Equal(MarketingPublicationStatus.Programada, pb.Status);
            Assert.Equal(luego.AddMinutes(2), pb.ScheduledAtUtc);
            Assert.Contains("Reintento automatico", pb.Error);
            Assert.Null((await ctx.MarketingTikTokConnections.SingleAsync(x => x.Id == conn)).PausedAtUtc);
        }
    }

    [Fact]
    public async Task Cifras_Negocios_CompletaElIdDeLaPublicacion_Y_GuardaLasVistas()
    {
        var t = await SeedTenantAsync("TikTok Cifras");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Admin);
        var connId = await SeedConexionAsync(t, scopes: "user.info.basic,video.publish,video.upload,video.list");
        var api = new FakeApi();
        Guid pubId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var postId = await PiezaAsync(Svc(ctx, t, ana, Ahora), "Video agente", "Mira como un agente ordena tu WhatsApp");
            var pub = new MarketingPublication
            {
                TenantId = t,
                PostId = postId,
                Channel = MarketingChannel.TikTok,
                TikTokConnectionId = connId,
                ScheduledAtUtc = Ahora.AddHours(-3),
                PublicadaAtUtc = Ahora.AddHours(-3),
                Status = MarketingPublicationStatus.Publicada,
                // TikTok solo dio el id de envio al publicar.
                ExternalIds = "v_pub_url~v2-1.abc"
            };
            ctx.MarketingPublications.Add(pub);
            await ctx.SaveChangesAsync();
            pubId = pub.Id;
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var insights = new MarketingInsightsService(ctx, new TestTenantContext(t), null!, null!, new FixedClock(Ahora),
                Svc(ctx, t, ana, api, negocios: true), api);
            Assert.Equal(1, await insights.RefreshNowAsync());
            var estado = Assert.Single(api.Calls, c => c.Url.StartsWith(TikTokApi.BizHost + "/business/publish/status/", StringComparison.Ordinal));
            Assert.Contains("publish_id=v_pub_url", estado.Url);
            var lista = Assert.Single(api.Calls, c => c.Url.StartsWith(TikTokApi.BizHost + "/business/video/list/", StringComparison.Ordinal));
            Assert.Contains("7584120000000000001", Uri.UnescapeDataString(lista.Url));
            Assert.Equal("act-viejo", lista.Headers!["Access-Token"]);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var pub = await ctx.MarketingPublications.SingleAsync(x => x.Id == pubId);
            Assert.Equal("v_pub_url~v2-1.abc,7584120000000000001", pub.ExternalIds);
            Assert.Equal("https://www.tiktok.com/@possodigital/video/7584120000000000001", pub.Permalink);
            var s = await ctx.MarketingPublicationStats.SingleAsync(x => x.PublicationId == pubId);
            Assert.Equal(12, s.Vistas);
            Assert.Equal(9, s.Alcance);
            Assert.Equal(3, s.MeGusta);
            Assert.Equal(1, s.Comentarios);
            Assert.Equal(2, s.Guardados);
            Assert.Null(s.Error);
        }
    }

    [Fact]
    public async Task Cifras_SinPermisoVideoList_ExplicaQueHayQueReconectar()
    {
        var t = await SeedTenantAsync("TikTok Sin Cifras");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Admin);
        var connId = await SeedConexionAsync(t);
        var api = new FakeApi();
        Guid pubId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var postId = await PiezaAsync(Svc(ctx, t, ana, Ahora), "Video", "Texto");
            var pub = new MarketingPublication
            {
                TenantId = t,
                PostId = postId,
                Channel = MarketingChannel.TikTok,
                TikTokConnectionId = connId,
                ScheduledAtUtc = Ahora.AddHours(-1),
                PublicadaAtUtc = Ahora.AddHours(-1),
                Status = MarketingPublicationStatus.Publicada,
                ExternalIds = "v_pub_url~v2-1.abc,7584120000000000001"
            };
            ctx.MarketingPublications.Add(pub);
            await ctx.SaveChangesAsync();
            pubId = pub.Id;
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var insights = new MarketingInsightsService(ctx, new TestTenantContext(t), null!, null!, new FixedClock(Ahora),
                Svc(ctx, t, ana, api, negocios: true), api);
            Assert.Equal(1, await insights.RefreshNowAsync());
            Assert.DoesNotContain(api.Calls, c => c.Url.Contains("/business/video/list/", StringComparison.Ordinal));
            var s = await ctx.MarketingPublicationStats.SingleAsync(x => x.PublicationId == pubId);
            Assert.Null(s.Vistas);
            Assert.Contains("video.list", s.Error);
        }
    }

    // ---- Helpers ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private static TikTokConnectionService Svc(EcorexDbContext ctx, Guid tenantId, Usuario user, FakeApi api, bool negocios = false)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), new ReversibleProtector(), api, new FakeApp(negocios), new NoAudit(),
            new FixedClock(Ahora));

    private static MarketingService Svc(EcorexDbContext ctx, Guid tenantId, Usuario user, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), new MemFiles(), new FixedClock(now));

    private static MarketingPublishService Cola(EcorexDbContext ctx, Guid tenantId, IMarketingChannelPublisher pub, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId), [pub], new FixedClock(now)) { Azar = _ => 0 };

    private static async Task<Guid> PiezaAsync(MarketingService svc, string titulo, string texto)
    {
        var img = await svc.SubirMedioAsync(Jpg(), "foto.jpg", "image/jpeg", null);
        Assert.True(img.Ok, img.Error);
        var r = await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, titulo, texto, null, null, null, null, null, null,
            new[] { img.Id!.Value }, MarketingPostStatus.Listo));
        Assert.True(r.Ok, r.Error);
        return r.Id!.Value;
    }

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre, TenantRole rol)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@tiktok.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = rol, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedConexionAsync(Guid tenantId, TimeSpan? venceEn = null, string? scopes = null)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new ReversibleProtector();
        var c = new MarketingTikTokConnection
        {
            TenantId = tenantId,
            OpenId = "open-" + Guid.NewGuid().ToString("N")[..8],
            DisplayName = "Posso Digital",
            Username = "possodigital",
            AccessTokenEncrypted = p.Protect("act-viejo"),
            AccessExpiresAtUtc = Ahora + (venceEn ?? TimeSpan.FromHours(1)),
            RefreshTokenEncrypted = p.Protect("ref-viejo"),
            RefreshExpiresAtUtc = Ahora.AddDays(100),
            Scopes = scopes ?? "user.info.basic,video.publish,video.upload"
        };
        ctx.MarketingTikTokConnections.Add(c);
        await ctx.SaveChangesAsync();
        return c.Id;
    }

    /// <summary>JPEG minimo (firma SOI + APP0) para el sniff de la biblioteca.</summary>
    private static MemoryStream Jpg()
    {
        var b = new byte[64];
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0 }.CopyTo(b, 0);
        return new MemoryStream(b);
    }

    private sealed class FakeApi : ITikTokApiClient
    {
        private int _n;
        public string Scope { get; set; } = "user.info.basic,video.publish,video.upload";
        public List<TikTokRequest> Calls { get; } = new();

        public Task<TikTokResult> SendAsync(TikTokRequest request, CancellationToken ct = default)
        {
            Calls.Add(request);
            if (request.Url == TikTokApi.TokenUrl)
            {
                _n++;
                return Task.FromResult(new TikTokResult(true, 200,
                    $"{{\"access_token\":\"act-{_n}\",\"expires_in\":7200,\"refresh_token\":\"ref-{_n}\",\"refresh_expires_in\":15552000,\"open_id\":\"open-777\",\"scope\":\"{Scope}\",\"token_type\":\"Bearer\"}}"));
            }
            if (request.Url == TikTokApi.BizTokenUrl || request.Url == TikTokApi.BizRefreshUrl)
            {
                _n++;
                return Task.FromResult(new TikTokResult(true, 200,
                    $"{{\"code\":0,\"message\":\"OK\",\"data\":{{\"access_token\":\"biz-act-{_n}\",\"expires_in\":86400,\"refresh_token\":\"biz-ref-{_n}\",\"refresh_token_expires_in\":31536000,\"open_id\":\"open-888\",\"scope\":\"user.info.basic,user.info.username,video.publish,video.upload\"}}}}"));
            }
            if (request.Url.StartsWith(TikTokApi.BizHost + "/business/get/", StringComparison.Ordinal))
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"code\":0,\"message\":\"OK\",\"data\":{\"display_name\":\"Empresa Demo\",\"username\":\"empresademo\",\"profile_image\":\"https://p16.tiktokcdn.com/e.jpg\"}}"));
            }
            if (request.Url == TikTokApi.BizPropertyAddUrl)
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"code\":0,\"message\":\"OK\",\"data\":{\"url_property_info\":{\"file_name\":\"tiktokFirma123.txt\",\"signature\":\"tiktok-developers-site-verification=abc\",\"property_status\":2,\"property_type\":2,\"url\":\"https://app.test/mk/\"}}}"));
            }
            if (request.Url == TikTokApi.BizPropertyVerifyUrl)
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"code\":0,\"message\":\"OK\",\"data\":{\"url_property_info\":{\"file_name\":\"tiktokFirma123.txt\",\"signature\":\"tiktok-developers-site-verification=abc\",\"property_status\":1,\"property_type\":2,\"url\":\"https://app.test/mk/\"}}}"));
            }
            if (request.Url.StartsWith(TikTokApi.BizHost + "/business/publish/status/", StringComparison.Ordinal))
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"code\":0,\"message\":\"OK\",\"data\":{\"status\":\"PUBLISH_COMPLETE\",\"post_ids\":[\"7584120000000000001\"]}}"));
            }
            if (request.Url.StartsWith(TikTokApi.BizHost + "/business/video/list/", StringComparison.Ordinal))
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"code\":0,\"message\":\"OK\",\"data\":{\"videos\":[{\"item_id\":\"7584120000000000001\",\"create_time\":1765195200,\"video_views\":12,\"likes\":3,\"comments\":1,\"shares\":0,\"favorites\":2,\"reach\":9}],\"has_more\":false}}"));
            }
            if (request.Url == TikTokApi.UserInfoUrl)
            {
                return Task.FromResult(new TikTokResult(true, 200,
                    "{\"data\":{\"user\":{\"open_id\":\"open-777\",\"display_name\":\"Posso Digital\",\"username\":\"possodigital\",\"avatar_url\":\"https://p16.tiktokcdn.com/a.jpg\"}},\"error\":{\"code\":\"ok\"}}"));
            }
            return Task.FromResult(new TikTokResult(true, 200, "{\"data\":{},\"error\":{\"code\":\"ok\"}}"));
        }
    }

    private sealed class FakeApp(bool negocios = false) : ITikTokAppConfigService
    {
        public Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default)
            => Task.FromResult<TikTokAppConfigDto?>(new("ck123", true, false, true, negocios, negocios ? "https://app.test/mk/" : null, negocios));
        public Task<string?> SaveAsync(SaveTikTokAppConfigRequest request, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokAppCredentials?> GetCredentialsAsync(CancellationToken ct = default)
            => Task.FromResult<TikTokAppCredentials?>(new("ck123", "cs-secreto", false, true, negocios));
        public Task<string?> VerificarPrefijoAsync(string prefijo, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokArchivoFirma?> ArchivoFirmaAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeTikTokPublisher : IMarketingChannelPublisher
    {
        private int _n;
        public MarketingChannel Channel => MarketingChannel.TikTok;
        public List<MarketingPublishRequest> Requests { get; } = new();
        public Func<MarketingPublishRequest, MarketingPublishResult>? Next { get; set; }

        public Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            if (Next is not null) { return Task.FromResult(Next(request)); }
            _n++;
            return Task.FromResult(new MarketingPublishResult(true, 1, new[] { $"p_pub_{_n}", _n.ToString() }, null,
                Permalink: $"https://www.tiktok.com/@possodigital/photo/{_n}"));
        }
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
public sealed class MarketingTikTokTests_Postgres : MarketingTikTokTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MarketingTikTokTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MarketingTikTokTests_SqlServer : MarketingTikTokTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MarketingTikTokTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
