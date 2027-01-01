using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0265 (publicidad pagada en Meta desde el Estudio de contenido) en matriz dual PostgreSQL / SQL Server:
/// - Cuenta publicitaria con token manual: cifrado, aislada por tenant (otro tenant no la ve ni la pausa).
/// - Boton de Facebook: lista tambien las cuentas publicitarias y guarda el token de usuario cifrado en modo OAuth.
/// - Promocion: se crea TODO EN PAUSA por pasos; si un paso falla a mitad, el reintento sigue desde ahi sin repetir
///   lo ya creado. Aprobar activa anuncio -> conjunto -> campana (la campana al final) y trae cifras.
/// - Tope del mes: al sincronizar y pasarlo, pausa la cuenta, pausa en Meta lo activo y avisa a los administradores.
/// </summary>
public abstract class MarketingMetaAdsTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 26, 15, 0, 0, TimeSpan.Zero);
    private const string AdsToken = "EAAads-token-de-prueba-0123456789";

    // Valores inventados. Van aparte del JSON para que el escaner de secretos del CI no los tome por claves reales.
    private const string Corto = "EAA-corto-de-prueba-de-prueba";
    private const string Largo = "EAA-largo-de-prueba-de-prueba";
    private const string DePagina = "EAA-pagina-de-prueba-de-prueba";

    private readonly TenantIsolationDbFixture _fixture;

    protected MarketingMetaAdsTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    private static string V(string path) => MetaGraph.Path(MetaGraph.DefaultVersion, path);

    private static MetaResult Ok(string body) => new(true, 200, body, null, null, null);

    private const string CuentaJson = """{"id":"act_555","name":"BITCODE Ads","currency":"COP","timezone_name":"America/Bogota","account_status":1,"funding_source":"77","min_daily_budget":4000}""";

    [Fact]
    public async Task CuentaManual_CifradaYAisladaPorTenant()
    {
        var tA = await SeedTenantAsync("Ads A");
        var tB = await SeedTenantAsync("Ads B");
        var ana = await SeedUserAsync(tA, "ana", TenantRole.Advisor);
        var beto = await SeedUserAsync(tB, "beto", TenantRole.Advisor);
        var graph = new FakeGraph();
        graph.On(V("act_555"), _ => Ok(CuentaJson));

        Guid id;
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var svc = Ads(ctx, tA, ana, graph, Ahora);
            Assert.False((await svc.ConectarCuentaManualAsync(new ConectarCuentaAdsManualRequest("abc", AdsToken, null, null))).Ok);
            var r = await svc.ConectarCuentaManualAsync(new ConectarCuentaAdsManualRequest("555", AdsToken, null, null));
            Assert.True(r.Ok, r.Error);
            var c = Assert.Single(await svc.ListarCuentasAsync());
            id = c.Id;
            Assert.Equal("act_555", c.AdAccountId);
            Assert.Equal("COP", c.Moneda);
            Assert.True(c.TieneMedioPago);
            Assert.Equal(MetaConnectionMode.Manual, c.Mode);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var e = await ctx.MarketingAdAccounts.SingleAsync(x => x.Id == id);
            Assert.StartsWith("enc:", e.AccessTokenEncrypted);
            Assert.DoesNotContain(AdsToken, e.AccessTokenEncrypted);
        }

        // Otro tenant: no la ve, no la diagnostica, no la pausa ni promociona con ella.
        await using (var ctx = _fixture.CreateContext(tB))
        {
            var svc = Ads(ctx, tB, beto, graph, Ahora);
            Assert.Empty(await svc.ListarCuentasAsync());
            Assert.False((await svc.DiagnosticoCuentaAsync(id))[0].Ok);
            Assert.False((await svc.PausarCuentaAsync(id, null)).Ok);
            Assert.False((await svc.DesconectarCuentaAsync(id)).Ok);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            Assert.Null((await ctx.MarketingAdAccounts.SingleAsync(x => x.Id == id)).PausedAtUtc);
        }
    }

    [Fact]
    public async Task BotonFacebook_TraeCuentasPublicitarias()
    {
        var t = await SeedTenantAsync("Ads OAuth");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Advisor);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var app = new FakeApp(new MetaAppCredentials("777", "secreto-plataforma", null, "v27.0", true));
        var graph = new FakeGraph();
        graph.On("v27.0/oauth/access_token", req => Ok(req.Fields!.ContainsKey("code")
            ? $$"""{"access_token":"{{Corto}}"}"""
            : $$"""{"access_token":"{{Largo}}","expires_in":5183944}"""));
        graph.On("v27.0/me/accounts", _ => Ok($$"""{"data":[{"id":"10","name":"Clinica Uno","access_token":"{{DePagina}}","tasks":["ADVERTISE","CREATE_CONTENT"]}]}"""));
        graph.On("v27.0/me/adaccounts", _ => Ok("""{"data":[{"id":"act_123","name":"Clinica Ads","currency":"COP","account_status":1,"funding_source":"9"}]}"""));
        graph.On("v27.0/debug_token", _ => Ok("""{"data":{"is_valid":true,"expires_at":0,"scopes":["ads_management","ads_read","pages_manage_ads"]}}"""));

        await using var ctx = _fixture.CreateContext(t);
        var conn = new MetaConnectionService(ctx, new TestTenantContext(t, ana.PlatformUserId), new ReversibleProtector(), graph, app, new NoFiles(),
            cache, new NoAudit(), new FixedClock(Ahora));
        var url = await conn.UrlAutorizacionAsync("https://app.test/marketing/meta/callback", "st4te", incluirAnuncios: true);
        Assert.Contains("ads_management", Uri.UnescapeDataString(url));
        var res = await conn.CompletarOAuthAsync("code-xyz", "https://app.test/marketing/meta/callback");
        Assert.True(res.Ok, res.Error);
        var cuentas = await conn.CuentasCandidatasAsync(res.Nonce!);
        Assert.Equal("act_123", Assert.Single(cuentas).AdAccountId);

        var r = await conn.GuardarCandidatasAsync(res.Nonce!, Array.Empty<string>(), ["act_123"]);
        Assert.True(r.Ok, r.Error);
        var cuenta = await ctx.MarketingAdAccounts.SingleAsync();
        Assert.Equal(MetaConnectionMode.OAuth, cuenta.Mode);
        Assert.Equal(Largo, new ReversibleProtector().Unprotect(cuenta.AccessTokenEncrypted!));
        Assert.Contains("ads_management", cuenta.Scopes);
        Assert.Empty(await ctx.MarketingMetaConnections.ToListAsync());
    }

    [Fact]
    public async Task Promocion_EnPausaPorPasos_Aprobar_YTopeDelMes()
    {
        var t = await SeedTenantAsync("Ads Flujo");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Owner);
        var pubId = await SeedPublicacionAsync(t);

        var graph = new FakeGraph();
        graph.On(V("act_555"), _ => Ok(CuentaJson));
        graph.On(V("act_555/campaigns"), _ => Ok("""{"id":"c1"}"""));
        var fallarConjunto = true;
        graph.On(V("act_555/adsets"), _ =>
        {
            if (fallarConjunto) { fallarConjunto = false; return new MetaResult(false, 400, null, 80004, null, "demasiadas llamadas"); }
            return Ok("""{"id":"s1"}""");
        });
        graph.On(V("act_555/adcreatives"), _ => Ok("""{"id":"cr1"}"""));
        graph.On(V("act_555/ads"), _ => Ok("""{"id":"a1"}"""));
        graph.On(V("a1"), req => req.Method == "GET" ? Ok("""{"effective_status":"ACTIVE"}""") : Ok("""{"success":true}"""));
        graph.On(V("s1"), _ => Ok("""{"success":true}"""));
        graph.On(V("c1"), _ => Ok("""{"success":true}"""));
        graph.On(V("c1/insights"), _ => Ok("""{"data":[{"spend":"120000","impressions":"9000","reach":"7000","clicks":"80"}]}"""));

        Guid cuentaId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.True((await svc.ConectarCuentaManualAsync(new ConectarCuentaAdsManualRequest("act_555", AdsToken, null, null))).Ok);
            var c = Assert.Single(await svc.ListarCuentasAsync());
            cuentaId = c.Id;
            // Sin topes no se promociona (decision del usuario 2026-12-27).
            var sinTopes = await svc.SimularAsync(new PromocionarRequest(pubId, c.Id, MarketingAdObjective.Alcance, MarketingAdBudgetType.Diario,
                20000m, Ahora.AddHours(1), Ahora.AddDays(8), MetaAdsPublico.Colombia));
            Assert.False(sinTopes.Ok);
            Assert.Equal(MetaAdsRules.SinTopes, sinTopes.Error);
            Assert.True((await svc.GuardarTopesAsync(new GuardarTopesAdsRequest(c.Id, c.Version, 50000m, 100000m, c.MetaConnectionId))).Ok);
            Assert.Contains(await svc.PromocionablesAsync(), p => p.PublicationId == pubId);
        }

        var pedido = new PromocionarRequest(pubId, cuentaId, MarketingAdObjective.Alcance, MarketingAdBudgetType.Diario, 20000m,
            Ahora.AddHours(1), Ahora.AddDays(8), MetaAdsPublico.Colombia);

        // Simular no llama a Meta para crear nada.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var sim = await Ads(ctx, t, ana, graph, Ahora).SimularAsync(pedido);
            Assert.True(sim.Ok, sim.Error);
            Assert.Equal(4, sim.Llamadas.Count);
            Assert.DoesNotContain(graph.Requests, r => r.Method == "POST");
            // Por encima del tope por dia: no se crea.
            Assert.False((await Ads(ctx, t, ana, graph, Ahora).CrearAsync(pedido with { Presupuesto = 60000m })).Ok);
        }

        // Crear: la campana sale, el conjunto falla (transitorio) -> queda sin terminar con el id de la campana.
        Guid campId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var r = await Ads(ctx, t, ana, graph, Ahora).CrearAsync(pedido);
            Assert.False(r.Ok);
            var camp = await ctx.MarketingAdCampaigns.SingleAsync();
            campId = camp.Id;
            Assert.Equal(MarketingAdCampaignStatus.Borrador, camp.Estado);
            Assert.Equal("c1", camp.ExternalCampaignId);
            Assert.Null(camp.ExternalAdSetId);
        }

        // Reintento: sigue desde el conjunto, no repite la campana; todo queda en pausa y por aprobar.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var r = await Ads(ctx, t, ana, graph, Ahora).ReintentarCreacionAsync(campId);
            Assert.True(r.Ok, r.Error);
            var camp = await ctx.MarketingAdCampaigns.SingleAsync();
            Assert.Equal(MarketingAdCampaignStatus.PendienteAprobacion, camp.Estado);
            Assert.Equal(("c1", "s1", "cr1", "a1"), (camp.ExternalCampaignId, camp.ExternalAdSetId, camp.ExternalCreativeId, camp.ExternalAdId));
        }
        Assert.Single(graph.Requests, r => r.Path == V("act_555/campaigns"));
        foreach (var p in new[] { "act_555/campaigns", "act_555/adsets", "act_555/ads" })
        {
            Assert.All(graph.Requests.Where(r => r.Path == V(p)), r => Assert.Equal("PAUSED", r.Fields!["status"]));
        }
        var adset = graph.Requests.Last(r => r.Path == V("act_555/adsets"));
        Assert.Equal("20000", adset.Fields!["daily_budget"]);
        Assert.Equal(AdsToken, adset.Creds!.AccessToken);

        // Aprobar: version vieja no; con la vigente activa anuncio -> conjunto -> campana y trae cifras.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            var dto = Assert.Single(await svc.ListarAsync());
            Assert.False((await svc.AprobarYActivarAsync(campId, dto.Version - 1)).Ok);
            var r = await svc.AprobarYActivarAsync(campId, dto.Version);
            Assert.True(r.Ok, r.Error);
        }
        var activaciones = graph.Requests.Where(r => r.Method == "POST" && r.Fields!.TryGetValue("status", out var s) && s == "ACTIVE")
            .Select(r => r.Path).ToList();
        Assert.Equal(new[] { V("a1"), V("s1"), V("c1") }, activaciones);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var camp = await ctx.MarketingAdCampaigns.SingleAsync();
            Assert.Equal(MarketingAdCampaignStatus.Activa, camp.Estado);
            Assert.Equal("ACTIVE", camp.EstadoMeta);
            Assert.Equal("ana", camp.AprobadaPorNombre);
            var st = await ctx.MarketingAdStats.SingleAsync();
            Assert.Equal(120000m, st.Gasto);
            Assert.Equal(120000m, st.GastoMes);
            Assert.Equal(7000, st.Resultados);
        }

        // Sincronizacion del worker 31 min despues: el gasto del mes (120.000) pasa el tope (100.000).
        var luego = Ahora.AddMinutes(31);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, luego);
            Assert.Contains(t, await svc.FindTenantsWithDueAsync(luego));
            Assert.Equal(1, await svc.SyncDueForTenantAsync(luego));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var cuenta = await ctx.MarketingAdAccounts.SingleAsync();
            Assert.NotNull(cuenta.PausedAtUtc);
            Assert.Contains("tope del mes", cuenta.PausedReason);
            Assert.Equal(MarketingAdCampaignStatus.Pausada, (await ctx.MarketingAdCampaigns.SingleAsync()).Estado);
            Assert.Contains(await ctx.Notifications.ToListAsync(), n => n.Title.Contains("Publicidad pausada"));
            // Con la cuenta pausada no se reanuda ni se crea nada.
            var svc = Ads(ctx, t, ana, graph, luego);
            Assert.False((await svc.ReanudarAsync(campId)).Ok);
            Assert.False((await svc.CrearAsync(pedido with { InicioUtc = luego.AddHours(1) })).Ok);
        }
        Assert.Equal("PAUSED", graph.Requests.Last(r => r.Path == V("c1") && r.Method == "POST").Fields!["status"]);

        // Finalizar: pausa y archiva (nunca borra).
        await using (var ctx = _fixture.CreateContext(t))
        {
            var r = await Ads(ctx, t, ana, graph, luego).FinalizarAsync(campId);
            Assert.True(r.Ok, r.Error);
            var camp = await ctx.MarketingAdCampaigns.SingleAsync();
            Assert.Equal(MarketingAdCampaignStatus.Finalizada, camp.Estado);
            Assert.Equal("ARCHIVED", camp.EstadoMeta);
        }
    }

    [Fact]
    public async Task Reconectar_SoloQuitaLaPausaSiFueElAcceso()
    {
        var t = await SeedTenantAsync("Ads reconectar");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Advisor);
        var graph = new FakeGraph();
        graph.On(V("act_555"), _ => Ok(CuentaJson));
        var conectar = new ConectarCuentaAdsManualRequest("act_555", AdsToken, null, null);

        Guid id;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.True((await svc.ConectarCuentaManualAsync(conectar)).Ok);
            id = Assert.Single(await svc.ListarCuentasAsync()).Id;
            Assert.True((await svc.PausarCuentaAsync(id, null)).Ok);
            // Pausa a mano: reconectar (solo pide Editar) no la quita; reanudar pide el permiso de aprobar.
            Assert.True((await svc.ConectarCuentaManualAsync(conectar)).Ok);
            Assert.True(Assert.Single(await svc.ListarCuentasAsync()).Pausada);
        }

        await using (var ctx = _fixture.CreateContext(t))
        {
            var e = await ctx.MarketingAdAccounts.SingleAsync(x => x.Id == id);
            e.PausedReason = "Pausada automaticamente el 2026-12-27 10:00. " + MetaAdsRules.MarcaPausaAcceso + "token vencido";
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.True((await svc.ConectarCuentaManualAsync(conectar)).Ok);
            Assert.False(Assert.Single(await svc.ListarCuentasAsync()).Pausada);
        }
    }

    [Fact]
    public async Task GastoDelMes_NoArrastraElMesAnterior()
    {
        var t = await SeedTenantAsync("Ads Mes");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Owner);
        // Ultima lectura: 31 de diciembre 22:00 en Bogota (ya es enero en UTC).
        var (cuentaId, _) = await SeedPromocionAsync(t, MarketingAdCampaignStatus.Finalizada, gastoMes: 120000m,
            leidaUtc: new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero));

        await using var ctx = _fixture.CreateContext(t);
        var graph = new FakeGraph();
        var diciembre = await Ads(ctx, t, ana, graph, new DateTimeOffset(2027, 1, 1, 4, 0, 0, TimeSpan.Zero)).ListarCuentasAsync();
        Assert.Equal(120000m, diciembre.Single(c => c.Id == cuentaId).GastoMes);
        var enero = await Ads(ctx, t, ana, graph, new DateTimeOffset(2027, 1, 5, 15, 0, 0, TimeSpan.Zero)).ListarCuentasAsync();
        Assert.Equal(0m, enero.Single(c => c.Id == cuentaId).GastoMes);
    }

    [Fact]
    public async Task CuentaPausada_ElTopeDelMesSigueFrenandoLoActivo()
    {
        var t = await SeedTenantAsync("Ads Pausada");
        await SeedUserAsync(t, "ana", TenantRole.Owner);
        var (cuentaId, campId) = await SeedPromocionAsync(t, MarketingAdCampaignStatus.Activa, gastoMes: 10000m, leidaUtc: Ahora.AddHours(-1), pausada: true);
        var graph = new FakeGraph();
        graph.On(V("a1"), _ => Ok("""{"effective_status":"ACTIVE"}"""));
        graph.On(V("c1"), _ => Ok("""{"success":true}"""));
        var gasto = "50000";
        graph.On(V("c1/insights"), _ => Ok($$"""{"data":[{"spend":"{{gasto}}","impressions":"9000","reach":"7000","clicks":"80"}]}"""));

        // Sin pasar el tope, la promocion sigue: pausar la cuenta no toca lo que ya corre.
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.Equal(1, await AdsWorker(ctx, t, graph, Ahora).SyncDueForTenantAsync(Ahora));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.Equal(MarketingAdCampaignStatus.Activa, (await ctx.MarketingAdCampaigns.SingleAsync(x => x.Id == campId)).Estado);
        }

        gasto = "120000";
        var luego = Ahora.AddMinutes(31);
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.Equal(1, await AdsWorker(ctx, t, graph, luego).SyncDueForTenantAsync(luego));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.Equal(MarketingAdCampaignStatus.Pausada, (await ctx.MarketingAdCampaigns.SingleAsync(x => x.Id == campId)).Estado);
            Assert.Equal("Pausada a mano.", (await ctx.MarketingAdAccounts.SingleAsync(x => x.Id == cuentaId)).PausedReason);
            Assert.Contains(await ctx.Notifications.ToListAsync(), n => n.Title.Contains("Tope de publicidad"));
        }
        Assert.Equal("PAUSED", Assert.Single(graph.Requests, r => r.Method == "POST").Fields!["status"]);
    }

    [Fact]
    public async Task ActivacionSinRespuesta_VuelveAPausarYNoSeDescartaSinConfirmar()
    {
        var t = await SeedTenantAsync("Ads Corte");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Owner);
        var (_, campId) = await SeedPromocionAsync(t, MarketingAdCampaignStatus.PendienteAprobacion, gastoMes: 0m, leidaUtc: null);
        var graph = new FakeGraph();
        graph.On(V("a1"), _ => Ok("""{"success":true}"""));
        graph.On(V("s1"), _ => Ok("""{"success":true}"""));
        // La activacion y el archivado de la campana se quedan sin respuesta (red); la pausa si responde.
        graph.On(V("c1"), r => r.Fields!["status"] == "PAUSED" ? Ok("""{"success":true}""") : new MetaResult(false, 0, null, null, null, "sin respuesta"));

        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            var version = (await ctx.MarketingAdCampaigns.AsNoTracking().SingleAsync(x => x.Id == campId)).Version;
            Assert.False((await svc.AprobarYActivarAsync(campId, version)).Ok);
        }
        Assert.Equal(new[] { "ACTIVE", "PAUSED" }, graph.Requests.Where(r => r.Path == V("c1")).Select(r => r.Fields!["status"]));
        await using (var ctx = _fixture.CreateContext(t))
        {
            Assert.False((await Ads(ctx, t, ana, graph, Ahora).DescartarAsync(campId)).Ok);
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var camp = await ctx.MarketingAdCampaigns.SingleAsync(x => x.Id == campId);
            Assert.Equal(MarketingAdCampaignStatus.PendienteAprobacion, camp.Estado);
        }
    }

    // ================================================================== ADR-0273: publico por perfil

    [Fact]
    public async Task PublicosGuardados_ConPerfiles_AisladosPorTenant_YSugerenciaConIa()
    {
        var tA = await SeedTenantAsync("Publico A");
        var tB = await SeedTenantAsync("Publico B");
        var ana = await SeedUserAsync(tA, "ana", TenantRole.Advisor);
        var beto = await SeedUserAsync(tB, "beto", TenantRole.Advisor);
        Guid cuentaId;
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var cuenta = new MarketingAdAccount
            {
                TenantId = tA,
                AdAccountId = "act_555",
                Nombre = "BITCODE Ads",
                Moneda = "USD",
                TieneMedioPago = true,
                Mode = MetaConnectionMode.Manual,
                AccessTokenEncrypted = new ReversibleProtector().Protect(AdsToken),
                TopeDiarioMax = 5m,
                TopeMensual = 30m
            };
            ctx.MarketingAdAccounts.Add(cuenta);
            ctx.AiAgents.Add(new AiAgent { TenantId = tA, Name = "Asistente", Provider = AiProvider.DeepSeek, IsActive = true });
            await ctx.SaveChangesAsync();
            cuentaId = cuenta.Id;
        }
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            if (!await ctx.AiProviderConfigs.AnyAsync(c => c.Provider == AiProvider.DeepSeek))
            {
                ctx.AiProviderConfigs.Add(new AiProviderConfig { Provider = AiProvider.DeepSeek, ApiKeyEncrypted = "key-de-prueba", IsEnabled = true, Model = "deepseek-chat" });
                await ctx.SaveChangesAsync();
            }
        }

        // Busquedas de Meta: intereses, cargos e industrias (la lista de industrias llega entera y se filtra).
        var graph = new FakeGraph();
        graph.On(V("search"), req => req.Fields!["type"] switch
        {
            "adinterest" => Ok("""{"data":[{"id":"6003107902433","name":"Clinica","audience_size_upper_bound":1200000}]}"""),
            "adworkposition" => Ok("""{"data":[{"id":"105763692790962","name":"Gerente general"}]}"""),
            "adTargetingCategory" => Ok("""{"data":[{"id":"6008888980183","name":"Servicios de salud y medicos"},{"id":"6012903126783","name":"Tecnologia"}]}"""),
            _ => new MetaResult(false, 400, null, 100, null, "tipo no simulado")
        });
        var ia = new IaPublico("""{"industrias":["salud"],"cargos":["gerente"],"intereses":["clinica"],"edad_min":30,"edad_max":60,"explicacion":"Directivos de clinicas."}""");

        Guid publicoId;
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var ads = Ads(ctx, tA, ana, graph, Ahora);
            var todos = (await ads.BuscarPerfilesAsync(cuentaId, "salud", null)).Perfiles;
            Assert.Contains(todos, x => x.Tipo == MetaAdsPerfilTipo.Industria && x.Id == "6008888980183");
            Assert.DoesNotContain(todos, x => x.Nombre == "Tecnologia");

            // Si Meta falla en todas las busquedas se explica el motivo, no se confunde con "sin resultados".
            var caida = await Ads(ctx, tA, ana, new FakeGraph(), Ahora).BuscarPerfilesAsync(cuentaId, "salud", null);
            Assert.Empty(caida.Perfiles);
            Assert.False(string.IsNullOrWhiteSpace(caida.Error));

            var aud = Audiencias(ctx, tA, ana, ads, ia);
            var sug = await aud.SugerirAsync(cuentaId, "Duenos y gerentes de clinicas en Colombia");
            Assert.True(sug.Ok, sug.Error);
            Assert.Equal(3, sug.Perfiles.Count);
            Assert.Equal(30, sug.EdadMin);
            Assert.Equal("Directivos de clinicas.", sug.Explicacion);
            Assert.Contains("CLIENTE IDEAL", ia.Recibido);
            // La IA recibe la lista real de industrias de Meta para elegir por nombre exacto.
            Assert.Contains("1. Servicios de salud y medicos", ia.Sistemas[0]);
            // Si el filtro no se entiende (aqui la IA repite la sugerencia) quedan los primeros de cada busqueda.
            Assert.Equal(2, ia.Recibidos.Count);
            Assert.Contains("PERFILES DE META", ia.Recibidos[1]);
            Assert.False((await aud.SugerirAsync(cuentaId, "corto")).Ok);

            // Con filtro valido solo queda lo que la IA deja (candidatos: 1 industria, 2 cargo, 3 interes).
            var iaFiltro = new IaPublico(
                """{"industrias":[1,99],"cargos":["gerente"],"intereses":["clinica"],"edad_min":30,"edad_max":60}""",
                """{"quedan":[2]}""");
            var filtrada = await Audiencias(ctx, tA, ana, ads, iaFiltro).SugerirAsync(cuentaId, "Duenos y gerentes de clinicas en Colombia");
            Assert.True(filtrada.Ok, filtrada.Error);
            var solo = Assert.Single(filtrada.Perfiles);
            Assert.Equal("Gerente general", solo.Nombre);
            Assert.Contains("1. Industria: Servicios de salud y medicos", iaFiltro.Recibidos[1]);

            var publico = new MetaAdsPublico(["CO"], [], sug.EdadMin!.Value, sug.EdadMax!.Value, 0, sug.Perfiles.Select(x => x.AlPublico()).ToList());
            var r = await aud.GuardarAsync(new GuardarPublicoAdsRequest(null, 0, "Duenos de clinicas", "Duenos y gerentes de clinicas", publico));
            Assert.True(r.Ok, r.Error);
            publicoId = r.Id!.Value;
            Assert.False((await aud.GuardarAsync(new GuardarPublicoAdsRequest(null, 0, "DUENOS de clinicas", null, publico))).Ok);
            Assert.False((await aud.GuardarAsync(new GuardarPublicoAdsRequest(null, 0, "Malo", null, publico with { EdadMin = 70 }))).Ok);

            var g = Assert.Single(await aud.ListarAsync());
            Assert.Equal(3, g.Publico.PerfilesOVacio.Count);
            Assert.Contains("al menos uno", g.PublicoTexto);

            // Actualizar con la version vieja falla; con la vigente pasa.
            var cambio = new GuardarPublicoAdsRequest(publicoId, g.Version, "Duenos de clinicas", null, publico with { EdadMax = 55 });
            Assert.True((await aud.GuardarAsync(cambio)).Ok);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var aud = Audiencias(ctx, tA, ana, Ads(ctx, tA, ana, graph, Ahora), ia);
            var g = Assert.Single(await aud.ListarAsync());
            Assert.Equal(55, g.Publico.EdadMax);
            Assert.False((await aud.GuardarAsync(new GuardarPublicoAdsRequest(publicoId, g.Version - 1, "Duenos de clinicas", null, g.Publico))).Ok);
        }

        // Otro tenant: no lo ve, no lo cambia ni lo borra; tampoco busca con la cuenta ajena.
        await using (var ctx = _fixture.CreateContext(tB))
        {
            var ads = Ads(ctx, tB, beto, graph, Ahora);
            var aud = Audiencias(ctx, tB, beto, ads, ia);
            Assert.Empty(await aud.ListarAsync());
            Assert.False((await aud.EliminarAsync(publicoId)).Ok);
            Assert.Empty((await ads.BuscarPerfilesAsync(cuentaId, "salud", null)).Perfiles);
        }
        await using (var ctx = _fixture.CreateContext(tA))
        {
            var aud = Audiencias(ctx, tA, ana, Ads(ctx, tA, ana, graph, Ahora), ia);
            Assert.True((await aud.EliminarAsync(publicoId)).Ok);
            Assert.Empty(await aud.ListarAsync());
            Assert.True(await ctx.MarketingAdAudiences.IgnoreQueryFilters().AnyAsync(x => x.Id == publicoId && x.IsDeleted));
        }
    }

    // ================================================================== helpers

    private static MetaAdsAudienceService Audiencias(EcorexDbContext ctx, Guid tenantId, Usuario user, IMetaAdsService ads, Ecorex.Application.Tenancy.IAiProviderClient ia)
    {
        var tenant = new TestTenantContext(tenantId, user.PlatformUserId);
        return new MetaAdsAudienceService(ctx, tenant, ads, new PlainSecrets(), ia, new Ecorex.Application.Tenancy.AiUsageService(ctx, tenant),
            new NoAudit(), new FixedClock(Ahora));
    }

    private static MetaAdsService Ads(EcorexDbContext ctx, Guid tenantId, Usuario user, FakeGraph graph, DateTimeOffset ahora)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), new ReversibleProtector(), graph, new FakeApp(null), new NoAudit(), new FixedClock(ahora));

    /// <summary>Como el worker: con empresa y sin usuario.</summary>
    private static MetaAdsService AdsWorker(EcorexDbContext ctx, Guid tenantId, FakeGraph graph, DateTimeOffset ahora)
        => new(ctx, new TestTenantContext(tenantId), new ReversibleProtector(), graph, new FakeApp(null), new NoAudit(), new FixedClock(ahora));

    /// <summary>Cuenta act_555 con tope del mes de 100.000 y una promocion completa en Meta (c1/s1/cr1/a1).</summary>
    private async Task<(Guid CuentaId, Guid CampId)> SeedPromocionAsync(Guid tenantId, MarketingAdCampaignStatus estado, decimal gastoMes,
        DateTimeOffset? leidaUtc, bool pausada = false)
    {
        var pubId = await SeedPublicacionAsync(tenantId);
        await using var ctx = _fixture.CreateContext(tenantId);
        var cuenta = new MarketingAdAccount
        {
            TenantId = tenantId,
            AdAccountId = "act_555",
            Nombre = "Cuenta de prueba",
            Moneda = "COP",
            EstadoCuenta = 1,
            TieneMedioPago = true,
            Mode = MetaConnectionMode.Manual,
            AccessTokenEncrypted = new ReversibleProtector().Protect(AdsToken),
            TopeDiarioMax = 50000m,
            TopeMensual = 100000m,
            PausedAtUtc = pausada ? Ahora.AddHours(-2) : null,
            PausedReason = pausada ? "Pausada a mano." : null
        };
        ctx.MarketingAdAccounts.Add(cuenta);
        var camp = new MarketingAdCampaign
        {
            TenantId = tenantId,
            PublicationId = pubId,
            AdAccountRefId = cuenta.Id,
            Nombre = "Promocion de prueba",
            Objetivo = MarketingAdObjective.Alcance,
            PresupuestoTipo = MarketingAdBudgetType.Diario,
            Presupuesto = 20000m,
            Moneda = "COP",
            InicioUtc = Ahora.AddDays(-2),
            FinUtc = Ahora.AddDays(20),
            Publico = MetaAdsRules.PublicoAJson(MetaAdsPublico.Colombia),
            Estado = estado,
            ExternalCampaignId = "c1",
            ExternalAdSetId = "s1",
            ExternalCreativeId = "cr1",
            ExternalAdId = "a1"
        };
        ctx.MarketingAdCampaigns.Add(camp);
        if (leidaUtc is not null)
        {
            ctx.MarketingAdStats.Add(new MarketingAdStats
            {
                TenantId = tenantId,
                AdCampaignId = camp.Id,
                Gasto = gastoMes,
                GastoMes = gastoMes,
                ActualizadoAtUtc = leidaUtc,
                IntentoAtUtc = leidaUtc.Value
            });
        }
        await ctx.SaveChangesAsync();
        return (cuenta.Id, camp.Id);
    }

    /// <summary>
    /// ADR-0276: "Mensajes por WhatsApp" toma el numero de una linea de LA MISMA empresa (la de otra no existe para
    /// esta), lo manda en el conjunto y el boton en el creativo; el mensaje que llega desde el anuncio marca el hilo
    /// una sola vez y la tarjeta cuenta las conversaciones de ese anuncio.
    /// </summary>
    [Fact]
    public async Task MensajesWhatsApp_LineaDelTenant_OrigenUnaVez_YConteo()
    {
        var t = await SeedTenantAsync("Ads WhatsApp");
        var otro = await SeedTenantAsync("Ads WhatsApp otro");
        var ana = await SeedUserAsync(t, "ana", TenantRole.Owner);
        var pubId = await SeedPublicacionAsync(t);
        Guid lineaId, lineaAjena;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var l = new WhatsAppLine { TenantId = t, InstanceName = "ventas", PhoneNumber = "+57 315 550 0493", Status = WhatsAppLineStatus.Connected };
            ctx.WhatsAppLines.Add(l);
            ctx.WhatsAppLines.Add(new WhatsAppLine { TenantId = t, InstanceName = "sin numero", Status = WhatsAppLineStatus.Connected });
            await ctx.SaveChangesAsync();
            lineaId = l.Id;
        }
        await using (var ctx = _fixture.CreateContext(otro))
        {
            var l = new WhatsAppLine { TenantId = otro, InstanceName = "ajena", PhoneNumber = "573000000001", Status = WhatsAppLineStatus.Connected };
            ctx.WhatsAppLines.Add(l);
            await ctx.SaveChangesAsync();
            lineaAjena = l.Id;
        }

        var graph = new FakeGraph();
        graph.On(V("act_555"), _ => Ok(CuentaJson));
        graph.On(V("act_555/campaigns"), _ => Ok("""{"id":"c1"}"""));
        graph.On(V("act_555/adsets"), _ => Ok("""{"id":"s1"}"""));
        graph.On(V("act_555/adcreatives"), _ => Ok("""{"id":"cr1"}"""));
        graph.On(V("act_555/ads"), _ => Ok("""{"id":"a-wa-1"}"""));

        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.True((await svc.ConectarCuentaManualAsync(new ConectarCuentaAdsManualRequest("act_555", AdsToken, null, null))).Ok);
            var c = Assert.Single(await svc.ListarCuentasAsync());
            Assert.True((await svc.GuardarTopesAsync(new GuardarTopesAdsRequest(c.Id, c.Version, 50000m, 100000m, c.MetaConnectionId))).Ok);
            // Solo la linea de esta empresa con numero.
            var lineas = await svc.LineasWhatsAppAsync();
            Assert.Equal(("573155500493", true), (Assert.Single(lineas).Numero, lineas[0].CuentaConversaciones));

            var pedido = new PromocionarRequest(pubId, c.Id, MarketingAdObjective.MensajesWhatsApp, MarketingAdBudgetType.Diario, 20000m,
                Ahora.AddHours(1), Ahora.AddDays(8), MetaAdsPublico.Colombia, lineaAjena, "Hola");
            Assert.False((await svc.SimularAsync(pedido)).Ok);
            Assert.False((await svc.SimularAsync(pedido with { WhatsAppLineId = null })).Ok);

            var r = await svc.CrearAsync(pedido with { WhatsAppLineId = lineaId });
            Assert.True(r.Ok, r.Error);
            var camp = await ctx.MarketingAdCampaigns.SingleAsync();
            Assert.Equal(("573155500493", "Hola", (Guid?)lineaId), (camp.WhatsAppNumero, camp.MensajeBienvenida, camp.WhatsAppLineId));
        }
        var set = graph.Requests.Single(x => x.Path == V("act_555/adsets"));
        Assert.Equal("WHATSAPP", set.Fields!["destination_type"]);
        Assert.Contains("573155500493", set.Fields["promoted_object"]);
        Assert.Contains("WHATSAPP_MESSAGE", graph.Requests.Single(x => x.Path == V("act_555/adcreatives")).Fields!["call_to_action"]);

        // Llegan mensajes: el primero desde el anuncio marca el hilo; uno posterior desde otro anuncio no lo pisa.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var ingest = new ChatIngestService(ctx, null!, new NoOpBroadcaster(), new NoOpAgentReplyQueue(), new FixedClock(Ahora));
            await ingest.IngestTrustedAsync(t, new IngestMessageRequest("573001112233", "Cliente", "M1", "Hola, vi el anuncio",
                WhatsAppLineId: lineaId, AdSourceId: "a-wa-1", AdTitle: "AXON"));
            await ingest.IngestTrustedAsync(t, new IngestMessageRequest("573001112233", "Cliente", "M2", "otro",
                WhatsAppLineId: lineaId, AdSourceId: "otro-anuncio", AdTitle: "Otro"));
            await ingest.IngestTrustedAsync(t, new IngestMessageRequest("573004445566", "Sin anuncio", "M3", "hola", WhatsAppLineId: lineaId));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var conv = await ctx.Conversations.SingleAsync(x => x.ContactPhone == "573001112233");
            Assert.Equal(("a-wa-1", "AXON"), (conv.OrigenAnuncioId, conv.OrigenAnuncioTitulo));
            Assert.Null((await ctx.Conversations.SingleAsync(x => x.ContactPhone == "573004445566")).OrigenAnuncioId);
            var dto = Assert.Single(await Ads(ctx, t, ana, graph, Ahora).ListarAsync());
            Assert.Equal((1, true), (dto.ConversacionesEcorex, dto.CuentaConversaciones));
            Assert.Equal("573155500493", dto.WhatsAppNumero);
        }
        // YCloud tambien informa el anuncio (referral): cuenta, y un cliente nuevo por esa linea suma al conteo.
        await using (var ctx = _fixture.CreateContext(t))
        {
            (await ctx.WhatsAppLines.SingleAsync(x => x.Id == lineaId)).Provider = WhatsAppProvider.YCloud;
            await ctx.SaveChangesAsync();
            var ingest = new ChatIngestService(ctx, null!, new NoOpBroadcaster(), new NoOpAgentReplyQueue(), new FixedClock(Ahora));
            await ingest.IngestTrustedAsync(t, new IngestMessageRequest("573007778899", "Cliente YCloud", "M4", "Hola",
                WhatsAppLineId: lineaId, AdSourceId: "a-wa-1", AdTitle: "AXON"));
        }
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.True(Assert.Single(await svc.LineasWhatsAppAsync()).CuentaConversaciones);
            var dto = Assert.Single(await svc.ListarAsync());
            Assert.Equal((2, true), (dto.ConversacionesEcorex, dto.CuentaConversaciones));
        }
        // Gupshup aun no informa el anuncio: se avisa en vez de mostrar 0.
        await using (var ctx = _fixture.CreateContext(t))
        {
            (await ctx.WhatsAppLines.SingleAsync(x => x.Id == lineaId)).Provider = WhatsAppProvider.Gupshup;
            await ctx.SaveChangesAsync();
            var svc = Ads(ctx, t, ana, graph, Ahora);
            Assert.False(Assert.Single(await svc.LineasWhatsAppAsync()).CuentaConversaciones);
            Assert.False(Assert.Single(await svc.ListarAsync()).CuentaConversaciones);
        }
        // La otra empresa no ve nada de esto.
        await using (var ctx = _fixture.CreateContext(otro))
        {
            Assert.Empty(await ctx.Conversations.ToListAsync());
            Assert.Empty(await ctx.MarketingAdCampaigns.ToListAsync());
        }
    }

    private sealed class NoOpBroadcaster : IChatBroadcaster
    {
        public Task MessageAddedAsync(Guid tenantId, Guid conversationId, MessageDto message, CancellationToken cancellationToken = default) => Task.CompletedTask;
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
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@ads.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = rol, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedPublicacionAsync(Guid tenantId)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var conn = new MarketingMetaConnection
        {
            TenantId = tenantId,
            PageId = "111",
            PageName = "Posso Digital",
            Mode = MetaConnectionMode.Manual,
            AccessTokenEncrypted = "enc:x"
        };
        ctx.MarketingMetaConnections.Add(conn);
        var post = new MarketingPost { TenantId = tenantId, Titulo = "Lanzamiento", Texto = "Conoce lo nuevo", Status = MarketingPostStatus.Publicado };
        ctx.MarketingPosts.Add(post);
        var pub = new MarketingPublication
        {
            TenantId = tenantId,
            PostId = post.Id,
            Channel = MarketingChannel.Facebook,
            MetaConnectionId = conn.Id,
            Formato = MarketingPublicationFormat.Feed,
            Status = MarketingPublicationStatus.Publicada,
            ScheduledAtUtc = Ahora.AddDays(-1),
            PublicadaAtUtc = Ahora.AddDays(-1),
            ExternalIds = "111_222"
        };
        ctx.MarketingPublications.Add(pub);
        await ctx.SaveChangesAsync();
        return pub.Id;
    }

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    /// <summary>Graph API falsa: respuestas por ruta exacta y registro de cada llamada.</summary>
    private sealed class FakeGraph : IMetaGraphClient
    {
        private readonly Dictionary<string, Func<MetaRequest, MetaResult>> _routes = new(StringComparer.Ordinal);
        public List<MetaRequest> Requests { get; } = new();

        public void On(string path, Func<MetaRequest, MetaResult> handler) => _routes[path] = handler;

        public Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default)
        {
            lock (Requests) { Requests.Add(request); }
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

    /// <summary>IA falsa: devuelve siempre el mismo texto y guarda lo que recibio.</summary>
    /// <summary>IA falsa: responde en orden (la ultima respuesta se repite) y guarda lo que recibio en cada llamada.</summary>
    private sealed class IaPublico(params string[] respuestas) : Ecorex.Application.Tenancy.IAiProviderClient
    {
        public List<string> Recibidos { get; } = [];

        public List<string> Sistemas { get; } = [];

        public string Recibido => Recibidos.Count == 0 ? string.Empty : Recibidos[0];

        public Task<Ecorex.Application.Tenancy.AiChatResult> CompleteAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
            string systemPrompt, IReadOnlyList<Ecorex.Application.Tenancy.AiChatTurn> turns, CancellationToken cancellationToken = default)
        {
            Recibidos.Add(turns[^1].Text);
            Sistemas.Add(systemPrompt);
            var respuesta = respuestas[Math.Min(Recibidos.Count - 1, respuestas.Length - 1)];
            return Task.FromResult(new Ecorex.Application.Tenancy.AiChatResult(true, "```json\n" + respuesta + "\n```", null, 50, 20));
        }

        public Task<Ecorex.Application.Tenancy.AiCompletion> CompleteWithToolsAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
            string systemPrompt, IReadOnlyList<Ecorex.Application.Tenancy.AiToolMessage> messages, IReadOnlyList<Ecorex.Application.Tenancy.AiToolSpec> tools,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Ecorex.Application.Tenancy.AiChatResult> CompleteVisionAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
            string systemPrompt, IReadOnlyList<Ecorex.Application.Tenancy.AiVisionPart> content, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class PlainSecrets : ISecretProtector
    {
        public string Protect(string plaintext) => plaintext;
        public string Unprotect(string ciphertext) => ciphertext;
    }

    private sealed class NoAudit : IAuditWriter
    {
        public void Write(Guid actorUserId, string actionName, string entityName, Guid? entityId,
            object? previousValue, object? newValue, Guid? tenantId = null, string? reason = null,
            AuditActorType actorType = AuditActorType.Human)
        {
        }
    }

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
public sealed class MarketingMetaAdsTests_Postgres : MarketingMetaAdsTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MarketingMetaAdsTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MarketingMetaAdsTests_SqlServer : MarketingMetaAdsTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MarketingMetaAdsTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
