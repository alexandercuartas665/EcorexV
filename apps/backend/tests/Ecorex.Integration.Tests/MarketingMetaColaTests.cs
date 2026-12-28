using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0227 olas 2-3: programar en Facebook/Instagram y la cola con reglas de Meta, en matriz dual PG / SQL Server.
/// - Programar exige pagina conectada (e Instagram vinculado); promesas de salud -> "Requiere revision" (la cola
///   no la toma) -> Aprobar -> sale.
/// - Exito guarda el permalink; dos vencidas de la misma pagina: la segunda se corre por la separacion minima.
/// - Ritmo: con el tope diario lleno se reprograma al dia siguiente a la hora de inicio (zona del tenant).
/// - Bloqueante (190): pausa la pagina, avisa a los administradores y frena las demas publicaciones de esa pagina.
/// - Transitorio: reintento con espera creciente; al tercer intento queda Fallida. Duplicado (506): sin reintento.
/// </summary>
public abstract class MarketingMetaColaTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero); // 10:00 en Bogota

    private readonly TenantIsolationDbFixture _fixture;

    protected MarketingMetaColaTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Programar_ExigeConexion_Y_RevisionDeSalud()
    {
        var t = await SeedTenantAsync("Meta Programar");
        var user = await SeedUserAsync(t, "eva", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t, ig: false);
        var pub = new FakeMetaPublisher(MarketingChannel.Facebook);
        Guid postSano, postPromesa;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            postSano = await PiezaAsync(svc, "Nueva coleccion", "Llego la coleccion de verano");
            postPromesa = await PiezaAsync(svc, "Promo", "Resultados garantizados en 30 dias");

            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postSano, MarketingChannel.Facebook, null, null, null))).Ok);
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postSano, MarketingChannel.Facebook, null, null, null, Guid.NewGuid()))).Ok);
            var ig = await svc.ProgramarAsync(new ProgramarPublicacionRequest(postSano, MarketingChannel.Instagram, null, null, null, conn,
                MarketingPublicationFormat.Feed));
            Assert.False(ig.Ok);
            Assert.Contains("Instagram", ig.Error);

            var ok = await svc.ProgramarAsync(new ProgramarPublicacionRequest(postSano, MarketingChannel.Facebook, null, null, "Texto FB", conn));
            Assert.True(ok.Ok, ok.Error);
            var rev = await svc.ProgramarAsync(new ProgramarPublicacionRequest(postPromesa, MarketingChannel.Facebook, null, null, null, conn,
                MarketingPublicationFormat.Feed));
            Assert.True(rev.Ok, rev.Error);

            var lista = await svc.ListarPublicacionesAsync();
            var sana = lista.Single(x => x.PostId == postSano);
            Assert.Equal(MarketingPublicationStatus.Programada, sana.Status);
            Assert.Equal(MarketingPublicationFormat.Feed, sana.Formato);
            Assert.Equal(conn, sana.MetaConnectionId);
            Assert.Equal("Posso Digital", sana.LineaNombre);
            Assert.Equal(MarketingPublicationStatus.RequiereRevision, lista.Single(x => x.PostId == postPromesa).Status);
            Assert.Contains((await svc.DetalleAsync(postPromesa))!.Bitacora, e => e.Tipo == "revision" && e.Detalle!.Contains("resultados garantizados"));
            Assert.Equal(MarketingPostStatus.Programado, (await svc.DetalleAsync(postPromesa))!.Status);
        }

        // La cola publica la sana y NO toca la que espera revision.
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, Ahora).PublishDueForTenantAsync(Ahora);
        }
        Assert.Single(pub.Requests);
        Assert.Equal("Texto FB", pub.Requests[0].Texto[..8]);
        Assert.Equal(conn, pub.Requests[0].MetaConnectionId);
        Assert.Equal(MarketingPublicationFormat.Feed, pub.Requests[0].Formato);

        // Aprobar -> vuelve a la cola; sale en el siguiente hueco (separacion de 45 min con la anterior).
        Guid revId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            revId = (await svc.ListarPublicacionesAsync()).Single(x => x.PostId == postPromesa).Id;
            Assert.True((await svc.AprobarRevisionAsync(revId)).Ok);
            Assert.False((await svc.AprobarRevisionAsync(revId)).Ok);
        }
        var despues = Ahora.AddHours(1);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, despues).PublishDueForTenantAsync(despues);
        }
        Assert.Equal(2, pub.Requests.Count);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var p = await ctx.MarketingPublications.SingleAsync(x => x.Id == revId);
            Assert.Equal(MarketingPublicationStatus.Publicada, p.Status);
            Assert.Equal("https://www.facebook.com/posso/posts/2", p.Permalink);
        }
    }

    [Fact]
    public async Task Cola_Permalink_Separacion_Y_TopeDiario()
    {
        var t = await SeedTenantAsync("Meta Ritmo");
        var user = await SeedUserAsync(t, "fer", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t, ig: true);
        var pub = new FakeMetaPublisher(MarketingChannel.Facebook);
        Guid a, b;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            var p1 = await PiezaAsync(svc, "Uno", "Primera");
            var p2 = await PiezaAsync(svc, "Dos", "Segunda");
            a = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p1, MarketingChannel.Facebook, null, null, null, conn))).Id!.Value;
            b = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p2, MarketingChannel.Facebook, null, null, null, conn))).Id!.Value;
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, Ahora).PublishDueForTenantAsync(Ahora);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var pa = await ctx.MarketingPublications.SingleAsync(x => x.Id == a);
            var pb = await ctx.MarketingPublications.SingleAsync(x => x.Id == b);
            Assert.Equal(MarketingPublicationStatus.Publicada, pa.Status);
            Assert.Equal("https://www.facebook.com/posso/posts/1", pa.Permalink);
            Assert.Equal("111_1", pa.ExternalIds);
            Assert.Equal(MarketingPostStatus.Publicado, (await ctx.MarketingPosts.SingleAsync(x => x.Id == pa.PostId)).Status);
            // La segunda vencia a la vez: se corre 45 min (separacion) y queda en la bitacora.
            Assert.Equal(MarketingPublicationStatus.Programada, pb.Status);
            Assert.Equal(Ahora.AddMinutes(45), pb.ScheduledAtUtc);
            Assert.Contains(await ctx.MarketingPostEvents.Where(e => e.PostId == pb.PostId).ToListAsync(), e => e.Tipo == "ritmo");
        }
        Assert.Single(pub.Requests);

        // Tope diario: con 3 publicaciones de muro hoy en Facebook, la siguiente pasa a manana 07:00 (Bogota).
        await using (var ctx = _fixture.CreateContext(t))
        {
            var postId = (await ctx.MarketingPublications.SingleAsync(x => x.Id == a)).PostId;
            foreach (var h in new[] { 13, 14 })
            {
                ctx.MarketingPublications.Add(new MarketingPublication
                {
                    TenantId = t,
                    PostId = postId,
                    Channel = MarketingChannel.Facebook,
                    MetaConnectionId = conn,
                    Formato = MarketingPublicationFormat.Feed,
                    Status = MarketingPublicationStatus.Publicada,
                    ScheduledAtUtc = Ahora.AddHours(h - 15),
                    PublicadaAtUtc = Ahora.AddHours(h - 15).AddMinutes(-30)
                });
            }
            await ctx.SaveChangesAsync();
        }
        var luego = Ahora.AddMinutes(50);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, pub, luego).PublishDueForTenantAsync(luego);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var pb = await ctx.MarketingPublications.SingleAsync(x => x.Id == b);
            Assert.Equal(MarketingPublicationStatus.Programada, pb.Status);
            Assert.Equal(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero), pb.ScheduledAtUtc); // 07:00 Bogota
        }
        Assert.Single(pub.Requests);
    }

    [Fact]
    public async Task Cola_Bloqueante_PausaYAvisa()
    {
        var t = await SeedTenantAsync("Meta Bloqueo");
        var admin = await SeedUserAsync(t, "gabi", TenantRole.Admin);
        var asesor = await SeedUserAsync(t, "hugo", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t, ig: true);
        var fb = new FakeMetaPublisher(MarketingChannel.Facebook)
        {
            Next = _ => new MarketingPublishResult(false, 0, Array.Empty<string>(), "Facebook: HTTP 400: token vencido (codigo 190)",
                ErrorKind: PublishErrorKind.Bloqueante)
        };
        var ig = new FakeMetaPublisher(MarketingChannel.Instagram);
        Guid a, b;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, admin, Ahora);
            var p1 = await PiezaAsync(svc, "Uno", "Primera", jpg: true);
            a = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p1, MarketingChannel.Facebook, null, null, null, conn))).Id!.Value;
            // Instagram un minuto despues: orden determinista en la cola (primero Facebook).
            b = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p1, MarketingChannel.Instagram, null,
                TimeZoneInfo.ConvertTime(Ahora.AddMinutes(1), Bogota).DateTime, null, conn, MarketingPublicationFormat.Feed))).Id!.Value;
        }
        var corrida = Ahora.AddMinutes(2);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, [fb, ig], corrida).PublishDueForTenantAsync(corrida);
        }
        Assert.Single(fb.Requests);
        Assert.Empty(ig.Requests); // la pagina quedo pausada antes de llegar a Instagram

        await using (var ctx = _fixture.CreateContext(t))
        {
            var pa = await ctx.MarketingPublications.SingleAsync(x => x.Id == a);
            Assert.Equal(MarketingPublicationStatus.Fallida, pa.Status);
            Assert.Contains("PAUSADA", pa.Error);
            Assert.Equal(MarketingPublicationStatus.Programada, (await ctx.MarketingPublications.SingleAsync(x => x.Id == b)).Status);
            var c = await ctx.MarketingMetaConnections.SingleAsync(x => x.Id == conn);
            Assert.NotNull(c.PausedAtUtc);
            Assert.Contains("codigo 190", c.PausedReason);
            var avisos = await ctx.Notifications.Where(n => n.LinkRoute == "/marketing?tab=conexiones").ToListAsync();
            var aviso = Assert.Single(avisos);
            Assert.Equal(admin.TenantUserId, aviso.RecipientTenantUserId);
            Assert.Contains("Posso Digital", aviso.Title);
            Assert.NotEqual(asesor.TenantUserId, aviso.RecipientTenantUserId);
        }
        // El barrido de plataforma ya no ve este tenant (lo unico vencido es de una pagina pausada).
        await using (var ctx = _fixture.CreateContext(t))
        {
            var tenants = await Cola(ctx, t, [fb, ig], Ahora).FindTenantsWithDueAsync(Ahora.AddMinutes(5));
            Assert.DoesNotContain(t, tenants);
        }
    }

    [Fact]
    public async Task Cola_TransitorioReintenta_DuplicadoNo()
    {
        var t = await SeedTenantAsync("Meta Reintentos");
        var user = await SeedUserAsync(t, "ines", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t, ig: false);
        var fb = new FakeMetaPublisher(MarketingChannel.Facebook)
        {
            Next = req => req.Texto.StartsWith("Dup")
                ? new MarketingPublishResult(false, 0, Array.Empty<string>(), "Facebook: duplicado (codigo 506)", ErrorKind: PublishErrorKind.Duplicado)
                : new MarketingPublishResult(false, 0, Array.Empty<string>(), "Facebook: limite (codigo 613)", ErrorKind: PublishErrorKind.Transitorio)
        };
        Guid tr, dup;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, Ahora);
            var p1 = await PiezaAsync(svc, "Uno", "Transitoria");
            var p2 = await PiezaAsync(svc, "Dos", "Duplicada");
            tr = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p1, MarketingChannel.Facebook, null, null, null, conn))).Id!.Value;
            dup = (await svc.ProgramarAsync(new ProgramarPublicacionRequest(p2, MarketingChannel.Facebook, null,
                TimeZoneInfo.ConvertTime(Ahora.AddHours(2), Bogota).DateTime, null, conn))).Id!.Value;
        }

        // Intento 1 -> +2 min; intento 2 -> +4 min; intento 3 -> Fallida.
        var reloj = Ahora;
        for (var intento = 1; intento <= 3; intento++)
        {
            await using (var ctx = _fixture.CreateContext(t))
            {
                await Cola(ctx, t, fb, reloj).PublishDueForTenantAsync(reloj);
            }
            await using var check = _fixture.CreateContext(t);
            var p = await check.MarketingPublications.SingleAsync(x => x.Id == tr);
            Assert.Equal(intento, p.Intentos);
            if (intento < 3)
            {
                Assert.Equal(MarketingPublicationStatus.Programada, p.Status);
                Assert.Equal(reloj + MetaErrorPolicy.Espera(intento), p.ScheduledAtUtc);
                Assert.Contains($"Reintento automatico {intento + 1} de 3", p.Error);
                reloj = p.ScheduledAtUtc;
            }
            else
            {
                Assert.Equal(MarketingPublicationStatus.Fallida, p.Status);
            }
        }
        Assert.Equal(3, fb.Requests.Count);

        // Duplicado: un solo intento y Fallida con explicacion.
        var mas = Ahora.AddHours(2).AddMinutes(1);
        await using (var ctx = _fixture.CreateContext(t))
        {
            await Cola(ctx, t, fb, mas).PublishDueForTenantAsync(mas);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var p = await ctx.MarketingPublications.SingleAsync(x => x.Id == dup);
            Assert.Equal(MarketingPublicationStatus.Fallida, p.Status);
            Assert.Equal(1, p.Intentos);
            Assert.Contains("ya existe", p.Error);
        }
        Assert.Equal(4, fb.Requests.Count);
    }

    /// <summary>
    /// Cifras de Meta: se guardan por publicacion, se respeta el intervalo, lo que falla conserva el ultimo valor y no
    /// pausa la pagina, y otra empresa no las ve.
    /// </summary>
    [Fact]
    public async Task Cifras_SeGuardan_RespetanElIntervalo_YNoPausan()
    {
        var t = await SeedTenantAsync("Meta Cifras");
        var otra = await SeedTenantAsync("Meta Cifras Otra");
        var user = await SeedUserAsync(t, "gil", TenantRole.Advisor);
        var conn = await SeedConexionAsync(t, ig: true);
        Guid fb, ig;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var post = await PiezaAsync(Svc(ctx, t, user, Ahora), "Cifras", "Hola");
            MarketingPublication Pub(MarketingChannel canal, string ids, MarketingPublicationFormat formato, DateTimeOffset cuando) => new()
            {
                TenantId = t,
                PostId = post,
                Channel = canal,
                MetaConnectionId = conn,
                ExternalIds = ids,
                Formato = formato,
                ScheduledAtUtc = cuando,
                PublicadaAtUtc = cuando,
                Status = MarketingPublicationStatus.Publicada
            };
            var pFb = Pub(MarketingChannel.Facebook, "111_5", MarketingPublicationFormat.Feed, Ahora.AddHours(-1));
            var pIg = Pub(MarketingChannel.Instagram, "900", MarketingPublicationFormat.Feed, Ahora.AddHours(-1));
            // No se consultan: historia de Facebook, historia de Instagram vencida y lo de hace mas de un mes.
            ctx.MarketingPublications.AddRange(pFb, pIg,
                Pub(MarketingChannel.Facebook, "777", MarketingPublicationFormat.Historia, Ahora.AddHours(-1)),
                Pub(MarketingChannel.Instagram, "778", MarketingPublicationFormat.Historia, Ahora.AddHours(-25)),
                Pub(MarketingChannel.Instagram, "779", MarketingPublicationFormat.Feed, Ahora.AddDays(-31)));
            await ctx.SaveChangesAsync();
            (fb, ig) = (pFb.Id, pIg.Id);
        }

        var graph = new FakeGraph();
        graph.On("v27.0/900", r => Json("{\"like_count\":3,\"comments_count\":1}"));
        graph.On("v27.0/900/insights", _ => Json("{\"data\":[{\"name\":\"views\",\"values\":[{\"value\":40}]},{\"name\":\"reach\",\"values\":[{\"value\":25}]}]}"));
        graph.On("v27.0/111_5", r => r.Fields!["fields"].StartsWith("comments", StringComparison.Ordinal)
            ? Json("{\"comments\":{\"summary\":{\"total_count\":2}}}")
            : Json("{\"reactions\":{\"summary\":{\"total_count\":7}}}"));
        graph.On("v27.0/111_5/insights", _ => new MetaResult(false, 403, null, 200, null, "permiso"));

        async Task<int> Refrescar(DateTimeOffset cuando)
        {
            await using (var sys = _fixture.CreateContext(tenantId: null))
            {
                var due = await Insights(sys, null, graph, conn, cuando).FindTenantsWithDueAsync(cuando);
                Assert.DoesNotContain(otra, due);
            }
            await using var ctx = _fixture.CreateContext(t);
            return await Insights(ctx, t, graph, conn, cuando).RefreshDueForTenantAsync(cuando);
        }

        Assert.Equal(2, await Refrescar(Ahora));
        Assert.Equal(0, await Refrescar(Ahora.AddMinutes(20)));
        await using (var ctx = _fixture.CreateContext(t))
        {
            var lista = await Svc(ctx, t, user, Ahora).ListarPublicacionesAsync();
            var cIg = lista.Single(x => x.Id == ig).Cifras!;
            Assert.Equal((40, 25, 3, 1), (cIg.Vistas, cIg.Alcance, cIg.MeGusta, cIg.Comentarios));
            Assert.Null(cIg.Error);
            var cFb = lista.Single(x => x.Id == fb).Cifras!;
            Assert.Null(cFb.Vistas);
            Assert.Equal((7, 2, 0), (cFb.MeGusta, cFb.Comentarios, cFb.Compartidos));
            Assert.Contains("read_insights", cFb.Error);
            Assert.Equal(2, await ctx.MarketingPublicationStats.CountAsync());
            // Que falte el permiso de cifras no pausa la pagina.
            Assert.Null((await ctx.MarketingMetaConnections.SingleAsync(x => x.Id == conn)).PausedAtUtc);
        }

        // Meta cae: se conserva lo ultimo. Luego vuelve con mas vistas.
        graph.On("v27.0/900/insights", _ => MetaResult.Network("sin red"));
        Assert.Equal(2, await Refrescar(Ahora.AddMinutes(31)));
        await using (var ctx = _fixture.CreateContext(t))
        {
            var s = await ctx.MarketingPublicationStats.SingleAsync(x => x.PublicationId == ig);
            Assert.Equal(40, s.Vistas);
            Assert.NotNull(s.Error);
        }
        graph.On("v27.0/900/insights", _ => Json("{\"data\":[{\"name\":\"views\",\"values\":[{\"value\":41}]}]}"));
        await using (var ctx = _fixture.CreateContext(t))
        {
            // El boton no espera los 30 minutos, pero no repite lo consultado hace menos de uno.
            Assert.Equal(0, await Insights(ctx, t, graph, conn, Ahora.AddMinutes(31.5)).RefreshNowAsync());
            Assert.Equal(2, await Insights(ctx, t, graph, conn, Ahora.AddMinutes(33)).RefreshNowAsync());
            var s = await ctx.MarketingPublicationStats.AsNoTracking().SingleAsync(x => x.PublicationId == ig);
            Assert.Equal((41, 25), (s.Vistas, s.Alcance));
            Assert.Null(s.Error);
        }

        await using (var ctx = _fixture.CreateContext(otra)) { Assert.Empty(await ctx.MarketingPublicationStats.ToListAsync()); }
    }

    // ---- Helpers ----

    private static MetaResult Json(string body) => new(true, 200, body);

    private static MarketingInsightsService Insights(EcorexDbContext ctx, Guid? tenantId, FakeGraph graph, Guid connId, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId), new FakeConexiones(connId), graph, new FixedClock(now));

    private sealed class FakeGraph : IMetaGraphClient
    {
        private readonly Dictionary<string, Func<MetaRequest, MetaResult>> _routes = new(StringComparer.Ordinal);

        public void On(string path, Func<MetaRequest, MetaResult> handler) => _routes[path] = handler;

        public Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default)
            => Task.FromResult(_routes[request.Path](request));
    }

    /// <summary>Solo resuelve la pagina con un token de mentira; lo demas no se usa en las cifras.</summary>
    private sealed class FakeConexiones(Guid connId) : IMetaConnectionService
    {
        public Task<(MetaCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<(MetaCanal?, string?)>((new MetaCanal(new MarketingMetaConnection { Id = connId, PageId = "111" },
                new MetaCreds("token", null), "v27.0"), null));

        public Task<IReadOnlyList<MetaConnectionDto>> ListarAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> OAuthDisponibleAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> ConectarManualAsync(ConectarMetaManualRequest req, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> UrlAutorizacionAsync(string redirectUri, string state, bool incluirAnuncios = false, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MetaOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaPaginaCandidataDto>> CandidatasAsync(string nonce, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaCuentaCandidataDto>> CuentasCandidatasAsync(string nonce, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> GuardarCandidatasAsync(string nonce, IReadOnlyList<string> pageIds, IReadOnlyList<string>? adAccountIds = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> PruebaOcultaAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesMetaRequest req, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static readonly TimeZoneInfo Bogota = Ecorex.Application.Scheduling.ScheduledJobRecurrence.ResolveTimeZone("America/Bogota");

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private static MarketingService Svc(EcorexDbContext ctx, Guid tenantId, Usuario user, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), new MemFiles(), new FixedClock(now));

    private static MarketingPublishService Cola(EcorexDbContext ctx, Guid tenantId, FakeMetaPublisher pub, DateTimeOffset now)
        => Cola(ctx, tenantId, [pub], now);

    private static MarketingPublishService Cola(EcorexDbContext ctx, Guid tenantId, IEnumerable<IMarketingChannelPublisher> pubs, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId), pubs, new FixedClock(now)) { Azar = _ => 0 };

    private static async Task<Guid> PiezaAsync(MarketingService svc, string titulo, string texto, bool jpg = false)
    {
        var medios = new List<Guid>();
        if (jpg)
        {
            var img = await svc.SubirMedioAsync(Jpg(), "foto.jpg", "image/jpeg", null);
            Assert.True(img.Ok, img.Error);
            medios.Add(img.Id!.Value);
        }
        var r = await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, titulo, texto, null, null, null, null, null, null,
            medios, MarketingPostStatus.Listo));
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
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@meta.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = rol, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedConexionAsync(Guid tenantId, bool ig)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var c = new MarketingMetaConnection
        {
            TenantId = tenantId,
            PageId = "111",
            PageName = "Posso Digital",
            Mode = MetaConnectionMode.Manual,
            AccessTokenEncrypted = "enc:x",
            IgUserId = ig ? "1784" : null,
            IgUsername = ig ? "possodigital" : null
        };
        ctx.MarketingMetaConnections.Add(c);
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

    private sealed class FakeMetaPublisher(MarketingChannel channel) : IMarketingChannelPublisher
    {
        private int _n;
        public MarketingChannel Channel => channel;
        public List<MarketingPublishRequest> Requests { get; } = new();
        public Func<MarketingPublishRequest, MarketingPublishResult>? Next { get; set; }

        public Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            if (Next is not null) { return Task.FromResult(Next(request)); }
            _n++;
            return Task.FromResult(new MarketingPublishResult(true, 1, new[] { $"111_{_n}" }, null,
                Permalink: $"https://www.facebook.com/posso/posts/{_n}"));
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
public sealed class MarketingMetaColaTests_Postgres : MarketingMetaColaTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MarketingMetaColaTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MarketingMetaColaTests_SqlServer : MarketingMetaColaTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MarketingMetaColaTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
