using System.Text.Json;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Lectura PURA de las cifras de TikTok (vistas, alcance, me gusta, comentarios, compartidos y favoritos). Sin red:
/// arma las llamadas y lee las respuestas para que MarketingInsightsService las haga con ITikTokApiClient.
/// API para negocios (ADR-0255): GET /business/video/list/ con fields y filters.video_ids (permiso video.list); las
/// cifras llegan con 24 a 48 horas de retraso y solo de publicaciones publicas. Developers (ADR-0229): POST
/// /v2/video/query/ (permiso video.list).
/// </summary>
public static class TikTokInsights
{
    /// <summary>Permiso de cuenta que hace falta para leer cifras (en ambas APIs).</summary>
    public const string Permiso = "video.list";

    /// <summary>TikTok acepta hasta 20 ids por consulta.</summary>
    public const int MaxIds = 20;

    private static readonly string[] CamposNegocios =
        ["item_id", "create_time", "video_views", "likes", "comments", "shares", "favorites", "reach"];

    /// <summary>Ids de publicacion de TikTok (solo digitos) guardados en ExternalIds; el resto son ids de envio.</summary>
    public static IReadOnlyList<string> IdsPublicacion(string? externalIds)
        => (externalIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(EsIdPublicacion).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Id de envio (share_id o publish_id): el primero que no es solo digitos.</summary>
    public static string? IdEnvio(string? externalIds)
        => (externalIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(x => !EsIdPublicacion(x));

    public static bool EsIdPublicacion(string? id) => !string.IsNullOrWhiteSpace(id) && id.All(char.IsAsciiDigit);

    /// <summary>Consulta de cifras de esas publicaciones (hasta 20).</summary>
    public static TikTokRequest Consulta(TikTokCanal canal, IReadOnlyList<string> ids)
    {
        var lote = ids.Take(MaxIds).ToArray();
        if (canal.Negocios)
        {
            return new TikTokRequest("GET", UrlNegocios(canal.Conexion.OpenId, lote), Headers: TikTokApi.BizAuth(canal.AccessToken));
        }
        return new TikTokRequest("POST", TikTokApi.ApiHost + "/v2/video/query/?fields=id,create_time,view_count,like_count,comment_count,share_count",
            canal.AccessToken, TikTokApi.Json(new { filters = new { video_ids = lote } }));
    }

    /// <summary>Ultimas publicaciones de la cuenta (para hallar el id cuando TikTok no lo dio al publicar). Solo negocios.</summary>
    public static TikTokRequest Recientes(TikTokCanal canal)
        => new("GET", UrlNegocios(canal.Conexion.OpenId, null), Headers: TikTokApi.BizAuth(canal.AccessToken));

    private static string UrlNegocios(string businessId, IReadOnlyList<string>? ids)
    {
        var url = TikTokApi.BizHost + "/business/video/list/?business_id=" + Uri.EscapeDataString(businessId)
            + "&fields=" + Uri.EscapeDataString(JsonSerializer.Serialize(CamposNegocios));
        return ids is { Count: > 0 }
            ? url + "&filters=" + Uri.EscapeDataString(JsonSerializer.Serialize(new { video_ids = ids }))
            : url + "&max_count=" + MaxIds;
    }

    /// <summary>Una publicacion leida: id, cuando se publico y sus cifras.</summary>
    public sealed record Video(string Id, DateTimeOffset? Creada, MetaCifras Cifras);

    /// <summary>Lee data.videos[] de cualquiera de las dos APIs. Lista vacia si no viene.</summary>
    public static IReadOnlyList<Video> Leer(string? json)
    {
        var lista = new List<Video>();
        if (string.IsNullOrWhiteSpace(json)) { return lista; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("data", out var data)
                || data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("videos", out var videos)
                || videos.ValueKind != JsonValueKind.Array)
            {
                return lista;
            }
            foreach (var v in videos.EnumerateArray())
            {
                if (v.ValueKind != JsonValueKind.Object) { continue; }
                var id = Texto(v, "item_id") ?? Texto(v, "id");
                if (!EsIdPublicacion(id)) { continue; }
                DateTimeOffset? creada = long.TryParse(Texto(v, "create_time"), out var epoch) && epoch > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(epoch) : null;
                lista.Add(new Video(id!, creada, new MetaCifras(
                    Vistas: Numero(v, "video_views") ?? Numero(v, "view_count"),
                    Alcance: Numero(v, "reach"),
                    MeGusta: Numero(v, "likes") ?? Numero(v, "like_count"),
                    Comentarios: Numero(v, "comments") ?? Numero(v, "comment_count"),
                    Compartidos: Numero(v, "shares") ?? Numero(v, "share_count"),
                    Guardados: Numero(v, "favorites"))));
            }
        }
        catch (JsonException) { }
        return lista;
    }

    /// <summary>
    /// La publicacion mas cercana a la hora en que ECOREX la publico (maximo 30 minutos de diferencia) que no este ya
    /// asignada a otra publicacion. Null si ninguna encaja.
    /// </summary>
    public static string? Emparejar(IReadOnlyList<Video> recientes, DateTimeOffset publicadaUtc, ISet<string> yaUsados)
    {
        var margen = TimeSpan.FromMinutes(30);
        return recientes.Where(v => v.Creada is DateTimeOffset c && (c - publicadaUtc).Duration() <= margen && !yaUsados.Contains(v.Id))
            .OrderBy(v => (v.Creada!.Value - publicadaUtc).Duration()).Select(v => v.Id).FirstOrDefault();
    }

    /// <summary>Texto para el usuario cuando la consulta de cifras fallo. Nunca pausa la cuenta.</summary>
    public static string Explicar(TikTokResult r)
    {
        return TikTokErrorPolicy.Clasificar(r.ErrorCode, r.HttpStatus) switch
        {
            PublishErrorKind.Transitorio => "TikTok no respondio; se vuelve a consultar solo.",
            PublishErrorKind.Bloqueante => "TikTok no dejo leer las cifras: vuelve a conectar la cuenta (Conectar red > TikTok) y acepta todos los permisos.",
            _ => "TikTok no entrego las cifras: " + (TikTokErrorPolicy.Traducir(r.ErrorCode) ?? r.Describe())
        };
    }

    private static string? Texto(JsonElement o, string p) => o.TryGetProperty(p, out var v) ? MetaGraph.AsText(v) : null;

    private static long? Numero(JsonElement o, string p)
    {
        if (!o.TryGetProperty(p, out var v)) { return null; }
        if (v.ValueKind == JsonValueKind.Number)
        {
            if (v.TryGetInt64(out var n)) { return n; }
            return v.TryGetDouble(out var d) ? (long)Math.Round(d) : null;
        }
        return v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), out var s) ? s : null;
    }
}
