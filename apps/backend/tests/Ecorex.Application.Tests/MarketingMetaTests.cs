using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0223: utilidades puras de la Graph API de Meta y ritmo humano de publicacion (MetaPacing).</summary>
public sealed class MarketingMetaTests
{
    // Bogota fija (UTC-5, sin horario de verano): pruebas deterministas en cualquier SO.
    private static readonly TimeZoneInfo Bogota = TimeZoneInfo.CreateCustomTimeZone("Bogota-test", TimeSpan.FromHours(-5), "Bogota", "Bogota");

    private static readonly MetaPacing.Ajustes Defaults = new(3, 5, 45, 10, new TimeOnly(7, 0), new TimeOnly(21, 0));

    /// <summary>Hora local de Bogota -> UTC.</summary>
    private static DateTimeOffset L(int day, int h, int m = 0) => new DateTimeOffset(2026, 12, day, h, m, 0, TimeSpan.FromHours(-5)).ToUniversalTime();

    private static readonly Func<int, int> Azar4 = _ => 4;

    // ------------------------------------------------------------------ MetaGraph

    [Fact]
    public void AppSecretProof_es_hmac_sha256_hex_minuscula()
        => Assert.Equal("12b4b7ebb5ccfc6dd950dd5faed371f0283db59cb7a2da6163b629674b42bfb3",
            MetaGraph.AppSecretProof("EAAtoken-de-prueba", "app-secret-de-prueba"));

    [Theory]
    [InlineData(null, "v27.0")]
    [InlineData("", "v27.0")]
    [InlineData("v26.0", "v26.0")]
    [InlineData("26.0", "v26.0")]
    [InlineData(" v27.0 ", "v27.0")]
    [InlineData("v27.0/../me", "v27.0")]
    [InlineData("latest", "v27.0")]
    public void NormalizarVersion(string? entrada, string esperada) => Assert.Equal(esperada, MetaGraph.NormalizarVersion(entrada));

    [Fact]
    public void Path_une_version_y_ruta()
        => Assert.Equal("v27.0/123/feed", MetaGraph.Path(null, "/123/feed"));

    [Fact]
    public void ParseError_lee_codigo_subcodigo_y_prefiere_mensaje_para_usuario()
    {
        var (code, sub, msg) = MetaGraph.ParseError(
            """{"error":{"message":"Error validating access token","type":"OAuthException","code":190,"error_subcode":463,"error_user_msg":"La sesion vencio"}}""");
        Assert.Equal(190, code);
        Assert.Equal(463, sub);
        Assert.Equal("La sesion vencio", msg);
    }

    [Fact]
    public void ParseError_sin_error_o_no_json()
    {
        Assert.Equal((null, null, null), MetaGraph.ParseError("""{"id":"1"}"""));
        Assert.Equal((null, null, null), MetaGraph.ParseError("<html>"));
        Assert.Equal((null, null, null), MetaGraph.ParseError(null));
    }

    [Fact]
    public void Str_lee_texto_y_numeros()
    {
        Assert.Equal("123_456", MetaGraph.Str("""{"id":"123_456"}""", "id"));
        Assert.Equal("42", MetaGraph.Str("""{"n":42}""", "n"));
        Assert.Null(MetaGraph.Str("""{"n":{"a":1}}""", "n"));
        Assert.Null(MetaGraph.Str("no-json", "id"));
    }

    [Fact]
    public void Describe_incluye_http_mensaje_y_codigo()
    {
        var r = new MetaResult(false, 400, null, 368, 1390008, "Bloqueado temporalmente");
        Assert.Equal("HTTP 400: Bloqueado temporalmente (codigo 368/1390008)", r.Describe());
        Assert.Equal("ok", new MetaResult(true, 200, "{}").Describe());
        Assert.Equal("timeout", MetaResult.Network("timeout").Describe());
    }

    // ------------------------------------------------------------------ MetaPacing.ValidarAjustes

    [Theory]
    [InlineData(3, 5, 45, 10, 7, 21, true)]
    [InlineData(0, 5, 45, 10, 7, 21, false)]
    [InlineData(51, 5, 45, 10, 7, 21, false)]
    [InlineData(3, 0, 45, 10, 7, 21, false)]
    [InlineData(3, 5, -1, 10, 7, 21, false)]
    [InlineData(3, 5, 721, 10, 7, 21, false)]
    [InlineData(3, 5, 45, 121, 7, 21, false)]
    [InlineData(3, 5, 45, 10, 21, 7, false)]
    [InlineData(3, 5, 0, 0, 0, 23, true)]
    public void ValidarAjustes(int feed, int historias, int entre, int variacion, int ini, int fin, bool valido)
        => Assert.Equal(valido, MetaPacing.ValidarAjustes(feed, historias, entre, variacion, new TimeOnly(ini, 0), new TimeOnly(fin, 0)) is null);

    [Fact]
    public void ValidarAjustes_exige_al_menos_una_hora_de_franja()
        => Assert.NotNull(MetaPacing.ValidarAjustes(3, 5, 45, 10, new TimeOnly(7, 0), new TimeOnly(7, 30)));

    // ------------------------------------------------------------------ MetaPacing.SiguienteHueco

    [Fact]
    public void Dentro_de_la_franja_y_sin_publicaciones_publica_ya()
        => Assert.Null(MetaPacing.SiguienteHueco(L(7, 10), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, [], Azar4));

    [Fact]
    public void Antes_de_las_7_espera_a_las_7_mas_variacion()
        => Assert.Equal(L(7, 7, 4), MetaPacing.SiguienteHueco(L(7, 5), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, [], Azar4));

    [Fact]
    public void Despues_de_las_21_pasa_al_dia_siguiente()
        => Assert.Equal(L(8, 7, 4), MetaPacing.SiguienteHueco(L(7, 22, 30), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, [], Azar4));

    [Fact]
    public void Separacion_minima_con_la_ultima_de_la_pagina_en_cualquier_red()
    {
        // La ultima fue en Instagram a las 10:00; la de Facebook de las 10:20 espera a las 10:45 (+4).
        var hechas = new[] { new MetaPacing.Hecha(L(7, 10), MarketingChannel.Instagram, MarketingPublicationFormat.Feed) };
        Assert.Equal(L(7, 10, 49), MetaPacing.SiguienteHueco(L(7, 10, 20), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void Separacion_cumplida_publica_ya()
    {
        var hechas = new[] { new MetaPacing.Hecha(L(7, 9), MarketingChannel.Facebook, MarketingPublicationFormat.Feed) };
        Assert.Null(MetaPacing.SiguienteHueco(L(7, 10), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void Tope_diario_de_muro_pasa_al_dia_siguiente_solo_en_esa_red_y_formato()
    {
        var hechas = new[]
        {
            new MetaPacing.Hecha(L(7, 7, 30), MarketingChannel.Facebook, MarketingPublicationFormat.Feed),
            new MetaPacing.Hecha(L(7, 9), MarketingChannel.Facebook, MarketingPublicationFormat.Feed),
            new MetaPacing.Hecha(L(7, 11), MarketingChannel.Facebook, MarketingPublicationFormat.Feed),
        };
        var ahora = L(7, 15);
        Assert.Equal(L(8, 7, 4), MetaPacing.SiguienteHueco(ahora, Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, Azar4));
        // Las historias y el muro de Instagram tienen su propio tope.
        Assert.Null(MetaPacing.SiguienteHueco(ahora, Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Historia, hechas, Azar4));
        Assert.Null(MetaPacing.SiguienteHueco(ahora, Bogota, Defaults, MarketingChannel.Instagram,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void Reel_cuenta_como_muro()
    {
        var hechas = Enumerable.Range(0, 3)
            .Select(i => new MetaPacing.Hecha(L(7, 8 + i), MarketingChannel.Instagram, MarketingPublicationFormat.Reel)).ToArray();
        Assert.Equal(L(8, 7, 4), MetaPacing.SiguienteHueco(L(7, 15), Bogota, Defaults, MarketingChannel.Instagram,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void El_dia_se_cuenta_en_hora_local_no_en_utc()
    {
        // 20:30 local del dia 6 = 01:30 UTC del dia 7: NO cuenta para el dia 7 local.
        var hechas = Enumerable.Range(0, 3)
            .Select(i => new MetaPacing.Hecha(L(6, 18 + i, 30), MarketingChannel.Facebook, MarketingPublicationFormat.Feed)).ToArray();
        Assert.Null(MetaPacing.SiguienteHueco(L(7, 8), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void Separacion_que_cae_despues_de_las_21_pasa_al_dia_siguiente()
    {
        var hechas = new[] { new MetaPacing.Hecha(L(7, 20, 40), MarketingChannel.Facebook, MarketingPublicationFormat.Feed) };
        Assert.Equal(L(8, 7, 4), MetaPacing.SiguienteHueco(L(7, 20, 50), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, Azar4));
    }

    [Fact]
    public void La_variacion_no_saca_la_publicacion_de_la_franja()
    {
        // Separacion -> 20:55; +10 al azar seria 21:05 (fuera): queda en 20:55.
        var hechas = new[] { new MetaPacing.Hecha(L(7, 20, 10), MarketingChannel.Facebook, MarketingPublicationFormat.Feed) };
        Assert.Equal(L(7, 20, 55), MetaPacing.SiguienteHueco(L(7, 20, 30), Bogota, Defaults, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, hechas, _ => 10));
    }

    [Fact]
    public void Sin_variacion_no_llama_al_azar()
    {
        var sinVariacion = Defaults with { MinutosVariacion = 0 };
        Assert.Equal(L(7, 7), MetaPacing.SiguienteHueco(L(7, 5), Bogota, sinVariacion, MarketingChannel.Facebook,
            MarketingPublicationFormat.Feed, [], _ => throw new InvalidOperationException("no debe llamarse")));
    }

    [Fact]
    public void Ajustes_De_toma_los_valores_de_la_conexion()
    {
        var c = new MarketingMetaConnection
        {
            MaxFeedPorDia = 2,
            MaxHistoriasPorDia = 4,
            MinutosEntre = 30,
            MinutosVariacion = 5,
            HoraInicio = new TimeOnly(8, 0),
            HoraFin = new TimeOnly(20, 0)
        };
        Assert.Equal(new MetaPacing.Ajustes(2, 4, 30, 5, new TimeOnly(8, 0), new TimeOnly(20, 0)), MetaPacing.Ajustes.De(c));
    }
}
