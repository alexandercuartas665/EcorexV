using Ecorex.Application.Storage;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Publica en TikTok con la Content Posting API v2 (ADR-0229), con la cuenta conectada de la publicacion.
/// - Antes de publicar consulta creator_info (TikTok lo exige): la cuenta puede publicar y la privacidad elegida
///   sigue permitida; las interacciones que la cuenta tiene apagadas se mandan apagadas.
/// - Video (uno): FILE_UPLOAD, ECOREX sube el archivo por trozos (PUT al upload_url que da TikTok), sin depender de
///   que TikTok descargue de nuestro dominio. Directo = /video/init con post_info; borrador = /inbox/video/init.
/// - Fotos (1 a 35, JPEG/WebP): /content/init con PULL_FROM_URL desde la ruta publica /mk/ (TikTok exige verificar
///   ese prefijo en la app). Directo = DIRECT_POST; borrador = MEDIA_UPLOAD.
/// - Despues sondea /status/fetch hasta PUBLISH_COMPLETE, SEND_TO_USER_INBOX o FAILED (max ~4 min, por debajo del
///   StaleAfter de la cola). Si TikTok sigue procesando, se da por enviada con nota (no se repite: no duplica).
/// Simulacro: anota cada llamada (sin token) y no sube ni publica nada.
/// ADR-0255: con una app de TikTok API for Business la cuenta es de empresa y todo va a business-api.tiktok.com:
/// /business/video/settings/ en vez de creator_info, video y fotos por URL publica /mk/ (prefijo verificado en la
/// app), /business/video/publish/ (siempre en publico; upload_to_draft = borrador), /business/photo/publish/
/// (privacidad elegida; is_draft = borrador) y sondeo de /business/publish/status/.
/// </summary>
public sealed class TikTokPublisher : IMarketingChannelPublisher
{
    public static readonly TimeSpan IntervaloSondeo = TimeSpan.FromSeconds(10);
    public const int MaxSondeos = 24;

    private readonly ITikTokConnectionService _conexiones;
    private readonly ITikTokApiClient _api;
    private readonly INotifyLinkBuilder _links;
    private readonly IFileStorageService _files;

    public TikTokPublisher(ITikTokConnectionService conexiones, ITikTokApiClient api, INotifyLinkBuilder links, IFileStorageService files)
    {
        _conexiones = conexiones;
        _api = api;
        _links = links;
        _files = files;
    }

    /// <summary>Espera entre sondeos (reemplazable en pruebas).</summary>
    public Func<TimeSpan, CancellationToken, Task> Esperar { get; set; } = (t, ct) => Task.Delay(t, ct);

    public MarketingChannel Channel => MarketingChannel.TikTok;

    public async Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
    {
        var partes = request.PartesYaPublicadas;
        if (partes >= 1)
        {
            // Ya salio en un intento anterior: no se repite.
            return new MarketingPublishResult(true, 1, Array.Empty<string>(), null);
        }
        if (request.TikTokConnectionId is not Guid connId)
        {
            return MetaPublish.Fail(partes, "La publicacion no tiene cuenta de TikTok.");
        }
        var opciones = TikTokOpciones.Parse(request.OpcionesCanal);
        if (opciones is null) { return MetaPublish.Fail(partes, "Faltan las opciones de TikTok (privacidad y demas): reprograma la publicacion."); }

        var (canal, error) = await _conexiones.ResolverAsync(connId, ct);
        if (canal is null)
        {
            // Sin acceso vigente nada de esta cuenta puede salir: se pausa hasta que alguien reconecte.
            return MetaPublish.Fail(partes, error ?? "La cuenta de TikTok no esta conectada.", PublishErrorKind.Bloqueante);
        }

        var log = new List<string>();
        var r = canal.Negocios
            ? await PublicarNegociosAsync(request, opciones, canal, log, ct)
            : await PublicarAsync(request, opciones, canal, log, ct);
        return request.Simular ? r with { Detalle = string.Join("\n", log) } : r;
    }

    private async Task<MarketingPublishResult> PublicarAsync(MarketingPublishRequest req, TikTokOpciones op, TikTokCanal canal,
        List<string> log, CancellationToken ct)
    {
        // 1) creator_info: obligatorio antes de publicar.
        var infoRaw = await Send(req.Simular, log, new TikTokRequest("POST", TikTokApi.CreatorInfoUrl, canal.AccessToken, "{}"), ct);
        var info = req.Simular && !infoRaw.Ok ? null : TikTokConnectionService.LeerCreatorInfo(infoRaw);
        if (info?.Error is not null && !req.Simular)
        {
            return Falla(infoRaw, info.Error);
        }
        var invalida = op.Validar(info is { Error: null } ? info : null);
        if (invalida is not null) { return MetaPublish.Fail(0, invalida); }

        var medios = req.Medios;
        var esFoto = medios.Count > 0 && medios.All(m => m.Kind == MarketingAssetKind.Imagen);
        TikTokResult init;
        if (esFoto)
        {
            var urls = new List<string>();
            foreach (var m in medios)
            {
                var url = _links.ToAbsoluteUrl(MarketingService.PublicMediaPath(m.FileId, m.FileName));
                var urlError = WhatsAppStatusPublisher.ValidarUrlPublica(url, "TikTok");
                if (urlError is not null)
                {
                    if (!req.Simular) { return MetaPublish.Fail(0, urlError); }
                    log.Add("OJO: " + urlError);
                }
                urls.Add(url ?? MarketingService.PublicMediaPath(m.FileId, m.FileName));
            }
            init = await Send(req.Simular, log, new TikTokRequest("POST", TikTokApi.ContentInitUrl, canal.AccessToken,
                TikTokApi.Json(CuerpoFotos(req.Texto, op, info, urls))), ct);
        }
        else
        {
            if (medios.Count != 1) { return MetaPublish.Fail(0, "TikTok publica un video, o de 1 a 35 fotos (sin mezclar)."); }
            var (res, err) = await VideoAsync(req, op, info, canal, medios[0], log, ct);
            if (err is not null) { return err; }
            init = res!;
        }
        if (!init.Ok) { return Falla(init, "TikTok no acepto la publicacion"); }
        var publishId = init.Data("publish_id");
        if (string.IsNullOrWhiteSpace(publishId)) { return MetaPublish.Fail(0, "TikTok no devolvio el id de la publicacion.", PublishErrorKind.Transitorio); }

        // 3) Sondeo del estado.
        var ids = new List<string> { publishId };
        for (var i = 0; i < MaxSondeos; i++)
        {
            if (!req.Simular) { await Esperar(IntervaloSondeo, ct); }
            var st = await Send(req.Simular, log, new TikTokRequest("POST", TikTokApi.StatusUrl, canal.AccessToken,
                TikTokApi.Json(new { publish_id = publishId })), ct);
            if (!st.Ok)
            {
                // El sondeo fallo pero la publicacion ya se envio: no se reintenta (duplicaria).
                return new MarketingPublishResult(true, 1, ids, null,
                    Detalle: "TikTok recibio la publicacion pero no se pudo confirmar su estado: " + st.Describe() + ". Revisala en la app.");
            }
            var status = st.Data("status");
            switch (status)
            {
                case "PUBLISH_COMPLETE":
                    var postIds = TikTokApi.DataList(st.Body, "publicaly_available_post_id");
                    ids.AddRange(postIds);
                    var link = TikTokApi.Permalink(canal.Conexion.Username, postIds.FirstOrDefault(), esFoto);
                    return new MarketingPublishResult(true, 1, ids, null, Permalink: link,
                        Detalle: link is null ? "Publicada en TikTok (el enlace aparece cuando TikTok la hace publica tras su revision)." : null);
                case "SEND_TO_USER_INBOX":
                    return new MarketingPublishResult(true, 1, ids, null,
                        Detalle: "Enviada a los borradores de TikTok: el creador la termina y publica desde la app.");
                case "FAILED":
                    var motivo = st.Data("fail_reason");
                    var kind = TikTokErrorPolicy.Clasificar(motivo, 200);
                    return MetaPublish.Fail(0, "TikTok no publico: " + (TikTokErrorPolicy.Traducir(motivo) ?? motivo ?? "fallo sin motivo"), kind, ids);
            }
            if (req.Simular) { break; }
        }
        return new MarketingPublishResult(true, 1, ids, null,
            Detalle: "TikTok sigue procesando la publicacion; aparecera en la cuenta en unos minutos.");
    }

    /// <summary>
    /// ADR-0255: publicacion con la API para negocios. TikTok descarga los medios de la ruta publica /mk/ (el prefijo
    /// debe estar verificado en la app); los videos no aceptan privacidad (salen en publico) salvo como borrador.
    /// </summary>
    private async Task<MarketingPublishResult> PublicarNegociosAsync(MarketingPublishRequest req, TikTokOpciones op, TikTokCanal canal,
        List<string> log, CancellationToken ct)
    {
        var businessId = canal.Conexion.OpenId;
        var auth = TikTokApi.BizAuth(canal.AccessToken);

        // 1) Lo que la cuenta permite (privacidades, interacciones apagadas).
        var infoRaw = await Send(req.Simular, log, TikTokConnectionService.CreatorInfoRequest(canal), ct);
        var info = req.Simular && !infoRaw.Ok ? null : TikTokConnectionService.LeerCreatorInfo(infoRaw);
        if (info?.Error is not null && !req.Simular) { return Falla(infoRaw, info.Error); }

        var medios = req.Medios;
        var esFoto = medios.Count > 0 && medios.All(m => m.Kind == MarketingAssetKind.Imagen);
        if (!esFoto && (medios.Count != 1 || medios[0].Kind != MarketingAssetKind.Video))
        {
            return MetaPublish.Fail(0, "TikTok publica un video, o de 1 a 35 fotos (sin mezclar).");
        }
        if (!esFoto && !op.Borrador && op.Privacidad != "PUBLIC_TO_EVERYONE")
        {
            return MetaPublish.Fail(0, "Con la app de TikTok para empresas los videos se publican en publico: elige \"Todos\" o envialo a borradores.");
        }
        var invalida = op.Validar(info is { Error: null } ? info : null);
        if (invalida is not null) { return MetaPublish.Fail(0, invalida); }

        var urls = new List<string>();
        foreach (var m in medios)
        {
            var url = _links.ToAbsoluteUrl(MarketingService.PublicMediaPath(m.FileId, m.FileName));
            var urlError = WhatsAppStatusPublisher.ValidarUrlPublica(url, "TikTok");
            if (urlError is not null)
            {
                if (!req.Simular) { return MetaPublish.Fail(0, urlError); }
                log.Add("OJO: " + urlError);
            }
            urls.Add(url ?? MarketingService.PublicMediaPath(m.FileId, m.FileName));
        }

        var comentariosApagados = !op.PermitirComentarios || info?.ComentariosApagados == true;
        TikTokRequest publicar = esFoto
            ? new TikTokRequest("POST", TikTokApi.BizPhotoPublishUrl, JsonBody: TikTokApi.Json(new
            {
                business_id = businessId,
                photo_images = urls,
                photo_cover_index = 0,
                post_info = new
                {
                    // TikTok la exige aun en borrador (ahi la ignora).
                    privacy_level = op.Borrador ? (op.Privacidad ?? "SELF_ONLY") : op.Privacidad,
                    title = Clip(PrimeraLinea(req.Texto), 90),
                    caption = Clip(req.Texto, 4000),
                    auto_add_music = true,
                    is_brand_organic = op.Divulgar && op.MarcaPropia,
                    is_branded_content = op.Divulgar && op.ContenidoDeMarca,
                    is_draft = op.Borrador,
                    disable_comment = comentariosApagados,
                    is_ai_generated = op.ContenidoIa
                }
            }), Headers: auth)
            : new TikTokRequest("POST", TikTokApi.BizVideoPublishUrl, JsonBody: TikTokApi.Json(new
            {
                business_id = businessId,
                video_url = urls[0],
                post_info = new
                {
                    caption = Clip(req.Texto, 2200),
                    is_brand_organic = op.Divulgar && op.MarcaPropia,
                    is_branded_content = op.Divulgar && op.ContenidoDeMarca,
                    disable_comment = comentariosApagados,
                    disable_duet = !op.PermitirDuo || info?.DuoApagado == true,
                    disable_stitch = !op.PermitirStitch || info?.StitchApagado == true,
                    is_ai_generated = op.ContenidoIa,
                    upload_to_draft = op.Borrador
                }
            }), Headers: auth);
        var init = await Send(req.Simular, log, publicar, ct);
        if (!init.Ok) { return Falla(init, "TikTok no acepto la publicacion"); }
        var shareId = init.Data("share_id");
        if (string.IsNullOrWhiteSpace(shareId)) { return MetaPublish.Fail(0, "TikTok no devolvio el id de la publicacion.", PublishErrorKind.Transitorio); }

        // 2) Sondeo del estado.
        var ids = new List<string> { shareId };
        for (var i = 0; i < MaxSondeos; i++)
        {
            if (!req.Simular) { await Esperar(IntervaloSondeo, ct); }
            var st = await Send(req.Simular, log, new TikTokRequest("GET", TikTokApi.BizStatusUrl(businessId, shareId), Headers: auth), ct);
            if (!st.Ok)
            {
                return new MarketingPublishResult(true, 1, ids, null,
                    Detalle: "TikTok recibio la publicacion pero no se pudo confirmar su estado: " + st.Describe() + ". Revisala en la app.");
            }
            switch (st.Data("status"))
            {
                case "PUBLISH_COMPLETE":
                    var postIds = TikTokApi.DataList(st.Body, "post_ids");
                    ids.AddRange(postIds);
                    var link = TikTokApi.Permalink(canal.Conexion.Username, postIds.FirstOrDefault(), esFoto);
                    return new MarketingPublishResult(true, 1, ids, null, Permalink: link,
                        Detalle: link is null ? "Publicada en TikTok (el enlace aparece cuando TikTok entrega el id, hasta 3 minutos despues)." : null);
                case "SEND_TO_USER_INBOX":
                    return new MarketingPublishResult(true, 1, ids, null,
                        Detalle: "Enviada a los borradores de TikTok: el creador la termina y publica desde la app.");
                case "FAILED":
                    var motivo = st.Data("reason");
                    var kind = TikTokErrorPolicy.Clasificar(motivo, 200);
                    return MetaPublish.Fail(0, "TikTok no publico: " + (TikTokErrorPolicy.Traducir(motivo) ?? motivo ?? "fallo sin motivo"), kind, ids);
            }
            if (req.Simular) { break; }
        }
        return new MarketingPublishResult(true, 1, ids, null,
            Detalle: "TikTok sigue procesando la publicacion; aparecera en la cuenta en unos minutos.");
    }

    /// <summary>Video por FILE_UPLOAD: init (directo o borrador) y subida por trozos. Devuelve el resultado del init.</summary>
    private async Task<(TikTokResult? Init, MarketingPublishResult? Error)> VideoAsync(MarketingPublishRequest req, TikTokOpciones op,
        TikTokCreatorInfoDto? info, TikTokCanal canal, MarketingPublishItem m, List<string> log, CancellationToken ct)
    {
        if (m.Kind != MarketingAssetKind.Video) { return (null, MetaPublish.Fail(0, "TikTok publica un video, o de 1 a 35 fotos (sin mezclar).")); }
        var size = m.SizeBytes;
        var (chunk, total) = TikTokApi.PlanTrozos(size);
        if (total == 0) { return (null, MetaPublish.Fail(0, $"\"{m.FileName}\" esta vacio.")); }
        var source = new { source = "FILE_UPLOAD", video_size = size, chunk_size = chunk, total_chunk_count = total };
        object cuerpo = op.Borrador
            ? new { source_info = source }
            : new { post_info = PostInfoVideo(req.Texto, op, info), source_info = source };
        var init = await Send(req.Simular, log, new TikTokRequest("POST",
            op.Borrador ? TikTokApi.InboxVideoInitUrl : TikTokApi.VideoInitUrl, canal.AccessToken, TikTokApi.Json(cuerpo)), ct);
        if (!init.Ok) { return (init, null); }
        var uploadUrl = init.Data("upload_url");
        if (string.IsNullOrWhiteSpace(uploadUrl)) { return (null, MetaPublish.Fail(0, "TikTok no devolvio la direccion de subida.", PublishErrorKind.Transitorio)); }

        var mime = TikTokApi.MimeVideo(m.FileName);
        if (req.Simular)
        {
            for (var i = 0; i < total; i++)
            {
                var (d, h) = TikTokApi.RangoTrozo(size, chunk, total, i);
                log.Add($"PUT upload_url headers {{Content-Type={mime}, Content-Range=bytes {d}-{h}/{size}}}");
            }
            return (init, null);
        }

        var file = await _files.OpenReadAsync(m.FileId, ct);
        if (file is null) { return (null, MetaPublish.Fail(0, $"No se pudo leer \"{m.FileName}\" del almacenamiento.")); }
        await using (file.Content)
        {
            for (var i = 0; i < total; i++)
            {
                var (desde, hasta) = TikTokApi.RangoTrozo(size, chunk, total, i);
                var buffer = new byte[hasta - desde + 1];
                var leidos = 0;
                while (leidos < buffer.Length)
                {
                    var n = await file.Content.ReadAsync(buffer.AsMemory(leidos), ct);
                    if (n == 0) { break; }
                    leidos += n;
                }
                if (leidos != buffer.Length)
                {
                    return (null, MetaPublish.Fail(0, $"\"{m.FileName}\" es mas corto de lo registrado ({size} bytes): vuelve a subirlo a la Biblioteca."));
                }
                var put = await _api.SendAsync(new TikTokRequest("PUT", uploadUrl, Bytes: buffer, Headers: new Dictionary<string, string>
                {
                    ["Content-Type"] = mime,
                    ["Content-Range"] = $"bytes {desde}-{hasta}/{size}"
                }), ct);
                if (!put.Ok)
                {
                    var kind = put.HttpStatus is 0 or >= 500 or 403 ? PublishErrorKind.Transitorio : PublishErrorKind.Contenido;
                    return (null, MetaPublish.Fail(0, $"Fallo la subida del trozo {i + 1} de {total} a TikTok: {put.Describe()}", kind));
                }
            }
        }
        return (init, null);
    }

    private static object PostInfoVideo(string texto, TikTokOpciones op, TikTokCreatorInfoDto? info) => new
    {
        title = Clip(texto, 2200),
        privacy_level = op.Privacidad,
        disable_comment = !op.PermitirComentarios || info?.ComentariosApagados == true,
        disable_duet = !op.PermitirDuo || info?.DuoApagado == true,
        disable_stitch = !op.PermitirStitch || info?.StitchApagado == true,
        brand_content_toggle = op.Divulgar && op.ContenidoDeMarca,
        brand_organic_toggle = op.Divulgar && op.MarcaPropia,
        is_aigc = op.ContenidoIa
    };

    private static object CuerpoFotos(string texto, TikTokOpciones op, TikTokCreatorInfoDto? info, IReadOnlyList<string> urls)
    {
        var titulo = Clip(PrimeraLinea(texto), 90);
        var source = new { source = "PULL_FROM_URL", photo_cover_index = 0, photo_images = urls };
        if (op.Borrador)
        {
            return new { media_type = "PHOTO", post_mode = "MEDIA_UPLOAD", post_info = new { title = titulo, description = Clip(texto, 4000) }, source_info = source };
        }
        return new
        {
            media_type = "PHOTO",
            post_mode = "DIRECT_POST",
            post_info = new
            {
                title = titulo,
                description = Clip(texto, 4000),
                privacy_level = op.Privacidad,
                disable_comment = !op.PermitirComentarios || info?.ComentariosApagados == true,
                auto_add_music = true,
                brand_content_toggle = op.Divulgar && op.ContenidoDeMarca,
                brand_organic_toggle = op.Divulgar && op.MarcaPropia
            },
            source_info = source
        };
    }

    /// <summary>Envia la llamada o, en simulacro, la anota (sin token) y devuelve una respuesta ficticia.</summary>
    private async Task<TikTokResult> Send(bool simular, List<string> log, TikTokRequest req, CancellationToken ct)
    {
        if (!simular) { return await _api.SendAsync(req, ct); }
        var ruta = req.Url.StartsWith(TikTokApi.ApiHost, StringComparison.Ordinal) ? req.Url[TikTokApi.ApiHost.Length..]
            : req.Url.StartsWith(TikTokApi.BizHost, StringComparison.Ordinal) ? req.Url[TikTokApi.BizHost.Length..] : req.Url;
        var cuerpo = req.JsonBody is null or "{}" ? string.Empty : " " + (req.JsonBody.Length > 400 ? req.JsonBody[..400] + "..." : req.JsonBody);
        log.Add($"{req.Method} {ruta}{cuerpo}");
        var body = ruta.Contains("creator_info", StringComparison.Ordinal) || ruta.Contains("video/settings", StringComparison.Ordinal)
            ? "{\"data\":{\"creator_nickname\":\"(simulacro)\",\"privacy_level_options\":[]},\"error\":{\"code\":\"ok\"}}"
            : ruta.Contains("status", StringComparison.Ordinal)
                ? "{\"data\":{\"status\":\"PROCESSING_UPLOAD\"},\"error\":{\"code\":\"ok\"}}"
                : "{\"data\":{\"publish_id\":\"sim-1\",\"share_id\":\"sim-1\",\"upload_url\":\"https://open-upload.tiktokapis.com/sim\"},\"error\":{\"code\":\"ok\"}}";
        return new TikTokResult(true, 200, body);
    }

    private static MarketingPublishResult Falla(TikTokResult r, string contexto)
    {
        var kind = TikTokErrorPolicy.Clasificar(r.ErrorCode, r.HttpStatus);
        var explicado = TikTokErrorPolicy.Traducir(r.ErrorCode);
        var msg = explicado is null ? $"{contexto}: {r.Describe()}" : $"{explicado} ({r.ErrorCode})";
        return MetaPublish.Fail(0, msg, kind);
    }

    private static string PrimeraLinea(string texto)
    {
        var t = (texto ?? string.Empty).Trim();
        var i = t.IndexOfAny(['\n', '\r']);
        return i < 0 ? t : t[..i].Trim();
    }

    /// <summary>Recorta a N caracteres sin partir un par sustituto (emoji).</summary>
    internal static string Clip(string? s, int max)
    {
        var t = s ?? string.Empty;
        if (t.Length <= max) { return t; }
        var cut = max;
        if (char.IsHighSurrogate(t[cut - 1])) { cut--; }
        return t[..cut];
    }
}
