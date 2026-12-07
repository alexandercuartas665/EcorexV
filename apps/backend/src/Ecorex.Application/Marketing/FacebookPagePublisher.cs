using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Publica en una pagina de Facebook por la Graph API (ADR-0223), con la pagina conectada de la publicacion.
/// - Publicacion de texto: POST /{page}/feed (message).
/// - Una foto: POST /{page}/photos (url + caption).
/// - Varias fotos: cada una con /{page}/photos published=false y luego /{page}/feed con attached_media[n].
/// - Un video: POST /{page}/videos (file_url + description).
/// - Historias: una por medio; foto = /photos published=false + /photo_stories; video = /video_stories start ->
///   subida por URL a rupload (header file_url) -> finish. Cada historia es una "parte": al reintentar se continua.
/// Meta descarga los medios por la ruta publica /mk/{archivo}. Tras publicar se pide el enlace (permalink_url).
/// Los errores salen clasificados (MetaErrorPolicy) para que la cola pause, reintente o falle.
/// </summary>
public sealed class FacebookPagePublisher : IMarketingChannelPublisher
{
    private readonly IMetaConnectionService _conexiones;
    private readonly IMetaGraphClient _graph;
    private readonly INotifyLinkBuilder _links;

    public FacebookPagePublisher(IMetaConnectionService conexiones, IMetaGraphClient graph, INotifyLinkBuilder links)
    {
        _conexiones = conexiones;
        _graph = graph;
        _links = links;
    }

    public MarketingChannel Channel => MarketingChannel.Facebook;

    public async Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
    {
        if (request.MetaConnectionId is not Guid connId)
        {
            return MetaPublish.Fail(request.PartesYaPublicadas, "La publicacion no tiene pagina de Facebook.");
        }
        var (canal, error) = await _conexiones.ResolverAsync(connId, ct);
        if (canal is null) { return MetaPublish.Fail(request.PartesYaPublicadas, error ?? "La pagina no esta conectada.", kind: null); }

        var pasos = new MetaPasos(_graph, canal.Creds, request.Simular, ct);
        var page = canal.Conexion.PageId;
        var v = canal.Version;
        var formato = request.Formato ?? MarketingPublicationFormat.Feed;

        var r = formato == MarketingPublicationFormat.Historia
            ? await HistoriasAsync(request, pasos, page, v)
            : await PublicacionAsync(request, pasos, page, v);
        return request.Simular ? r with { Detalle = pasos.Detalle } : r;
    }

    private async Task<MarketingPublishResult> PublicacionAsync(MarketingPublishRequest req, MetaPasos pasos, string page, string v)
    {
        if (req.PartesYaPublicadas >= 1)
        {
            // Ya salio en un intento anterior (la cola cayo despues de publicar): no se repite.
            return new MarketingPublishResult(true, 1, Array.Empty<string>(), null);
        }

        MetaResult res;
        string? postId;
        var medios = req.Medios;
        if (medios.Count == 0)
        {
            res = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/feed"), new Dictionary<string, string> { ["message"] = req.Texto });
            postId = res.Ok ? res.Str("id") : null;
        }
        else if (medios.Count == 1 && MetaPublish.EsVideo(medios[0]))
        {
            var (url, err) = MetaPublish.Url(_links, medios[0], pasos);
            if (err is not null) { return MetaPublish.Fail(0, err, kind: null); }
            res = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/videos"),
                new Dictionary<string, string> { ["file_url"] = url!, ["description"] = req.Texto });
            postId = res.Ok ? res.Str("id") : null;
        }
        else if (medios.Count == 1)
        {
            var (url, err) = MetaPublish.Url(_links, medios[0], pasos);
            if (err is not null) { return MetaPublish.Fail(0, err, kind: null); }
            res = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/photos"),
                new Dictionary<string, string> { ["url"] = url!, ["caption"] = req.Texto });
            postId = res.Ok ? res.Str("post_id") ?? res.Str("id") : null;
        }
        else
        {
            // Varias fotos: subirlas sin publicar y adjuntarlas a una sola publicacion del muro.
            var feed = new Dictionary<string, string> { ["message"] = req.Texto };
            for (var i = 0; i < medios.Count; i++)
            {
                var (url, err) = MetaPublish.Url(_links, medios[i], pasos);
                if (err is not null) { return MetaPublish.Fail(0, err, kind: null); }
                var foto = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/photos"),
                    new Dictionary<string, string> { ["url"] = url!, ["published"] = "false" });
                var fbid = foto.Ok ? foto.Str("id") : null;
                if (fbid is null) { return MetaPublish.FailMeta(0, foto, $"Foto {i + 1} de {medios.Count} ({medios[i].FileName})"); }
                feed[$"attached_media[{i}]"] = $"{{\"media_fbid\":\"{fbid}\"}}";
            }
            res = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/feed"), feed);
            postId = res.Ok ? res.Str("id") : null;
        }

        if (!res.Ok || postId is null)
        {
            return res.Ok ? MetaPublish.Fail(0, "Meta no devolvio el id de la publicacion.") : MetaPublish.FailMeta(0, res, "Facebook");
        }
        var permalink = await PermalinkAsync(pasos, v, postId);
        return new MarketingPublishResult(true, 1, new[] { postId }, null, Permalink: permalink);
    }

    private async Task<MarketingPublishResult> HistoriasAsync(MarketingPublishRequest req, MetaPasos pasos, string page, string v)
    {
        var partes = req.PartesYaPublicadas;
        var ids = new List<string>();
        for (var i = partes; i < req.Medios.Count; i++)
        {
            var m = req.Medios[i];
            var ctx = $"Historia {i + 1} de {req.Medios.Count} ({m.FileName})";
            var (url, err) = MetaPublish.Url(_links, m, pasos);
            if (err is not null) { return MetaPublish.Fail(partes, err, kind: null, ids); }

            string? storyId;
            if (MetaPublish.EsVideo(m))
            {
                var start = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/video_stories"),
                    new Dictionary<string, string> { ["upload_phase"] = "start" });
                var videoId = start.Ok ? start.Str("video_id") : null;
                var uploadUrl = start.Ok ? start.Str("upload_url") : null;
                if (videoId is null || uploadUrl is null) { return MetaPublish.FailMeta(partes, start, ctx + " (inicio)", ids); }
                var subida = await pasos.SendAsync("POST", uploadUrl, headers: new Dictionary<string, string> { ["file_url"] = url! });
                if (!subida.Ok) { return MetaPublish.FailMeta(partes, subida, ctx + " (subida)", ids); }
                var fin = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/video_stories"),
                    new Dictionary<string, string> { ["upload_phase"] = "finish", ["video_id"] = videoId });
                if (!fin.Ok) { return MetaPublish.FailMeta(partes, fin, ctx, ids); }
                storyId = fin.Str("post_id") ?? videoId;
            }
            else
            {
                var foto = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/photos"),
                    new Dictionary<string, string> { ["url"] = url!, ["published"] = "false" });
                var photoId = foto.Ok ? foto.Str("id") : null;
                if (photoId is null) { return MetaPublish.FailMeta(partes, foto, ctx + " (foto)", ids); }
                var story = await pasos.SendAsync("POST", MetaGraph.Path(v, $"{page}/photo_stories"),
                    new Dictionary<string, string> { ["photo_id"] = photoId });
                if (!story.Ok) { return MetaPublish.FailMeta(partes, story, ctx, ids); }
                storyId = story.Str("post_id") ?? photoId;
            }
            partes++;
            ids.Add(storyId);
        }
        return new MarketingPublishResult(true, partes, ids, null);
    }

    /// <summary>Enlace publico de la publicacion (best-effort: si falla, la publicacion igual salio).</summary>
    private static async Task<string?> PermalinkAsync(MetaPasos pasos, string v, string id)
    {
        if (pasos.Simulando) { return null; }
        var r = await pasos.SendAsync("GET", MetaGraph.Path(v, id), new Dictionary<string, string> { ["fields"] = "permalink_url" });
        return r.Ok ? MetaPublish.Absoluta(r.Str("permalink_url")) : null;
    }
}
