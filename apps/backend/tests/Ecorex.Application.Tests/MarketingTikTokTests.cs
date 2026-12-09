using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0229: reglas de TikTok (errores, trozos de subida, opciones exigidas por TikTok, validacion por canal) y el
/// publicador (llamadas exactas a la Content Posting API con un cliente falso, borrador, simulacro y sondeo).
/// </summary>
public sealed class MarketingTikTokTests
{
    // ------------------------------------------------------------------ TikTokErrorPolicy

    [Theory]
    [InlineData("access_token_invalid", 401, PublishErrorKind.Bloqueante)]
    [InlineData("scope_not_authorized", 401, PublishErrorKind.Bloqueante)]
    [InlineData("spam_risk_too_many_posts", 200, PublishErrorKind.Bloqueante)]
    [InlineData("spam_risk_user_banned_from_posting", 200, PublishErrorKind.Bloqueante)]
    [InlineData("reached_active_user_cap", 200, PublishErrorKind.Bloqueante)]
    [InlineData("auth_removed", 200, PublishErrorKind.Bloqueante)]
    [InlineData("rate_limit_exceeded", 429, PublishErrorKind.Transitorio)]
    [InlineData("internal_error", 500, PublishErrorKind.Transitorio)]
    [InlineData("internal", 200, PublishErrorKind.Transitorio)]
    [InlineData("invalid_param", 400, PublishErrorKind.Contenido)]
    [InlineData("url_ownership_unverified", 403, PublishErrorKind.Contenido)]
    [InlineData("unaudited_client_can_only_post_to_private_accounts", 403, PublishErrorKind.Contenido)]
    [InlineData("duration_check_failed", 200, PublishErrorKind.Contenido)]
    [InlineData(null, 0, PublishErrorKind.Transitorio)]
    [InlineData(null, 503, PublishErrorKind.Transitorio)]
    [InlineData(null, 400, PublishErrorKind.Contenido)]
    public void Clasificar(string? code, int http, PublishErrorKind esperado)
        => Assert.Equal(esperado, TikTokErrorPolicy.Clasificar(code, http));

    [Fact]
    public void Traducir_explica_los_codigos_comunes()
    {
        Assert.Contains("auditada", TikTokErrorPolicy.Traducir("unaudited_client_can_only_post_to_private_accounts"));
        Assert.Contains("/mk/", TikTokErrorPolicy.Traducir("url_ownership_unverified"));
        Assert.Null(TikTokErrorPolicy.Traducir("codigo_raro"));
    }

    // ------------------------------------------------------------------ utilidades puras

    [Theory]
    [InlineData(1_000_000L, 1_000_000L, 1)]
    [InlineData(64L * 1024 * 1024, 64L * 1024 * 1024, 1)]
    [InlineData(100L * 1024 * 1024, 32L * 1024 * 1024, 3)]
    [InlineData(64L * 1024 * 1024 + 1, 32L * 1024 * 1024, 2)]
    public void PlanTrozos(long size, long chunk, int total)
    {
        var (c, t) = TikTokApi.PlanTrozos(size);
        Assert.Equal(chunk, c);
        Assert.Equal(total, t);
        // El ultimo trozo llega hasta el final y no pasa de 128 MB.
        var (desde, hasta) = TikTokApi.RangoTrozo(size, c, t, t - 1);
        Assert.Equal(size - 1, hasta);
        Assert.True(hasta - desde + 1 <= 128L * 1024 * 1024);
    }

    [Fact]
    public void ParseError_api_oauth_y_ok()
    {
        Assert.Equal(("spam_risk_too_many_posts", "demasiadas"),
            TikTokApi.ParseError("{\"data\":{},\"error\":{\"code\":\"spam_risk_too_many_posts\",\"message\":\"demasiadas\"}}"));
        Assert.Equal((null, null), TikTokApi.ParseError("{\"data\":{\"publish_id\":\"p1\"},\"error\":{\"code\":\"ok\",\"message\":\"\"}}"));
        Assert.Equal(("invalid_grant", "vencido"), TikTokApi.ParseError("{\"error\":\"invalid_grant\",\"error_description\":\"vencido\"}"));
        Assert.Equal((null, null), TikTokApi.ParseError("no es json"));
    }

    [Fact]
    public void Permalink_solo_con_usuario_e_id_numerico()
    {
        Assert.Equal("https://www.tiktok.com/@marca/video/7300000000000000001", TikTokApi.Permalink("@marca", "7300000000000000001", false));
        Assert.Equal("https://www.tiktok.com/@marca/photo/123", TikTokApi.Permalink("marca", "123", true));
        Assert.Null(TikTokApi.Permalink(null, "123", false));
        Assert.Null(TikTokApi.Permalink("marca", "abc", false));
    }

    // ------------------------------------------------------------------ opciones exigidas por TikTok

    private static readonly TikTokCreatorInfoDto InfoPublica = new("Marca", "marca", null,
        new[] { "PUBLIC_TO_EVERYONE", "MUTUAL_FOLLOW_FRIENDS", "SELF_ONLY" }, false, false, false, 180, null);

    [Fact]
    public void Opciones_exigen_privacidad_sin_valor_por_defecto()
        => Assert.Contains("quien puede ver", new TikTokOpciones(null).Validar(InfoPublica));

    [Fact]
    public void Opciones_privacidad_debe_estar_permitida_por_la_cuenta()
        => Assert.Contains("no permite", new TikTokOpciones("FOLLOWER_OF_CREATOR").Validar(InfoPublica));

    [Fact]
    public void Opciones_divulgacion_exige_tipo_y_marca_no_privada()
    {
        Assert.Contains("divulgacion", new TikTokOpciones("PUBLIC_TO_EVERYONE", Divulgar: true).Validar(InfoPublica));
        Assert.Contains("no puede ser privado", new TikTokOpciones("SELF_ONLY", Divulgar: true, ContenidoDeMarca: true).Validar(InfoPublica));
        Assert.Null(new TikTokOpciones("SELF_ONLY", Divulgar: true, MarcaPropia: true).Validar(InfoPublica));
    }

    [Fact]
    public void Opciones_borrador_no_pide_privacidad()
        => Assert.Null(new TikTokOpciones(null, Borrador: true).Validar(InfoPublica));

    [Fact]
    public void Opciones_json_ida_y_vuelta()
    {
        var o = new TikTokOpciones("SELF_ONLY", PermitirComentarios: true, Divulgar: true, MarcaPropia: true, ContenidoIa: true);
        Assert.Equal(o, TikTokOpciones.Parse(o.ToJson()));
        Assert.Null(TikTokOpciones.Parse("{roto"));
        Assert.Null(TikTokOpciones.Parse(null));
    }

    // ------------------------------------------------------------------ validacion por canal

    private static MarketingPublishItem Img(string name = "a.jpg", long size = 1000) => new(MarketingAssetKind.Imagen, Guid.NewGuid(), name, "image/jpeg", size);
    private static MarketingPublishItem Vid(string name = "v.mp4", long size = 1000) => new(MarketingAssetKind.Video, Guid.NewGuid(), name, "video/mp4", size);

    [Fact]
    public void TikTok_esta_disponible_y_usa_conexion()
    {
        Assert.True(MarketingRules.CanalDisponible(MarketingChannel.TikTok));
        Assert.True(MarketingRules.UsaConexion(MarketingChannel.TikTok));
        Assert.False(MarketingRules.EsMeta(MarketingChannel.TikTok));
    }

    [Fact]
    public void TikTok_valida_medios()
    {
        Assert.Contains("solo texto", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "hola", Array.Empty<MarketingPublishItem>()));
        Assert.Contains("JPG o WebP", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "x", new[] { Img("a.png") }));
        Assert.Contains("sin mezclar", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "x", new[] { Vid(), Img() }));
        Assert.Contains("20 MB", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "x", new[] { Img(size: 21L * 1024 * 1024) }));
        Assert.Contains("35", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "x", Enumerable.Range(0, 36).Select(_ => Img()).ToList()));
        Assert.Contains("2200", MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, new string('a', 2201), new[] { Vid() }));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, "x", new[] { Vid("v.mov") }));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.TikTok, new string('a', 3000), new[] { Img(), Img("b.webp") }));
    }

    // ------------------------------------------------------------------ publicador

    private const string InfoOk = "{\"data\":{\"creator_nickname\":\"Marca\",\"creator_username\":\"marca\",\"privacy_level_options\":[\"PUBLIC_TO_EVERYONE\",\"SELF_ONLY\"],\"comment_disabled\":true,\"duet_disabled\":false,\"stitch_disabled\":false,\"max_video_post_duration_sec\":600},\"error\":{\"code\":\"ok\"}}";
    private const string InitOk = "{\"data\":{\"publish_id\":\"v_pub_1\",\"upload_url\":\"https://open-upload.tiktokapis.com/video/?upload_id=1\"},\"error\":{\"code\":\"ok\"}}";
    private const string Completo = "{\"data\":{\"status\":\"PUBLISH_COMPLETE\",\"publicaly_available_post_id\":[7300000000000000001]},\"error\":{\"code\":\"ok\"}}";

    private static string Ok(string data) => "{\"data\":" + data + ",\"error\":{\"code\":\"ok\"}}";

    private static (TikTokPublisher Pub, FakeApi Api) Publisher(Func<TikTokRequest, TikTokResult> responder, bool conexion = true,
        MemFiles? files = null)
    {
        var api = new FakeApi(responder);
        var conn = new MarketingTikTokConnection { OpenId = "open-1", DisplayName = "Marca", Username = "marca" };
        var pub = new TikTokPublisher(new FakeConexiones(conexion ? new TikTokCanal(conn, "tok-secreto") : null), api,
            new Links("https://app.test"), files ?? new MemFiles())
        {
            Esperar = (_, _) => Task.CompletedTask
        };
        return (pub, api);
    }

    private static TikTokResult Por(TikTokRequest r, string? status = null)
    {
        if (r.Url.Contains("creator_info", StringComparison.Ordinal)) { return new(true, 200, InfoOk); }
        if (r.Url.Contains("/init/", StringComparison.Ordinal)) { return new(true, 200, InitOk); }
        if (r.Url.Contains("status/fetch", StringComparison.Ordinal)) { return new(true, 200, status ?? Completo); }
        if (r.Method == "PUT") { return new(true, 201, string.Empty); }
        return new(false, 404, null, "not_found", "no esperado");
    }

    private static MarketingPublishRequest Req(IReadOnlyList<MarketingPublishItem> medios, TikTokOpciones op, bool simular = false, int partes = 0)
        => new(Guid.NewGuid(), MarketingChannel.TikTok, null, "Nuevo producto\nVen a conocerlo #marca", null, medios, partes,
            Simular: simular, TikTokConnectionId: Guid.NewGuid(), OpcionesCanal: op.ToJson());

    [Fact]
    public async Task Video_directo_sube_por_trozos_y_confirma()
    {
        var files = new MemFiles();
        var bytes = new byte[3000];
        var fileId = files.Add("promo.mp4", bytes);
        var (pub, api) = Publisher(r => Por(r), files: files);
        var video = new MarketingPublishItem(MarketingAssetKind.Video, fileId, "promo.mp4", "video/mp4", bytes.Length);

        var r = await pub.PublishAsync(Req(new[] { video }, new TikTokOpciones("SELF_ONLY", PermitirComentarios: true, PermitirDuo: true)));

        Assert.True(r.Ok, r.Error);
        Assert.Equal("https://www.tiktok.com/@marca/video/7300000000000000001", r.Permalink);
        Assert.Contains("v_pub_1", r.ExternalIds);
        Assert.Equal(new[] { "POST creator_info", "POST video/init", "PUT", "POST status" }, api.Resumen());
        var init = api.Calls[1];
        Assert.Equal("tok-secreto", init.AccessToken);
        Assert.Contains("\"privacy_level\":\"SELF_ONLY\"", init.JsonBody);
        // La cuenta tiene los comentarios apagados: se mandan apagados aunque el usuario los permita.
        Assert.Contains("\"disable_comment\":true", init.JsonBody);
        Assert.Contains("\"disable_duet\":false", init.JsonBody);
        Assert.Contains("\"source\":\"FILE_UPLOAD\"", init.JsonBody);
        Assert.Contains("\"video_size\":3000", init.JsonBody);
        var put = api.Calls[2];
        Assert.Equal("bytes 0-2999/3000", put.Headers!["Content-Range"]);
        Assert.Equal(3000, put.Bytes!.Length);
    }

    [Fact]
    public async Task Fotos_directas_por_url_publica()
    {
        var (pub, api) = Publisher(r => Por(r));
        var r = await pub.PublishAsync(Req(new[] { Img("a.jpg"), Img("b.webp") }, new TikTokOpciones("PUBLIC_TO_EVERYONE")));

        Assert.True(r.Ok, r.Error);
        Assert.Equal("https://www.tiktok.com/@marca/photo/7300000000000000001", r.Permalink);
        var init = api.Calls.Single(c => c.Url == TikTokApi.ContentInitUrl);
        Assert.Contains("\"media_type\":\"PHOTO\"", init.JsonBody);
        Assert.Contains("\"post_mode\":\"DIRECT_POST\"", init.JsonBody);
        Assert.Contains("\"source\":\"PULL_FROM_URL\"", init.JsonBody);
        Assert.Contains("https://app.test/mk/", init.JsonBody);
        Assert.Contains("\"title\":\"Nuevo producto\"", init.JsonBody);
        Assert.DoesNotContain(api.Calls, c => c.Method == "PUT");
    }

    [Fact]
    public async Task Video_borrador_va_a_la_bandeja_sin_post_info()
    {
        var files = new MemFiles();
        var fileId = files.Add("v.mp4", new byte[10]);
        var (pub, api) = Publisher(r => Por(r, Ok("{\"status\":\"SEND_TO_USER_INBOX\"}")), files: files);
        var r = await pub.PublishAsync(Req(new[] { new MarketingPublishItem(MarketingAssetKind.Video, fileId, "v.mp4", null, 10) },
            new TikTokOpciones(null, Borrador: true)));

        Assert.True(r.Ok, r.Error);
        Assert.Contains("borradores", r.Detalle);
        var init = api.Calls.Single(c => c.Url == TikTokApi.InboxVideoInitUrl);
        Assert.DoesNotContain("post_info", init.JsonBody);
    }

    [Fact]
    public async Task Fotos_borrador_usan_media_upload()
    {
        var (pub, api) = Publisher(r => Por(r, Ok("{\"status\":\"SEND_TO_USER_INBOX\"}")));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones(null, Borrador: true)));
        Assert.True(r.Ok, r.Error);
        Assert.Contains("\"post_mode\":\"MEDIA_UPLOAD\"", api.Calls.Single(c => c.Url == TikTokApi.ContentInitUrl).JsonBody);
    }

    [Fact]
    public async Task Cuenta_con_riesgo_de_spam_es_bloqueante_y_no_publica()
    {
        var (pub, api) = Publisher(r => r.Url.Contains("creator_info", StringComparison.Ordinal)
            ? new TikTokResult(false, 200, null, "spam_risk_too_many_posts", "too many")
            : Por(r));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY")));

        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Bloqueante, r.ErrorKind);
        Assert.Single(api.Calls);
    }

    [Fact]
    public async Task Privacidad_que_la_cuenta_no_ofrece_no_publica()
    {
        var (pub, api) = Publisher(r => Por(r));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("MUTUAL_FOLLOW_FRIENDS")));
        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Contenido, r.ErrorKind);
        Assert.DoesNotContain(api.Calls, c => c.Url.Contains("/init/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Falla_de_tiktok_se_clasifica()
    {
        var (pub, _) = Publisher(r => Por(r, Ok("{\"status\":\"FAILED\",\"fail_reason\":\"spam_risk_too_many_posts\"}")));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY")));
        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Bloqueante, r.ErrorKind);
        Assert.Contains("tope diario", r.Error);
        Assert.Contains("v_pub_1", r.ExternalIds);
    }

    [Fact]
    public async Task Init_rechazado_por_app_no_auditada_explica()
    {
        var (pub, _) = Publisher(r => r.Url.Contains("/init/", StringComparison.Ordinal)
            ? new TikTokResult(false, 403, null, "unaudited_client_can_only_post_to_private_accounts", "x")
            : Por(r));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("PUBLIC_TO_EVERYONE")));
        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Contenido, r.ErrorKind);
        Assert.Contains("auditada", r.Error);
    }

    [Fact]
    public async Task Sigue_procesando_no_duplica()
    {
        var (pub, api) = Publisher(r => Por(r, Ok("{\"status\":\"PROCESSING_DOWNLOAD\"}")));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY")));
        Assert.True(r.Ok);
        Assert.Contains("procesando", r.Detalle);
        Assert.Equal(TikTokPublisher.MaxSondeos, api.Calls.Count(c => c.Url == TikTokApi.StatusUrl));
        Assert.Single(api.Calls, c => c.Url.Contains("/init/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Simulacro_no_sube_ni_publica()
    {
        var (pub, api) = Publisher(r => Por(r));
        var r = await pub.PublishAsync(Req(new[] { Vid("v.mp4", 5000) }, new TikTokOpciones("SELF_ONLY"), simular: true));
        Assert.True(r.Ok, r.Error);
        Assert.Empty(api.Calls);
        Assert.Contains("/v2/post/publish/video/init/", r.Detalle);
        Assert.Contains("Content-Range=bytes 0-4999/5000", r.Detalle);
        Assert.DoesNotContain("tok-secreto", r.Detalle);
    }

    [Fact]
    public async Task Ya_publicada_no_repite()
    {
        var (pub, api) = Publisher(r => Por(r));
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY"), partes: 1));
        Assert.True(r.Ok);
        Assert.Empty(api.Calls);
    }

    [Fact]
    public async Task Sin_acceso_vigente_es_bloqueante()
    {
        var (pub, api) = Publisher(r => Por(r), conexion: false);
        var r = await pub.PublishAsync(Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY")));
        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Bloqueante, r.ErrorKind);
        Assert.Empty(api.Calls);
    }

    [Fact]
    public async Task Sin_opciones_no_publica()
    {
        var (pub, api) = Publisher(r => Por(r));
        var req = Req(new[] { Img() }, new TikTokOpciones("SELF_ONLY")) with { OpcionesCanal = null };
        var r = await pub.PublishAsync(req);
        Assert.False(r.Ok);
        Assert.Empty(api.Calls);
    }

    // ------------------------------------------------------------------ dobles

    private sealed class FakeApi(Func<TikTokRequest, TikTokResult> responder) : ITikTokApiClient
    {
        public List<TikTokRequest> Calls { get; } = new();

        public Task<TikTokResult> SendAsync(TikTokRequest request, CancellationToken ct = default)
        {
            Calls.Add(request);
            return Task.FromResult(responder(request));
        }

        public IReadOnlyList<string> Resumen() => Calls.Select(c => c.Method == "PUT" ? "PUT"
            : c.Url.Contains("creator_info", StringComparison.Ordinal) ? "POST creator_info"
            : c.Url.Contains("video/init", StringComparison.Ordinal) ? "POST video/init"
            : c.Url.Contains("status", StringComparison.Ordinal) ? "POST status" : c.Method + " " + c.Url).ToList();
    }

    private sealed class FakeConexiones(TikTokCanal? canal) : ITikTokConnectionService
    {
        public Task<(TikTokCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult(canal is null ? ((TikTokCanal?)null, (string?)"TikTok no renovo el acceso de la cuenta.") : (canal, null));

        public Task<IReadOnlyList<TikTokConnectionDto>> ListarAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> OAuthDisponibleAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> AppAuditadaAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> UrlAutorizacionAsync(string redirectUri, string state, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TikTokCreatorInfoDto> CreatorInfoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesTikTokRequest req, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Links(string? baseUrl) : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => baseUrl is null || pathOrUrl is null ? null : baseUrl + pathOrUrl;
    }

    private sealed class MemFiles : IFileStorageService
    {
        private readonly Dictionary<Guid, (string Name, byte[] Bytes)> _files = new();

        public Guid Add(string name, byte[] bytes)
        {
            var id = Guid.NewGuid();
            _files[id] = (name, bytes);
            return id;
        }

        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? new FileStorageContent(f.Bytes, "video/mp4", f.Name) : null);

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => ReadAsync(fileId, ct);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
