using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0265: reglas puras de la publicidad pagada en Meta: moneda (con y sin centavos), validaciones y topes,
/// armado de las 4 llamadas (todo EN PAUSA), publico, lectura de estado, rechazo y cifras, y errores.
/// </summary>
public sealed class MarketingMetaAdsRulesTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 26, 15, 0, 0, TimeSpan.Zero);

    private static MetaAdsPieza PiezaFb(string? id = "111_222", bool enlace = false)
        => new(MarketingChannel.Facebook, MarketingPublicationFormat.Feed, MarketingPublicationStatus.Publicada, id, "111", "1784", "Hola", enlace);

    // Por defecto la cuenta trae topes amplios: sin topes no se puede promocionar (decision del usuario 2026-12-27).
    private static MetaAdsCuenta Cuenta(string moneda = "COP", int estado = 1, bool pago = true, long? minimo = null, decimal? topeDia = 1_000_000m,
        decimal? topeMes = 100_000_000m, bool pausada = false)
        => new("act_99", moneda, estado, pago, minimo, topeDia, topeMes, pausada);

    private static MetaAdsPedido Pedido(MarketingAdObjective o = MarketingAdObjective.Alcance, MarketingAdBudgetType t = MarketingAdBudgetType.Diario,
        decimal monto = 20000m, DateTimeOffset? inicio = null, DateTimeOffset? fin = null, MetaAdsPublico? publico = null)
    {
        var ini = inicio ?? Ahora.AddHours(1);
        return new MetaAdsPedido(o, t, monto, ini, fin ?? ini.AddDays(7), publico ?? MetaAdsPublico.Colombia);
    }

    [Theory]
    [InlineData("COP", 20000, 20000)]
    [InlineData("CLP", 5000, 5000)]
    [InlineData("USD", 5.5, 550)]
    [InlineData("EUR", 12.349, 1234)]
    public void Moneda_a_unidades_menores_de_Meta(string moneda, double monto, long esperado)
    {
        Assert.Equal(esperado, MetaAdsRules.AMinor((decimal)monto, moneda));
        Assert.Equal(MetaAdsRules.Offset(moneda) == 1 ? (decimal)esperado : esperado / 100m, MetaAdsRules.DeMinor(esperado, moneda));
    }

    [Fact]
    public void Promocion_valida_no_da_error()
        => Assert.Null(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(), Ahora));

    [Fact]
    public void Solo_publicaciones_de_Meta_publicadas_y_no_historias()
    {
        Assert.NotNull(MetaAdsRules.ValidarPieza(PiezaFb() with { Canal = MarketingChannel.TikTok }));
        Assert.NotNull(MetaAdsRules.ValidarPieza(PiezaFb() with { Estado = MarketingPublicationStatus.Programada }));
        Assert.NotNull(MetaAdsRules.ValidarPieza(PiezaFb(id: null)));
        Assert.Contains("historias", MetaAdsRules.ValidarPieza(PiezaFb() with { Formato = MarketingPublicationFormat.Historia }));
        Assert.NotNull(MetaAdsRules.ValidarPieza(PiezaFb() with { Canal = MarketingChannel.Instagram, IgUserId = null }));
        Assert.Null(MetaAdsRules.ValidarPieza(PiezaFb() with { Canal = MarketingChannel.Instagram, Formato = MarketingPublicationFormat.Reel }));
    }

    [Fact]
    public void Cuenta_pausada_o_deshabilitada_bloquea_y_sin_medio_de_pago_solo_avisa()
    {
        Assert.Contains("pausada", MetaAdsRules.Validar(PiezaFb(), Cuenta(pausada: true), Pedido(), Ahora));
        Assert.Contains("deshabilitada", MetaAdsRules.Validar(PiezaFb(), Cuenta(estado: 2), Pedido(), Ahora));
        Assert.Null(MetaAdsRules.Validar(PiezaFb(), Cuenta(pago: false), Pedido(), Ahora));
        Assert.NotNull(MetaAdsRules.AvisoCuenta(Cuenta(pago: false)));
        Assert.Null(MetaAdsRules.AvisoCuenta(Cuenta()));
    }

    [Fact]
    public void Reconectar_solo_quita_la_pausa_por_acceso()
    {
        Assert.True(MetaAdsRules.EsErrorDeAcceso(190));
        Assert.True(MetaAdsRules.EsErrorDeAcceso(270));
        Assert.False(MetaAdsRules.EsErrorDeAcceso(17));
        Assert.False(MetaAdsRules.EsErrorDeAcceso(null));
        Assert.True(MetaAdsRules.ReconectarQuitaPausa("Pausada automaticamente el 2026-12-27 10:00. " + MetaAdsRules.MarcaPausaAcceso + "x"));
        Assert.False(MetaAdsRules.ReconectarQuitaPausa("Pausada a mano por Ana."));
        Assert.False(MetaAdsRules.ReconectarQuitaPausa("Pausada automaticamente el 2026-12-27 10:00. Se alcanzo el tope del mes."));
        Assert.False(MetaAdsRules.ReconectarQuitaPausa(null));
    }

    [Fact]
    public void Sin_los_dos_topes_no_se_promociona()
    {
        Assert.Equal(MetaAdsRules.SinTopes, MetaAdsRules.Validar(PiezaFb(), Cuenta(topeDia: null), Pedido(), Ahora));
        Assert.Equal(MetaAdsRules.SinTopes, MetaAdsRules.Validar(PiezaFb(), Cuenta(topeMes: null), Pedido(), Ahora));
        Assert.Equal(MetaAdsRules.SinTopes, MetaAdsRules.ValidarCuenta(Cuenta(topeDia: null, topeMes: null)));
        Assert.Null(MetaAdsRules.ValidarCuenta(Cuenta()));
    }

    [Fact]
    public void Fechas_presupuesto_y_objetivo()
    {
        // Trafico necesita enlace.
        Assert.Contains("enlace", MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(MarketingAdObjective.Trafico), Ahora));
        Assert.Null(MetaAdsRules.Validar(PiezaFb(enlace: true), Cuenta(), Pedido(MarketingAdObjective.Trafico), Ahora));
        Assert.NotNull(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(monto: 0), Ahora));
        Assert.Contains("ya paso", MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(inicio: Ahora.AddHours(-2)), Ahora));
        Assert.Contains("24 horas", MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(fin: Ahora.AddHours(5)), Ahora));
        var totalSinFin = new MetaAdsPedido(MarketingAdObjective.Alcance, MarketingAdBudgetType.Total, 100000m, Ahora.AddHours(1), null, MetaAdsPublico.Colombia);
        Assert.Contains("fecha de fin", MetaAdsRules.Validar(PiezaFb(), Cuenta(), totalSinFin, Ahora));
    }

    [Fact]
    public void Topes_de_la_empresa_y_minimo_de_Meta()
    {
        // Minimo de Meta por dia (en unidades menores).
        Assert.Contains("al menos", MetaAdsRules.Validar(PiezaFb(), Cuenta(minimo: 30000), Pedido(monto: 20000m), Ahora));
        // Tope por dia; un total se reparte entre los dias.
        Assert.Contains("tope de la empresa", MetaAdsRules.Validar(PiezaFb(), Cuenta(topeDia: 10000m), Pedido(monto: 20000m), Ahora));
        var total = Pedido(t: MarketingAdBudgetType.Total, monto: 70000m); // 7 dias -> 10.000 por dia
        Assert.Null(MetaAdsRules.Validar(PiezaFb(), Cuenta(topeDia: 10000m), total, Ahora));
        Assert.Equal(10000m, MetaAdsRules.PorDia(total));
        // Tope del mes ya alcanzado.
        Assert.Contains("tope del mes", MetaAdsRules.Validar(PiezaFb(), Cuenta(topeMes: 100000m), Pedido(), Ahora, gastoMesActual: 100000m));
        Assert.Null(MetaAdsRules.Validar(PiezaFb(), Cuenta(topeMes: 100000m), Pedido(), Ahora, gastoMesActual: 99999m));
    }

    [Fact]
    public void Publico_valida_lugar_edad_y_genero()
    {
        Assert.NotNull(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(publico: new MetaAdsPublico([], [])), Ahora));
        Assert.NotNull(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(publico: new MetaAdsPublico(["COL"], [])), Ahora));
        Assert.NotNull(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(publico: new MetaAdsPublico(["CO"], [], 15, 30)), Ahora));
        Assert.NotNull(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(publico: new MetaAdsPublico(["CO"], [], 40, 30)), Ahora));
        Assert.Null(MetaAdsRules.Validar(PiezaFb(), Cuenta(), Pedido(publico: new MetaAdsPublico([], [new MetaAdsCiudad("2673660", "Cali", "Valle", "CO")], 25, 45, 2)), Ahora));
    }

    [Fact]
    public void Gasto_maximo_segun_tipo()
    {
        Assert.Equal(140000m, MetaAdsRules.GastoMaximo(Pedido(monto: 20000m)));
        Assert.Equal(70000m, MetaAdsRules.GastoMaximo(Pedido(t: MarketingAdBudgetType.Total, monto: 70000m)));
        var sinFin = new MetaAdsPedido(MarketingAdObjective.Alcance, MarketingAdBudgetType.Diario, 20000m, Ahora, null, MetaAdsPublico.Colombia);
        Assert.Null(MetaAdsRules.GastoMaximo(sinFin));
    }

    [Fact]
    public void Las_cuatro_llamadas_van_en_pausa_con_los_campos_de_Meta()
    {
        var p = Pedido(MarketingAdObjective.Interaccion, monto: 20000m);
        var pasos = MetaAdsRules.Simular("v27.0", "act_99", "ECOREX - Pieza", PiezaFb(), p, "COP");
        Assert.Equal(4, pasos.Count);
        Assert.All(pasos, x => Assert.DoesNotContain("access_token", x.Campos.Keys));

        var camp = pasos[0];
        Assert.Equal("v27.0/act_99/campaigns", camp.Path);
        Assert.Equal("OUTCOME_ENGAGEMENT", camp.Campos["objective"]);
        Assert.Equal("PAUSED", camp.Campos["status"]);
        Assert.Equal("[]", camp.Campos["special_ad_categories"]);

        var set = pasos[1];
        Assert.Equal("v27.0/act_99/adsets", set.Path);
        Assert.Equal("20000", set.Campos["daily_budget"]);
        Assert.False(set.Campos.ContainsKey("lifetime_budget"));
        Assert.Equal("POST_ENGAGEMENT", set.Campos["optimization_goal"]);
        Assert.Equal("ON_POST", set.Campos["destination_type"]);
        Assert.Equal("PAUSED", set.Campos["status"]);
        Assert.Equal(p.InicioUtc.ToUnixTimeSeconds().ToString(), set.Campos["start_time"]);
        Assert.Equal(p.FinUtc!.Value.ToUnixTimeSeconds().ToString(), set.Campos["end_time"]);
        Assert.Contains("\"page_id\":\"111\"", set.Campos["promoted_object"]);
        using (var t = JsonDocument.Parse(set.Campos["targeting"]))
        {
            Assert.Equal("CO", t.RootElement.GetProperty("geo_locations").GetProperty("countries")[0].GetString());
            Assert.Equal("facebook", t.RootElement.GetProperty("publisher_platforms")[0].GetString());
            Assert.Equal(0, t.RootElement.GetProperty("targeting_automation").GetProperty("advantage_audience").GetInt32());
        }

        Assert.Equal("111_222", pasos[2].Campos["object_story_id"]);
        Assert.Equal("v27.0/act_99/ads", pasos[3].Path);
        Assert.Equal("PAUSED", pasos[3].Campos["status"]);
        Assert.Contains("creative_id", pasos[3].Campos["creative"]);
    }

    [Fact]
    public void Presupuesto_total_trafico_e_Instagram()
    {
        var p = Pedido(MarketingAdObjective.Trafico, MarketingAdBudgetType.Total, 12.5m,
            publico: new MetaAdsPublico(["CO", "EC"], [new MetaAdsCiudad("2673660", "Cali", null, "CO")], 18, 65, 1));
        var ig = new MetaAdsPieza(MarketingChannel.Instagram, MarketingPublicationFormat.Reel, MarketingPublicationStatus.Publicada,
            "17890001", "111", "1784", "Mira https://x.co", true);
        var set = MetaAdsRules.PasoConjunto("v27.0", "act_99", "N", "C1", p, "USD", ig.Canal, ig.PageId);
        Assert.Equal("1250", set.Campos["lifetime_budget"]);
        Assert.Equal("LINK_CLICKS", set.Campos["optimization_goal"]);
        Assert.False(set.Campos.ContainsKey("destination_type"));
        Assert.False(set.Campos.ContainsKey("promoted_object"));
        using (var t = JsonDocument.Parse(set.Campos["targeting"]))
        {
            var geo = t.RootElement.GetProperty("geo_locations");
            Assert.Equal("2673660", geo.GetProperty("cities")[0].GetProperty("key").GetString());
            // CO tiene ciudad elegida: solo EC queda como pais completo.
            Assert.Equal("EC", Assert.Single(geo.GetProperty("countries").EnumerateArray()).GetString());
            Assert.Equal(1, t.RootElement.GetProperty("genders")[0].GetInt32());
            Assert.Equal("instagram", t.RootElement.GetProperty("publisher_platforms")[0].GetString());
        }
        var creativo = MetaAdsRules.PasoCreativo("v27.0", "act_99", "N", ig);
        Assert.Equal("17890001", creativo.Campos["source_instagram_media_id"]);
        Assert.Equal("1784", creativo.Campos["instagram_user_id"]);
        Assert.False(creativo.Campos.ContainsKey("object_story_id"));
    }

    [Theory]
    [InlineData("111_222", "111_222")]
    [InlineData("333", "111_333")]
    public void ObjectStoryId_antepone_la_pagina_si_falta(string id, string esperado)
        => Assert.Equal(esperado, MetaAdsRules.ObjectStoryId("111", id));

    [Fact]
    public void Publico_ida_y_vuelta_en_JSON()
    {
        var p = new MetaAdsPublico(["CO"], [new MetaAdsCiudad("1", "Cali", "Valle", "CO")], 25, 50, 2);
        var back = MetaAdsRules.PublicoDeJson(MetaAdsRules.PublicoAJson(p));
        Assert.Equal("Cali", Assert.Single(back.Ciudades).Nombre);
        Assert.Equal(25, back.EdadMin);
        Assert.Equal(2, back.Genero);
        Assert.Equal("CO", Assert.Single(MetaAdsRules.PublicoDeJson("no es json").Paises));
        Assert.Contains("mujeres", MetaAdsRules.DescribirPublico(back));
    }

    [Theory]
    [InlineData(MarketingAdCampaignStatus.Activa, "DISAPPROVED", MarketingAdCampaignStatus.Rechazada)]
    [InlineData(MarketingAdCampaignStatus.Activa, "CAMPAIGN_PAUSED", MarketingAdCampaignStatus.Pausada)]
    [InlineData(MarketingAdCampaignStatus.Pausada, "ACTIVE", MarketingAdCampaignStatus.Activa)]
    [InlineData(MarketingAdCampaignStatus.Activa, "ARCHIVED", MarketingAdCampaignStatus.Finalizada)]
    [InlineData(MarketingAdCampaignStatus.Activa, "PENDING_REVIEW", null)]
    [InlineData(MarketingAdCampaignStatus.PendienteAprobacion, "PAUSED", null)]
    public void Estado_desde_Meta(MarketingAdCampaignStatus actual, string efectivo, MarketingAdCampaignStatus? esperado)
        => Assert.Equal(esperado, MetaAdsRules.EstadoDesdeMeta(actual, efectivo));

    [Fact]
    public void Lee_cifras_y_resultados_segun_objetivo()
    {
        const string json = """{"data":[{"spend":"15432.10","impressions":"5000","reach":"3200","clicks":"120","actions":[{"action_type":"post_engagement","value":"80"},{"action_type":"link_click","value":"95"}]}]}""";
        var inter = MetaAdsRules.LeerCifras(json, MarketingAdObjective.Interaccion)!;
        Assert.Equal(15432.10m, inter.Gasto);
        Assert.Equal(3200, inter.Alcance);
        Assert.Equal(80, inter.Resultados);
        Assert.Equal(95, MetaAdsRules.LeerCifras(json, MarketingAdObjective.Trafico)!.Resultados);
        Assert.Equal(3200, MetaAdsRules.LeerCifras(json, MarketingAdObjective.Alcance)!.Resultados);
        // Sin datos aun: cifras en cero, no error.
        Assert.Equal(0m, MetaAdsRules.LeerCifras("""{"data":[]}""", MarketingAdObjective.Alcance)!.Gasto);
        Assert.Null(MetaAdsRules.LeerCifras("basura", MarketingAdObjective.Alcance));
    }

    [Fact]
    public void Lee_estado_y_motivo_de_rechazo()
    {
        var (ef, motivo) = MetaAdsRules.LeerEstadoAnuncio("""{"effective_status":"DISAPPROVED","ad_review_feedback":{"global":{"Health":"No se permiten afirmaciones de salud"}}}""");
        Assert.Equal("DISAPPROVED", ef);
        Assert.Contains("afirmaciones de salud", motivo);
        Assert.Equal((null, null), MetaAdsRules.LeerEstadoAnuncio(null));
    }

    [Fact]
    public void Lee_cuentas_publicitarias()
    {
        var cuentas = MetaAdsRules.LeerCuentas("""{"data":[{"id":"act_123","name":"BITCODE Ads","currency":"cop","timezone_name":"America/Bogota","account_status":1,"funding_source":"998","min_daily_budget":4000},{"id":"act_x"},{"id":"456","account_status":2}]}""");
        Assert.Equal(2, cuentas.Count);
        var a = cuentas[0];
        Assert.Equal("act_123", a.Id);
        Assert.Equal("COP", a.Moneda);
        Assert.True(a.MedioPago);
        Assert.Equal(4000, a.MinimoDiario);
        Assert.Equal("act_456", cuentas[1].Id);
        Assert.False(cuentas[1].MedioPago);
        Assert.Equal("act_789", MetaAdsRules.NormalizarCuenta(" 789 "));
        Assert.Null(MetaAdsRules.NormalizarCuenta("act_abc"));
    }

    [Fact]
    public void Errores_de_anuncios()
    {
        Assert.Equal(PublishErrorKind.Bloqueante, MetaAdsRules.ClasificarError(270, null, 400));
        Assert.Equal(PublishErrorKind.Bloqueante, MetaAdsRules.ClasificarError(190, 463, 400));
        Assert.Equal(PublishErrorKind.Transitorio, MetaAdsRules.ClasificarError(80004, null, 400));
        Assert.Equal(PublishErrorKind.Contenido, MetaAdsRules.ClasificarError(100, 1487390, 400));
        Assert.Contains("ads_management", MetaAdsRules.ExplicarError(new MetaResult(false, 400, null, 270, null, "no access")));
        // Visto en la prueba real: publicacion de Instagram hecha con la app en modo desarrollo.
        Assert.Contains("modo Live", MetaAdsRules.ExplicarError(new MetaResult(false, 400, null, 100, MetaAdsRules.AppEnDesarrolloSubcode, "dev mode")));
    }
}
