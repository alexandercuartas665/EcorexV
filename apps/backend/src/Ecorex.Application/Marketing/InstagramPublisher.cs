using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Publica en la cuenta profesional de Instagram vinculada a la pagina conectada (ADR-0227), en dos pasos de la
/// Graph API: crear el contenedor (POST /{ig}/media) y publicarlo (POST /{ig}/media_publish).
/// - Una imagen JPEG: image_url + caption.
/// - Un video en el feed o un Reel: media_type=REELS + video_url (los videos del feed salen como Reel).
/// - Carrusel (2 a 20): un contenedor hijo por medio (is_carousel_item) y luego media_type=CAROUSEL con children.
/// - Historias: media_type=STORIES, una por medio (cada una es una "parte": al reintentar se continua).
/// Los contenedores se sondean (status_code) hasta FINISHED antes de publicar: los videos tardan en procesarse.
/// Antes de publicar se revisa el cupo de 24 h (content_publishing_limit). Tras publicar se pide el permalink.
/// </summary>
public sealed class InstagramPublisher : IMarketingChannelPublisher
{
    /// <summary>Sondeo del contenedor: cada 15 s hasta 4 min (por debajo de StaleAfter de la cola).</summary>
    public static readonly TimeSpan IntervaloSondeo = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan TopeSondeo = TimeSpan.FromMinutes(4);

    private readonly IMetaConnectionService _conexiones;
    private readonly IMetaGraphClient _graph;
    private readonly INotifyLinkBuilder _links;

    public InstagramPublisher(IMetaConnectionService conexiones, IMetaGraphClient graph, INotifyLinkBuilder links)
    {
        _conexiones = conexiones;
        _graph = graph;
        _links = links;
    }

    /// <summary>Espera entre sondeos (reemplazable en pruebas).</summary>
    public Func<TimeSpan, CancellationToken, Task> Esperar { get; set; } = Task.Delay;

    public MarketingChannel Channel => MarketingChannel.Instagram;

    public async Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
    {
        if (request.MetaConnectionId is not Guid connId)
        {
            return MetaPublish.Fail(request.PartesYaPublicadas, "La publicacion no tiene cuenta de Instagram.");
        }
        var (canal, error) = await _conexiones.ResolverAsync(connId, ct);
        if (canal is null) { return MetaPublish.Fail(request.PartesYaPublicadas, error ?? "La pagina no esta conectada.", kind: null); }
        if (canal.Conexion.IgUserId is not string ig)
        {
            return MetaPublish.Fail(request.PartesYaPublicadas, "La pagina ya no tiene una cuenta de Instagram vinculada. Vinculala en Meta y vuelve a conectar.");
        }

        var pasos = new MetaPasos(_graph, canal.Creds, request.Simular, ct);
        var v = canal.Version;
        var formato = request.Formato ?? MarketingPublicationFormat.Feed;

        if (formato != MarketingPublicationFormat.Historia && request.PartesYaPublicadas >= 1)
        {
            return new MarketingPublishResult(true, 1, Array.Empty<string>(), null);
        }

        var cupo = await CupoAsync(pasos, v, ig);
        if (cupo is not null) { return MetaPublish.Fail(request.PartesYaPublicadas, cupo, PublishErrorKind.Transitorio); }

        var r = formato == MarketingPublicationFormat.Historia
            ? await HistoriasAsync(request, pasos, v, ig, ct)
            : await PublicacionAsync(request, formato, pasos, v, ig, ct);
        return request.Simular ? r with { Detalle = pasos.Detalle } : r;
    }

    private async Task<MarketingPublishResult> PublicacionAsync(MarketingPublishRequest req, MarketingPublicationFormat formato,
        MetaPasos pasos, string v, string ig, CancellationToken ct)
    {
        var medios = req.Medios;
        string? contenedor;
        if (medios.Count == 1)
        {
            var (url, err) = MetaPublish.Url(_links, medios[0], pasos);
            if (err is not null) { return MetaPublish.Fail(0, err, kind: null); }
            var campos = MetaPublish.EsVideo(medios[0]) || formato == MarketingPublicationFormat.Reel
                ? new Dictionary<string, string> { ["media_type"] = "REELS", ["video_url"] = url!, ["caption"] = req.Texto, ["share_to_feed"] = "true" }
                : new Dictionary<string, string> { ["image_url"] = url!, ["caption"] = req.Texto };
            var crear = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media"), campos);
            contenedor = crear.Ok ? crear.Str("id") : null;
            if (contenedor is null) { return MetaPublish.FailMeta(0, crear, "Instagram (contenedor)"); }
        }
        else
        {
            var hijos = new List<string>();
            for (var i = 0; i < medios.Count; i++)
            {
                var (url, err) = MetaPublish.Url(_links, medios[i], pasos);
                if (err is not null) { return MetaPublish.Fail(0, err, kind: null); }
                var campos = MetaPublish.EsVideo(medios[i])
                    ? new Dictionary<string, string> { ["media_type"] = "VIDEO", ["video_url"] = url!, ["is_carousel_item"] = "true" }
                    : new Dictionary<string, string> { ["image_url"] = url!, ["is_carousel_item"] = "true" };
                var hijo = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media"), campos);
                var id = hijo.Ok ? hijo.Str("id") : null;
                if (id is null) { return MetaPublish.FailMeta(0, hijo, $"Carrusel, medio {i + 1} de {medios.Count} ({medios[i].FileName})"); }
                var listo = await SondearAsync(pasos, v, id, ct);
                if (listo is not null) { return listo with { Error = $"Carrusel, medio {i + 1}: {listo.Error}" }; }
                hijos.Add(id);
            }
            var carrusel = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media"), new Dictionary<string, string>
            {
                ["media_type"] = "CAROUSEL",
                ["children"] = string.Join(',', hijos),
                ["caption"] = req.Texto
            });
            contenedor = carrusel.Ok ? carrusel.Str("id") : null;
            if (contenedor is null) { return MetaPublish.FailMeta(0, carrusel, "Instagram (carrusel)"); }
        }

        var espera = await SondearAsync(pasos, v, contenedor, ct);
        if (espera is not null) { return espera; }
        var pub = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media_publish"), new Dictionary<string, string> { ["creation_id"] = contenedor });
        var mediaId = pub.Ok ? pub.Str("id") : null;
        if (mediaId is null) { return pub.Ok ? MetaPublish.Fail(0, "Instagram no devolvio el id de la publicacion.") : MetaPublish.FailMeta(0, pub, "Instagram"); }
        var permalink = await PermalinkAsync(pasos, v, mediaId);
        return new MarketingPublishResult(true, 1, new[] { mediaId }, null, Permalink: permalink);
    }

    private async Task<MarketingPublishResult> HistoriasAsync(MarketingPublishRequest req, MetaPasos pasos, string v, string ig, CancellationToken ct)
    {
        var partes = req.PartesYaPublicadas;
        var ids = new List<string>();
        for (var i = partes; i < req.Medios.Count; i++)
        {
            var m = req.Medios[i];
            var ctxTxt = $"Historia {i + 1} de {req.Medios.Count} ({m.FileName})";
            var (url, err) = MetaPublish.Url(_links, m, pasos);
            if (err is not null) { return MetaPublish.Fail(partes, err, kind: null, ids); }
            var campos = new Dictionary<string, string> { ["media_type"] = "STORIES", [MetaPublish.EsVideo(m) ? "video_url" : "image_url"] = url! };
            var crear = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media"), campos);
            var contenedor = crear.Ok ? crear.Str("id") : null;
            if (contenedor is null) { return MetaPublish.FailMeta(partes, crear, ctxTxt, ids); }
            var espera = await SondearAsync(pasos, v, contenedor, ct);
            if (espera is not null) { return espera with { PartesPublicadas = partes, ExternalIds = ids, Error = $"{ctxTxt}: {espera.Error}" }; }
            var pub = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{ig}/media_publish"), new Dictionary<string, string> { ["creation_id"] = contenedor });
            var mediaId = pub.Ok ? pub.Str("id") : null;
            if (mediaId is null) { return MetaPublish.FailMeta(partes, pub, ctxTxt, ids); }
            partes++;
            ids.Add(mediaId);
        }
        return new MarketingPublishResult(true, partes, ids, null);
    }

    /// <summary>Espera a que el contenedor quede FINISHED. Null si esta listo, o el fallo (ERROR/EXPIRED o tope).</summary>
    private async Task<MarketingPublishResult?> SondearAsync(MetaPasos pasos, string v, string contenedor, CancellationToken ct)
    {
        if (pasos.Simulando) { return null; }
        var inicio = DateTimeOffset.UtcNow;
        var vuelta = 0;
        while (true)
        {
            var st = await pasos.SendAsync("GET", MetaGraph.Path(v, contenedor), new Dictionary<string, string> { ["fields"] = "status_code,status" });
            if (!st.Ok) { return MetaPublish.FailMeta(0, st, "Instagram (estado del contenedor)"); }
            var code = st.Str("status_code");
            if (code is null or "FINISHED" or "PUBLISHED") { return null; }
            if (code is "ERROR" or "EXPIRED")
            {
                return MetaPublish.Fail(0, $"Instagram no pudo procesar el medio ({code}). {st.Str("status")}".Trim());
            }
            vuelta++;
            if (DateTimeOffset.UtcNow - inicio + IntervaloSondeo > TopeSondeo || vuelta > (int)(TopeSondeo / IntervaloSondeo))
            {
                return MetaPublish.Fail(0, "Instagram sigue procesando el video despues de 4 minutos. Se reintenta mas tarde.", PublishErrorKind.Transitorio);
            }
            await Esperar(IntervaloSondeo, ct);
        }
    }

    /// <summary>Error si la cuenta ya uso su cupo de publicaciones por API en 24 h (best-effort: si no responde, sigue).</summary>
    private static async Task<string?> CupoAsync(MetaPasos pasos, string v, string ig)
    {
        if (pasos.Simulando) { return null; }
        var r = await pasos.SendAsync("GET", MetaGraph.Path(v, $"{ig}/content_publishing_limit"),
            new Dictionary<string, string> { ["fields"] = "quota_usage,config" });
        if (!r.Ok || r.Body is null) { return null; }
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(r.Body);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != System.Text.Json.JsonValueKind.Array) { return null; }
            foreach (var e in data.EnumerateArray())
            {
                var uso = e.TryGetProperty("quota_usage", out var u) && u.TryGetInt32(out var ui) ? ui : (int?)null;
                var total = e.TryGetProperty("config", out var c) && c.TryGetProperty("quota_total", out var t) && t.TryGetInt32(out var ti) ? ti : (int?)null;
                if (uso is int a && total is int b && b > 0 && a >= b)
                {
                    return $"Instagram llego al tope de {b} publicaciones por API en 24 horas. Se reintenta mas tarde.";
                }
            }
        }
        catch (System.Text.Json.JsonException) { }
        return null;
    }

    private static async Task<string?> PermalinkAsync(MetaPasos pasos, string v, string id)
    {
        if (pasos.Simulando) { return null; }
        var r = await pasos.SendAsync("GET", MetaGraph.Path(v, id), new Dictionary<string, string> { ["fields"] = "permalink" });
        var link = r.Ok ? r.Str("permalink") : null;
        return link is not null && Uri.TryCreate(link, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? link : null;
    }
}
