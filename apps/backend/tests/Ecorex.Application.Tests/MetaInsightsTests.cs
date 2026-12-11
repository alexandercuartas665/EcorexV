using Ecorex.Application.Marketing;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0227: lectura de las cifras que entrega Meta (vistas, alcance, me gusta) y mensajes cuando faltan.</summary>
public sealed class MetaInsightsTests
{
    private static MetaResult Ok(string body) => new(true, 200, body);

    private static MetaResult Error(int? code, string message, int http = 400) => new(false, http, null, code, null, message);

    [Theory]
    [InlineData("""{"data":[{"name":"reach","values":[{"value":5}]},{"name":"views","values":[{"value":12}]}]}""", 12)]
    [InlineData("""{"data":[{"name":"views","total_value":{"value":9}}]}""", 9)]
    [InlineData("""{"data":[{"name":"views","values":[]}]}""", null)]
    [InlineData("""{"data":[{"name":"views","values":[{"value":{"a":1}}]}]}""", null)]
    [InlineData("""{"data":[]}""", null)]
    [InlineData("[]", null)]
    [InlineData("no es json", null)]
    public void Metrica(string body, int? esperado) => Assert.Equal(esperado, MetaInsights.Metrica(Ok(body), "views"));

    [Fact]
    public void Numero_recorre_la_ruta()
    {
        var r = Ok("""{"reactions":{"summary":{"total_count":7}},"like_count":3,"texto":"x"}""");
        Assert.Equal(7, MetaInsights.Numero(r, "reactions", "summary", "total_count"));
        Assert.Equal(3, MetaInsights.Numero(r, "like_count"));
        Assert.Null(MetaInsights.Numero(r, "comments", "summary"));
        Assert.Null(MetaInsights.Numero(r, "texto"));
    }

    [Fact]
    public void Explicar_dice_que_hacer()
    {
        Assert.Null(MetaInsights.Explicar(Ok("{}"), "read_insights"));
        Assert.Null(MetaInsights.Explicar(Error(10, "(#10) Not enough viewers for the media to show insights"), "instagram_manage_insights"));
        Assert.Contains("instagram_manage_insights", MetaInsights.Explicar(Error(10, "sin permiso"), "instagram_manage_insights"));
        Assert.Contains("read_insights", MetaInsights.Explicar(Error(200, "sin permiso", 403), "read_insights"));
        Assert.Contains("vuelve a conectarla", MetaInsights.Explicar(Error(190, "token"), "read_insights"));
        Assert.Contains("no respondio", MetaInsights.Explicar(Error(null, "timeout", 0), "read_insights"));
        Assert.Contains("codigo 100", MetaInsights.Explicar(Error(100, "no existe"), "read_insights"));
    }

    [Fact]
    public void Mas_suma_las_partes_y_respeta_lo_que_falta()
    {
        var total = new MetaCifras(Vistas: 4, MeGusta: 1).Mas(new MetaCifras(Vistas: 6, Alcance: 3, Error: "x"));
        Assert.Equal(new MetaCifras(Vistas: 10, Alcance: 3, MeGusta: 1, Error: "x"), total);
    }
}
