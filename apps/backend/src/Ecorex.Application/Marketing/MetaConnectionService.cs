using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Paginas de Meta (Facebook + Instagram profesional vinculado) que conecta cada empresa para publicar desde el
/// Estudio de contenido (ADR-0227). Dos formas de conectar:
/// - Boton "Conectar con Facebook": OAuth con la app de Meta de la plataforma (MetaAppConfig). El code se canjea
///   por un token largo, se listan las paginas del usuario (me/accounts) y el usuario elige cuales conectar. Las
///   candidatas (con su token) viven 10 min en memoria, atadas al tenant y al usuario; nunca viajan en la URL.
/// - Token manual: token de pagina o de Usuario del sistema (y App Secret de la app propia, opcional).
/// Los tokens se guardan cifrados (ISecretProtector). El appsecret_proof usa el secret de la app de la plataforma
/// (OAuth) o el de la app propia (manual); si el token manual no trae app, va sin proof.
/// </summary>
public sealed class MetaConnectionService : IMetaConnectionService
{
    private static readonly TimeSpan CandidatasTtl = TimeSpan.FromMinutes(10);
    private const string Scopes = "pages_show_list,pages_read_engagement,pages_manage_posts,instagram_basic,instagram_content_publish,business_management,"
        + ScopesCifras;

    /// <summary>Permisos para ver cifras (vistas, alcance, comentarios). Sin ellos se publica igual.</summary>
    private const string ScopesCifras = "read_insights,pages_read_user_content,instagram_manage_insights";
    private const string PageFields = "id,name,access_token,instagram_business_account{id,username}";

    /// <summary>ADR-0265: permisos de publicidad. Solo se piden con el boton "Conectar cuenta publicitaria".</summary>
    private const string ScopesAnuncios = "ads_management,ads_read,pages_manage_ads";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ISecretProtector _secrets;
    private readonly IMetaGraphClient _graph;
    private readonly IMetaAppConfigService _app;
    private readonly IFileStorageService _files;
    private readonly IMemoryCache _cache;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    public MetaConnectionService(IApplicationDbContext db, ITenantContext tenant, ISecretProtector secrets, IMetaGraphClient graph,
        IMetaAppConfigService app, IFileStorageService files, IMemoryCache cache, IAuditWriter audit, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _secrets = secrets;
        _graph = graph;
        _app = app;
        _files = files;
        _cache = cache;
        _audit = audit;
        _clock = clock;
    }

    // ------------------------------------------------------------------ consulta

    public async Task<IReadOnlyList<MetaConnectionDto>> ListarAsync(CancellationToken ct = default)
    {
        var list = await _db.MarketingMetaConnections.AsNoTracking().OrderBy(x => x.PageName).ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<bool> OAuthDisponibleAsync(CancellationToken ct = default)
        => (await _app.GetCredentialsAsync(ct)) is { IsEnabled: true };

    // ------------------------------------------------------------------ token manual

    public async Task<MarketingResult> ConectarManualAsync(ConectarMetaManualRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var pageId = (req.PageId ?? string.Empty).Trim();
        var token = (req.AccessToken ?? string.Empty).Trim();
        var ownAppId = string.IsNullOrWhiteSpace(req.OwnAppId) ? null : req.OwnAppId.Trim();
        var ownSecret = string.IsNullOrWhiteSpace(req.OwnAppSecret) ? null : req.OwnAppSecret.Trim();
        if (pageId.Length == 0 || !pageId.All(char.IsDigit)) { return MarketingResult.Mal("El ID de la pagina es numerico (lo ves en la pagina: Informacion > Transparencia, o en Meta Business Suite)."); }
        if (token.Length < 20) { return MarketingResult.Mal("Pega el token de acceso completo."); }
        if (ownAppId is not null && !ownAppId.All(char.IsDigit)) { return MarketingResult.Mal("El App ID es numerico."); }
        if ((ownAppId is null) != (ownSecret is null)) { return MarketingResult.Mal("Si usas tu propia app de Meta, escribe el App ID y el App Secret juntos."); }

        var version = await _app.GraphVersionAsync(ct);
        var info = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(version, pageId),
            new Dictionary<string, string> { ["fields"] = PageFields }, new MetaCreds(token, ownSecret)), ct);
        if (!info.Ok)
        {
            return MarketingResult.Mal("Meta rechazo el token para esa pagina: " + info.Describe());
        }
        var page = LeerPagina(info.Body);
        if (page is null || page.Id != pageId)
        {
            return MarketingResult.Mal("Meta no devolvio la pagina pedida con ese token.");
        }
        // Token de Usuario del sistema / de usuario: Meta devuelve el token de la pagina; se guarda ese.
        var pageToken = page.Token ?? token;
        var debug = ownAppId is not null ? await DebugAsync(version, pageToken, ownAppId, ownSecret!, ct) : null;

        var conn = await UpsertAsync(tenantId, page.Id, page.Name, page.IgId, page.IgUser, MetaConnectionMode.Manual, pageToken,
            ownAppId, ownSecret, debug, ct);
        return await GuardarAsync(conn, "meta-connection.manual", ct);
    }

    // ------------------------------------------------------------------ boton OAuth

    public async Task<string?> UrlAutorizacionAsync(string redirectUri, string state, bool incluirAnuncios = false, CancellationToken ct = default)
    {
        var app = await _app.GetCredentialsAsync(ct);
        if (app is not { IsEnabled: true }) { return null; }
        var q = new List<string>
        {
            "client_id=" + Uri.EscapeDataString(app.AppId),
            "redirect_uri=" + Uri.EscapeDataString(redirectUri),
            "state=" + Uri.EscapeDataString(state),
            "response_type=code"
        };
        if (!string.IsNullOrWhiteSpace(app.LoginConfigId))
        {
            q.Add("config_id=" + Uri.EscapeDataString(app.LoginConfigId));
            q.Add("override_default_response_type=true");
        }
        else
        {
            q.Add("scope=" + Uri.EscapeDataString(incluirAnuncios ? Scopes + "," + ScopesAnuncios : Scopes));
        }
        return $"https://www.facebook.com/{app.GraphVersion}/dialog/oauth?{string.Join('&', q)}";
    }

    public async Task<MetaOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return new(false, "No hay empresa activa.", null); }
        var app = await _app.GetCredentialsAsync(ct);
        if (app is not { IsEnabled: true }) { return new(false, "La conexion con Facebook no esta habilitada en la plataforma.", null); }

        var canje = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(app.GraphVersion, "oauth/access_token"),
            new Dictionary<string, string>
            {
                ["client_id"] = app.AppId,
                ["client_secret"] = app.AppSecret,
                ["redirect_uri"] = redirectUri,
                ["code"] = code
            }), ct);
        var corto = canje.Ok ? canje.Str("access_token") : null;
        if (corto is null) { return new(false, "Meta no entrego el acceso: " + canje.Describe(), null); }

        // Token largo (unos 60 dias); los tokens de pagina que salen de el no caducan por tiempo segun Meta.
        var largo = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(app.GraphVersion, "oauth/access_token"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "fb_exchange_token",
                ["client_id"] = app.AppId,
                ["client_secret"] = app.AppSecret,
                ["fb_exchange_token"] = corto
            }), ct);
        var userToken = (largo.Ok ? largo.Str("access_token") : null) ?? corto;

        var cuentas = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(app.GraphVersion, "me/accounts"),
            new Dictionary<string, string> { ["fields"] = PageFields + ",tasks", ["limit"] = "100" },
            new MetaCreds(userToken, app.AppSecret)), ct);
        if (!cuentas.Ok) { return new(false, "No se pudieron leer tus paginas: " + cuentas.Describe(), null); }
        var paginas = LeerCuentas(cuentas.Body);

        // ADR-0265: cuentas publicitarias (solo si el usuario concedio ads_read/ads_management; si no, lista vacia).
        var ads = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(app.GraphVersion, "me/adaccounts"),
            new Dictionary<string, string> { ["fields"] = MetaAdsRules.CamposCuenta, ["limit"] = "50" },
            new MetaCreds(userToken, app.AppSecret)), ct);
        var cuentasAds = ads.Ok ? MetaAdsRules.LeerCuentas(ads.Body) : Array.Empty<MetaCuentaLeida>();

        if (paginas.Count == 0 && cuentasAds.Count == 0)
        {
            return new(false, "Tu usuario de Facebook no administra ninguna pagina (o no la autorizaste en la ventana de Meta).", null);
        }
        var nonce = Guid.NewGuid().ToString("N");
        _cache.Set(CacheKey(nonce), new Pendiente(tenantId, _tenant.UserId, paginas, cuentasAds, cuentasAds.Count > 0 ? userToken : null), CandidatasTtl);
        return new(true, null, nonce);
    }

    public async Task<IReadOnlyList<MetaPaginaCandidataDto>> CandidatasAsync(string nonce, CancellationToken ct = default)
    {
        var p = Pendientes(nonce);
        if (p is null) { return Array.Empty<MetaPaginaCandidataDto>(); }
        var ya = await _db.MarketingMetaConnections.AsNoTracking().Select(x => x.PageId).ToListAsync(ct);
        return p.Paginas.Select(x => new MetaPaginaCandidataDto(x.Id, x.Name, x.IgUser,
            x.Tasks.Count == 0 || x.Tasks.Contains("CREATE_CONTENT") || x.Tasks.Contains("MANAGE"), ya.Contains(x.Id))).ToList();
    }

    public async Task<IReadOnlyList<MetaCuentaCandidataDto>> CuentasCandidatasAsync(string nonce, CancellationToken ct = default)
    {
        var p = Pendientes(nonce);
        if (p is null || p.CuentasAds.Count == 0) { return Array.Empty<MetaCuentaCandidataDto>(); }
        var ya = await _db.MarketingAdAccounts.AsNoTracking().Select(x => x.AdAccountId).ToListAsync(ct);
        return p.CuentasAds.Select(x => new MetaCuentaCandidataDto(x.Id, x.Nombre, x.Moneda, x.Estado, ya.Contains(x.Id))).ToList();
    }

    public async Task<MarketingResult> GuardarCandidatasAsync(string nonce, IReadOnlyList<string> pageIds, IReadOnlyList<string>? adAccountIds = null,
        CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var p = Pendientes(nonce);
        if (p is null) { return MarketingResult.Mal("La autorizacion de Facebook vencio (10 min). Vuelve a pulsar Conectar con Facebook."); }
        var elegidas = p.Paginas.Where(x => pageIds.Contains(x.Id) && x.Token is not null).ToList();
        var cuentasElegidas = adAccountIds is null || p.UserToken is null
            ? new List<MetaCuentaLeida>()
            : p.CuentasAds.Where(x => adAccountIds.Contains(x.Id)).ToList();
        if (elegidas.Count == 0 && cuentasElegidas.Count == 0) { return MarketingResult.Mal("Marca al menos una pagina o cuenta publicitaria."); }

        var app = await _app.GetCredentialsAsync(ct);
        var version = app?.GraphVersion ?? MetaGraph.DefaultVersion;
        Guid? ultimo = null;
        foreach (var pg in elegidas)
        {
            var debug = app is not null ? await DebugAsync(version, pg.Token!, app.AppId, app.AppSecret, ct) : null;
            var conn = await UpsertAsync(tenantId, pg.Id, pg.Name, pg.IgId, pg.IgUser, MetaConnectionMode.OAuth, pg.Token!, null, null, debug, ct);
            ultimo = conn.Id;
            _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-connection.oauth", nameof(MarketingMetaConnection), conn.Id,
                previousValue: null, newValue: new { conn.PageId, conn.PageName, conn.IgUsername }, tenantId: tenantId);
        }

        // ADR-0265: cuentas publicitarias con el token de usuario largo (cifrado). Pagina por defecto: la primera conectada.
        if (cuentasElegidas.Count > 0)
        {
            var debugUser = app is not null ? await DebugAsync(version, p.UserToken!, app.AppId, app.AppSecret, ct) : null;
            var paginaDefecto = ultimo ?? await _db.MarketingMetaConnections.AsNoTracking().OrderBy(x => x.CreatedAt).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
            foreach (var leida in cuentasElegidas)
            {
                var cuenta = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.AdAccountId == leida.Id, ct);
                if (cuenta is null)
                {
                    cuenta = new MarketingAdAccount { TenantId = tenantId, AdAccountId = leida.Id, CreatedByName = await NombreActualAsync(ct) };
                    _db.MarketingAdAccounts.Add(cuenta);
                }
                MetaAdsRules.Aplicar(cuenta, leida);
                cuenta.Mode = MetaConnectionMode.OAuth;
                cuenta.AccessTokenEncrypted = _secrets.Protect(p.UserToken!);
                cuenta.OwnAppId = null;
                cuenta.OwnAppSecretEncrypted = null;
                cuenta.TokenExpiresAtUtc = debugUser?.ExpiresAt;
                cuenta.Scopes = debugUser is null ? null : MarketingService.Clip(string.Join(',', debugUser.Scopes), 1000);
                cuenta.LastValidatedAtUtc = _clock.GetUtcNow();
                cuenta.MetaConnectionId ??= paginaDefecto;
                if (MetaAdsRules.ReconectarQuitaPausa(cuenta.PausedReason))
                {
                    cuenta.PausedAtUtc = null;
                    cuenta.PausedReason = null;
                }
                _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-adaccount.oauth", nameof(MarketingAdAccount), cuenta.Id,
                    previousValue: null, newValue: new { cuenta.AdAccountId, cuenta.Nombre, cuenta.Moneda }, tenantId: tenantId);
                ultimo ??= cuenta.Id;
            }
        }
        await _db.SaveChangesAsync(ct);
        _cache.Remove(CacheKey(nonce));
        return MarketingResult.Bien(ultimo);
    }

    // ------------------------------------------------------------------ diagnostico y prueba

    public async Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default)
    {
        var checks = new List<MetaCheckDto>();
        var (canal, error) = await ResolverAsync(id, ct);
        if (canal is null) { checks.Add(new("Conexion", false, error ?? "No existe.")); return checks; }
        var c = canal.Conexion;

        var info = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, c.PageId),
            new Dictionary<string, string> { ["fields"] = "id,name,instagram_business_account{id,username}" }, canal.Creds), ct);
        var page = info.Ok ? LeerPagina(info.Body) : null;
        checks.Add(page is null
            ? new("Pagina de Facebook", false, info.Describe())
            : new("Pagina de Facebook", true, $"{page.Name} ({page.Id})"));

        // debug_token: con la app de la plataforma (OAuth) o la app propia (manual).
        var (appId, appSecret) = await AppDeAsync(c, ct);
        if (appId is not null && appSecret is not null)
        {
            var d = await DebugAsync(canal.Version, canal.Creds.AccessToken, appId, appSecret, ct);
            if (d is null) { checks.Add(new("Token", false, "No se pudo verificar el token con la app.", Advertencia: true)); }
            else
            {
                var vence = d.ExpiresAt is DateTimeOffset e ? "vence " + e.ToString("yyyy-MM-dd") : "no vence";
                checks.Add(new("Token", d.Valid, d.Valid ? $"valido, {vence}" : "Meta dice que el token no es valido: reconecta la pagina."));
                var faltan = new[] { "pages_manage_posts", "pages_read_engagement", "pages_show_list" }
                    .Where(s => !d.Scopes.Contains(s)).ToList();
                checks.Add(new("Permisos de Facebook", faltan.Count == 0,
                    faltan.Count == 0 ? "pages_manage_posts, pages_read_engagement, pages_show_list" : "Faltan: " + string.Join(", ", faltan)));
                if (c.IgUserId is not null)
                {
                    var faltanIg = new[] { "instagram_basic", "instagram_content_publish" }.Where(s => !d.Scopes.Contains(s)).ToList();
                    checks.Add(new("Permisos de Instagram", faltanIg.Count == 0,
                        faltanIg.Count == 0 ? "instagram_basic, instagram_content_publish" : "Faltan: " + string.Join(", ", faltanIg)));
                }
                var sinCifras = ScopesCifras.Split(',').Where(s => !d.Scopes.Contains(s) && (c.IgUserId is not null || !s.StartsWith("instagram_"))).ToList();
                checks.Add(new("Permisos de cifras", true, sinCifras.Count == 0
                    ? "vistas, alcance y comentarios"
                    : $"Se puede publicar, pero para ver todas las cifras faltan: {string.Join(", ", sinCifras)}. Agregalos en la app de Meta y vuelve a conectar.",
                    Advertencia: sinCifras.Count > 0));
                c.Scopes = MarketingService.Clip(string.Join(',', d.Scopes), 1000);
                c.TokenExpiresAtUtc = d.ExpiresAt;
            }
        }
        else
        {
            checks.Add(new("Token", true, "Sin app de Meta para verificar vencimiento y permisos (token manual sin App Secret).", Advertencia: true));
        }

        // Instagram vinculado y su cupo de publicaciones por API en 24 h.
        var igId = page?.IgId ?? c.IgUserId;
        if (igId is null)
        {
            checks.Add(new("Instagram", true, "La pagina no tiene una cuenta profesional de Instagram vinculada.", Advertencia: true));
        }
        else
        {
            var cupo = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, $"{igId}/content_publishing_limit"),
                new Dictionary<string, string> { ["fields"] = "quota_usage,config" }, canal.Creds), ct);
            var uso = cupo.Ok ? LeerCupo(cupo.Body) : null;
            checks.Add(cupo.Ok
                ? new("Instagram", true, $"@{page?.IgUser ?? c.IgUsername} - publicaciones por API en 24 h: {uso ?? "sin dato"}")
                : new("Instagram", false, "@" + (page?.IgUser ?? c.IgUsername) + ": " + cupo.Describe()));
        }

        if (page is not null)
        {
            c.PageName = MarketingService.Clip(page.Name, 200) ?? c.PageName;
            c.IgUserId = page.IgId;
            c.IgUsername = MarketingService.Clip(page.IgUser, 120);
        }
        c.LastValidatedAtUtc = _clock.GetUtcNow();
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { /* el diagnostico no pisa un cambio simultaneo */ }
        return checks;
    }

    public async Task<MarketingResult> PruebaOcultaAsync(Guid id, CancellationToken ct = default)
    {
        var (canal, error) = await ResolverAsync(id, ct);
        if (canal is null) { return MarketingResult.Mal(error ?? "La conexion no existe."); }

        // Una imagen JPG/PNG de la biblioteca de hasta 4 MB (limite de /photos).
        var candidatos = await _db.MarketingAssets.AsNoTracking()
            .Where(a => a.Kind == MarketingAssetKind.Imagen && a.SizeBytes <= 4L * 1024 * 1024)
            .OrderByDescending(a => a.CreatedAt).Select(a => new { a.StoredFileId, a.FileName }).Take(20).ToListAsync(ct);
        var asset = candidatos.FirstOrDefault(a => Path.GetExtension(a.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png");
        if (asset is null) { return MarketingResult.Mal("Sube a la Biblioteca una imagen JPG o PNG de menos de 4 MB para hacer la prueba."); }
        var file = await _files.ReadAsync(asset.StoredFileId, ct);
        if (file is null) { return MarketingResult.Mal("No se pudo leer la imagen de prueba."); }

        var subida = await _graph.SendAsync(new MetaRequest("POST", MetaGraph.Path(canal.Version, $"{canal.Conexion.PageId}/photos"),
            new Dictionary<string, string> { ["published"] = "false" }, canal.Creds,
            File: new MetaFilePart("source", file.FileName, file.ContentType, file.Content)), ct);
        var photoId = subida.Ok ? subida.Str("id") : null;
        if (photoId is null) { return MarketingResult.Mal("Meta no acepto la foto de prueba: " + subida.Describe()); }

        var borrado = await _graph.SendAsync(new MetaRequest("DELETE", MetaGraph.Path(canal.Version, photoId), null, canal.Creds), ct);
        return borrado.Ok
            ? MarketingResult.Bien(id)
            : MarketingResult.Mal($"La foto de prueba se subio oculta ({photoId}) pero no se pudo borrar: {borrado.Describe()}. "
                + "Meta borra las fotos no publicadas a las 24 h.");
    }

    // ------------------------------------------------------------------ pausa, ajustes, desconectar

    public async Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default)
    {
        var c = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        var actor = await NombreActualAsync(ct);
        c.PausedAtUtc = _clock.GetUtcNow();
        c.PausedReason = MarketingService.Clip(string.IsNullOrWhiteSpace(motivo) ? $"Pausada a mano por {actor ?? "un usuario"}." : motivo, 1000);
        return await GuardarAsync(c, "meta-connection.pause", ct);
    }

    public async Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        c.PausedAtUtc = null;
        c.PausedReason = null;
        return await GuardarAsync(c, "meta-connection.resume", ct);
    }

    public async Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesMetaRequest req, CancellationToken ct = default)
    {
        var error = MetaPacing.ValidarAjustes(req.MaxFeedPorDia, req.MaxHistoriasPorDia, req.MinutosEntre, req.MinutosVariacion,
            req.HoraInicio, req.HoraFin);
        if (error is not null) { return MarketingResult.Mal(error); }
        var c = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.Id == req.Id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        if (c.Version != req.Version) { return MarketingResult.Mal("Otra persona cambio esta conexion al mismo tiempo. Recarga e intenta de nuevo."); }
        c.MaxFeedPorDia = req.MaxFeedPorDia;
        c.MaxHistoriasPorDia = req.MaxHistoriasPorDia;
        c.MinutosEntre = req.MinutosEntre;
        c.MinutosVariacion = req.MinutosVariacion;
        c.HoraInicio = req.HoraInicio;
        c.HoraFin = req.HoraFin;
        c.RevisarPromesasSalud = req.RevisarPromesasSalud;
        return await GuardarAsync(c, "meta-connection.settings", ct);
    }

    public async Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        var pendientes = await _db.MarketingPublications.AnyAsync(x => x.MetaConnectionId == id
            && (x.Status == MarketingPublicationStatus.Programada || x.Status == MarketingPublicationStatus.Publicando
                || x.Status == MarketingPublicationStatus.RequiereRevision), ct);
        if (pendientes) { return MarketingResult.Mal("La pagina tiene publicaciones pendientes: cancelalas antes de desconectarla."); }
        c.IsDeleted = true;
        c.DeletedAt = _clock.GetUtcNow();
        c.AccessTokenEncrypted = null;
        c.OwnAppSecretEncrypted = null;
        return await GuardarAsync(c, "meta-connection.delete", ct);
    }

    // ------------------------------------------------------------------ uso interno

    public async Task<(MetaCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return (null, "La pagina de Facebook ya no esta conectada."); }
        if (string.IsNullOrEmpty(c.AccessTokenEncrypted)) { return (null, "La pagina no tiene token: reconectala."); }
        string token;
        try { token = _secrets.Unprotect(c.AccessTokenEncrypted); }
        catch { return (null, "No se pudo leer el token guardado: reconecta la pagina."); }
        var (_, secret) = await AppDeAsync(c, ct);
        var version = await _app.GraphVersionAsync(ct);
        return (new MetaCanal(c, new MetaCreds(token, secret), version), null);
    }

    // ------------------------------------------------------------------ privados

    private async Task<(string? AppId, string? Secret)> AppDeAsync(MarketingMetaConnection c, CancellationToken ct)
    {
        if (c.Mode == MetaConnectionMode.OAuth)
        {
            var app = await _app.GetCredentialsAsync(ct);
            return (app?.AppId, app?.AppSecret);
        }
        if (string.IsNullOrEmpty(c.OwnAppSecretEncrypted)) { return (c.OwnAppId, null); }
        try { return (c.OwnAppId, _secrets.Unprotect(c.OwnAppSecretEncrypted)); }
        catch { return (c.OwnAppId, null); }
    }

    private async Task<MarketingMetaConnection> UpsertAsync(Guid tenantId, string pageId, string pageName, string? igId, string? igUser,
        MetaConnectionMode mode, string token, string? ownAppId, string? ownSecret, DebugInfo? debug, CancellationToken ct)
    {
        var conn = await _db.MarketingMetaConnections.FirstOrDefaultAsync(x => x.PageId == pageId, ct);
        if (conn is null)
        {
            conn = new MarketingMetaConnection { TenantId = tenantId, PageId = pageId, CreatedByName = await NombreActualAsync(ct) };
            _db.MarketingMetaConnections.Add(conn);
        }
        conn.PageName = MarketingService.Clip(pageName, 200) ?? pageId;
        conn.IgUserId = igId;
        conn.IgUsername = MarketingService.Clip(igUser, 120);
        conn.Mode = mode;
        conn.AccessTokenEncrypted = _secrets.Protect(token);
        conn.OwnAppId = ownAppId;
        conn.OwnAppSecretEncrypted = ownSecret is null ? null : _secrets.Protect(ownSecret);
        conn.TokenExpiresAtUtc = debug?.ExpiresAt;
        conn.Scopes = debug is null ? null : MarketingService.Clip(string.Join(',', debug.Scopes), 1000);
        conn.LastValidatedAtUtc = _clock.GetUtcNow();
        // Reconectar despausa: el motivo tipico de la pausa (token invalido) se acaba de resolver.
        conn.PausedAtUtc = null;
        conn.PausedReason = null;
        return conn;
    }

    private async Task<MarketingResult> GuardarAsync(MarketingMetaConnection c, string accion, CancellationToken ct)
    {
        _audit.Write(_tenant.UserId ?? Guid.Empty, accion, nameof(MarketingMetaConnection), c.Id, previousValue: null,
            newValue: new { c.PageId, c.PageName, c.IgUsername, c.Mode, paused = c.PausedAtUtc is not null, c.IsDeleted },
            tenantId: c.TenantId);
        try
        {
            await _db.SaveChangesAsync(ct);
            return MarketingResult.Bien(c.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MarketingResult.Mal("Otra persona (o la cola de publicacion) cambio esta conexion al mismo tiempo. Recarga e intenta de nuevo.");
        }
    }

    private async Task<DebugInfo?> DebugAsync(string version, string token, string appId, string appSecret, CancellationToken ct)
    {
        var r = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(version, "debug_token"),
            new Dictionary<string, string> { ["input_token"] = token, ["access_token"] = $"{appId}|{appSecret}" }), ct);
        return r.Ok ? LeerDebug(r.Body) : null;
    }

    private async Task<string?> NombreActualAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid platformUserId) { return null; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.PlatformUserId == platformUserId)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
        return u is null ? null : MarketingService.Clip(string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, 150);
    }

    private Pendiente? Pendientes(string nonce)
    {
        if (string.IsNullOrWhiteSpace(nonce) || !_cache.TryGetValue(CacheKey(nonce), out Pendiente? p) || p is null) { return null; }
        // Solo el mismo tenant y usuario que inicio el boton ven y guardan sus paginas.
        return p.TenantId == _tenant.TenantId && p.UserId == _tenant.UserId ? p : null;
    }

    private static string CacheKey(string nonce) => "meta-oauth:" + nonce;

    private static MetaConnectionDto Map(MarketingMetaConnection c) => new(c.Id, c.PageId, c.PageName, c.IgUserId, c.IgUsername, c.Mode,
        !string.IsNullOrEmpty(c.OwnAppSecretEncrypted), c.TokenExpiresAtUtc, c.Scopes, c.LastValidatedAtUtc, c.PausedAtUtc, c.PausedReason,
        c.MaxFeedPorDia, c.MaxHistoriasPorDia, c.MinutosEntre, c.MinutosVariacion, c.HoraInicio, c.HoraFin, c.RevisarPromesasSalud, c.Version);

    // ------------------------------------------------------------------ lectura de JSON de Meta

    internal sealed record Pagina(string Id, string Name, string? Token, string? IgId, string? IgUser, IReadOnlyList<string> Tasks);

    /// <summary>Candidatas del boton OAuth (10 min en memoria). UserToken solo si hay cuentas publicitarias que guardar.</summary>
    private sealed record Pendiente(Guid TenantId, Guid? UserId, IReadOnlyList<Pagina> Paginas, IReadOnlyList<MetaCuentaLeida> CuentasAds,
        string? UserToken);

    private sealed record DebugInfo(bool Valid, DateTimeOffset? ExpiresAt, IReadOnlyList<string> Scopes);

    internal static Pagina? LeerPagina(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return PaginaDe(doc.RootElement);
        }
        catch (JsonException) { return null; }
    }

    private static IReadOnlyList<Pagina> LeerCuentas(string? json)
    {
        var list = new List<Pagina>();
        if (string.IsNullOrWhiteSpace(json)) { return list; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in data.EnumerateArray())
                {
                    if (PaginaDe(e) is { } p) { list.Add(p); }
                }
            }
        }
        catch (JsonException) { }
        return list;
    }

    private static Pagina? PaginaDe(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) { return null; }
        var id = e.TryGetProperty("id", out var i) ? MetaGraph.AsText(i) : null;
        if (string.IsNullOrWhiteSpace(id)) { return null; }
        var name = e.TryGetProperty("name", out var n) ? n.GetString() : null;
        var token = e.TryGetProperty("access_token", out var t) ? t.GetString() : null;
        string? igId = null, igUser = null;
        if (e.TryGetProperty("instagram_business_account", out var ig) && ig.ValueKind == JsonValueKind.Object)
        {
            igId = ig.TryGetProperty("id", out var gi) ? MetaGraph.AsText(gi) : null;
            igUser = ig.TryGetProperty("username", out var gu) ? gu.GetString() : null;
        }
        var tasks = new List<string>();
        if (e.TryGetProperty("tasks", out var ts) && ts.ValueKind == JsonValueKind.Array)
        {
            tasks.AddRange(ts.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!));
        }
        return new Pagina(id, name ?? id, token, igId, igUser, tasks);
    }

    private static DebugInfo? LeerDebug(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) { return null; }
            var valid = d.TryGetProperty("is_valid", out var v) && v.ValueKind == JsonValueKind.True;
            DateTimeOffset? exp = d.TryGetProperty("expires_at", out var x) && x.TryGetInt64(out var secs) && secs > 0
                ? DateTimeOffset.FromUnixTimeSeconds(secs) : null;
            var scopes = d.TryGetProperty("scopes", out var s) && s.ValueKind == JsonValueKind.Array
                ? s.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList()
                : new List<string>();
            return new DebugInfo(valid, exp, scopes);
        }
        catch (JsonException) { return null; }
    }

    private static string? LeerCupo(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) { return null; }
            foreach (var e in data.EnumerateArray())
            {
                var uso = e.TryGetProperty("quota_usage", out var u) ? MetaGraph.AsText(u) : null;
                var total = e.TryGetProperty("config", out var cfg) && cfg.TryGetProperty("quota_total", out var qt) ? MetaGraph.AsText(qt) : null;
                if (uso is not null) { return total is null ? uso : $"{uso} de {total}"; }
            }
        }
        catch (JsonException) { }
        return null;
    }
}
