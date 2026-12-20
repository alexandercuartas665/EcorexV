using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0255: cifras de TikTok (vistas, me gusta, comentarios) leidas de /business/video/list/ y /v2/video/query/.</summary>
public sealed class TikTokInsightsTests
{
    private static TikTokCanal Canal(bool negocios) =>
        new(new MarketingTikTokConnection { OpenId = "open-1", Username = "cuenta" }, "act.token", negocios);

    [Fact]
    public void IdsPublicacion_separa_los_ids_de_envio()
    {
        Assert.Equal(new[] { "7584120000000000001" }, TikTokInsights.IdsPublicacion("v_pub_url~v2-1.abc, 7584120000000000001"));
        Assert.Empty(TikTokInsights.IdsPublicacion("v_pub_url~v2-1.abc"));
        Assert.Empty(TikTokInsights.IdsPublicacion(null));
        Assert.Equal("v_pub_url~v2-1.abc", TikTokInsights.IdEnvio("v_pub_url~v2-1.abc,7584120000000000001"));
    }

    [Fact]
    public void Consulta_negocios_pide_los_campos_y_filtra_por_id()
    {
        var r = TikTokInsights.Consulta(Canal(true), new[] { "111", "222" });
        Assert.Equal("GET", r.Method);
        Assert.StartsWith("https://business-api.tiktok.com/open_api/v1.3/business/video/list/?business_id=open-1", r.Url);
        var url = Uri.UnescapeDataString(r.Url);
        Assert.Contains("\"video_views\"", url);
        Assert.Contains("\"item_id\"", url);
        Assert.Contains("filters={\"video_ids\":[\"111\",\"222\"]}", url);
        Assert.Equal("act.token", r.Headers!["Access-Token"]);
        Assert.Null(r.AccessToken);
    }

    [Fact]
    public void Consulta_developers_usa_video_query()
    {
        var r = TikTokInsights.Consulta(Canal(false), new[] { "111" });
        Assert.Equal("POST", r.Method);
        Assert.StartsWith("https://open.tiktokapis.com/v2/video/query/?fields=id,", r.Url);
        Assert.Equal("act.token", r.AccessToken);
        Assert.Contains("\"video_ids\":[\"111\"]", r.JsonBody);
    }

    [Fact]
    public void Recientes_trae_las_ultimas_20()
    {
        var r = TikTokInsights.Recientes(Canal(true));
        Assert.Contains("max_count=20", r.Url);
        Assert.DoesNotContain("filters=", r.Url);
    }

    [Fact]
    public void Leer_negocios_y_developers()
    {
        var biz = TikTokInsights.Leer("""
            {"code":0,"data":{"videos":[{"item_id":"111","create_time":1766271000,"video_views":12,"likes":3,"comments":1,"shares":0,"favorites":2,"reach":9}]}}
            """);
        var v = Assert.Single(biz);
        Assert.Equal("111", v.Id);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1766271000), v.Creada);
        Assert.Equal(new MetaCifras(12, 9, 3, 1, 0, 2), v.Cifras);

        var dev = TikTokInsights.Leer("""
            {"data":{"videos":[{"id":"222","view_count":40,"like_count":5,"comment_count":2,"share_count":1}]},"error":{"code":"ok"}}
            """);
        Assert.Equal(new MetaCifras(40, null, 5, 2, 1, null), Assert.Single(dev).Cifras);

        Assert.Empty(TikTokInsights.Leer("""{"code":0,"data":{}}"""));
        Assert.Empty(TikTokInsights.Leer("no es json"));
    }

    [Fact]
    public void Emparejar_toma_la_mas_cercana_dentro_de_30_minutos_y_no_repite()
    {
        var t = new DateTimeOffset(2026, 12, 20, 22, 47, 0, TimeSpan.Zero);
        var recientes = new List<TikTokInsights.Video>
        {
            new("1", t.AddMinutes(-45), new MetaCifras()),
            new("2", t.AddMinutes(3), new MetaCifras()),
            new("3", t.AddMinutes(1), new MetaCifras())
        };
        Assert.Equal("3", TikTokInsights.Emparejar(recientes, t, new HashSet<string>()));
        Assert.Equal("2", TikTokInsights.Emparejar(recientes, t, new HashSet<string> { "3" }));
        Assert.Null(TikTokInsights.Emparejar(recientes, t.AddHours(5), new HashSet<string>()));
    }

    [Fact]
    public void Explicar_segun_el_codigo()
    {
        Assert.Contains("vuelve a conectar", TikTokInsights.Explicar(new TikTokResult(false, 200, null, "40001", "no permission")));
        Assert.Contains("se vuelve a consultar solo", TikTokInsights.Explicar(new TikTokResult(false, 200, null, "40100", "too many")));
        Assert.StartsWith("TikTok no entrego las cifras", TikTokInsights.Explicar(new TikTokResult(false, 200, null, "40002", "bad param")));
    }

    [Fact]
    public void El_boton_de_negocios_pide_video_list()
        => Assert.Contains("video.list", TikTokApi.ScopesNegocios.Split(','));
}
