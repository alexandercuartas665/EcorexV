using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Cuentas de TikTok que conecta cada empresa para publicar desde el Estudio de contenido (ADR-0229). Solo hay boton
/// OAuth (Login Kit con la app de TikTok de la plataforma): el token de acceso dura 2 h y se renueva con el refresh
/// token, que tambien rota, asi que un token pegado a mano no serviria. Ambos se guardan cifrados (ISecretProtector)
/// y nunca salen de esta capa. La renovacion la hace <see cref="ResolverAsync"/> justo antes de usar el token.
/// ADR-0255: si la app de la plataforma es de TikTok API for Business, el canje, la renovacion, el perfil, la
/// consulta de la cuenta y la revocacion van a business-api.tiktok.com (el token dura 24 h y la renovacion 1 ano).
/// </summary>
public sealed class TikTokConnectionService : ITikTokConnectionService
{
    /// <summary>Margen: si al token le queda menos que esto, se renueva antes de usarlo.</summary>
    public static readonly TimeSpan MargenRenovacion = TimeSpan.FromMinutes(5);

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ISecretProtector _secrets;
    private readonly ITikTokApiClient _api;
    private readonly ITikTokAppConfigService _app;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    public TikTokConnectionService(IApplicationDbContext db, ITenantContext tenant, ISecretProtector secrets, ITikTokApiClient api,
        ITikTokAppConfigService app, IAuditWriter audit, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _secrets = secrets;
        _api = api;
        _app = app;
        _audit = audit;
        _clock = clock;
    }

    // ------------------------------------------------------------------ consulta

    public async Task<IReadOnlyList<TikTokConnectionDto>> ListarAsync(CancellationToken ct = default)
    {
        var list = await _db.MarketingTikTokConnections.AsNoTracking().OrderBy(x => x.DisplayName).ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<bool> OAuthDisponibleAsync(CancellationToken ct = default)
        => (await _app.GetCredentialsAsync(ct)) is { IsEnabled: true };

    public async Task<bool> AppAuditadaAsync(CancellationToken ct = default)
        => (await _app.GetCredentialsAsync(ct)) is { } a && (a.Auditada || a.ApiNegocios);

    public async Task<bool> ApiNegociosAsync(CancellationToken ct = default)
        => (await _app.GetCredentialsAsync(ct))?.ApiNegocios == true;

    // ------------------------------------------------------------------ boton OAuth

    public async Task<string?> UrlAutorizacionAsync(string redirectUri, string state, CancellationToken ct = default)
    {
        var app = await _app.GetCredentialsAsync(ct);
        if (app is not { IsEnabled: true }) { return null; }
        var q = new[]
        {
            "client_key=" + Uri.EscapeDataString(app.ClientKey),
            "scope=" + Uri.EscapeDataString(app.ApiNegocios ? TikTokApi.ScopesNegocios : TikTokApi.Scopes),
            "response_type=code",
            "redirect_uri=" + Uri.EscapeDataString(redirectUri),
            "state=" + Uri.EscapeDataString(state)
        };
        return TikTokApi.AuthorizeUrl + "?" + string.Join('&', q);
    }

    public async Task<TikTokOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return new(false, "No hay empresa activa.", null); }
        var app = await _app.GetCredentialsAsync(ct);
        if (app is not { IsEnabled: true }) { return new(false, "La conexion con TikTok no esta habilitada en la plataforma.", null); }

        var canje = await _api.SendAsync(app.ApiNegocios
            ? new TikTokRequest("POST", TikTokApi.BizTokenUrl, JsonBody: TikTokApi.Json(new
            {
                client_id = app.ClientKey,
                client_secret = app.ClientSecret,
                grant_type = "authorization_code",
                auth_code = code,
                redirect_uri = redirectUri
            }))
            : new TikTokRequest("POST", TikTokApi.TokenUrl, Form: new Dictionary<string, string>
            {
                ["client_key"] = app.ClientKey,
                ["client_secret"] = app.ClientSecret,
                ["code"] = code,
                ["grant_type"] = "authorization_code",
                ["redirect_uri"] = redirectUri
            }), ct);
        var tokens = canje.Ok ? LeerTokens(canje) : null;
        if (tokens is null) { return new(false, "TikTok no entrego el acceso: " + canje.Describe(), null); }
        var faltan = new[] { "video.publish", "user.info.basic" }.Where(s => !tokens.Scopes.Contains(s)).ToList();
        if (faltan.Count > 0)
        {
            return new(false, "En la ventana de TikTok no se aceptaron todos los permisos (faltan: " + string.Join(", ", faltan)
                + "). Conecta de nuevo y deja marcados todos.", null);
        }

        string? nombre, usuario, avatar;
        if (app.ApiNegocios)
        {
            var perfil = await _api.SendAsync(new TikTokRequest("GET", TikTokApi.BizProfileUrl(tokens.OpenId), Headers: TikTokApi.BizAuth(tokens.Access)), ct);
            nombre = perfil.Ok ? perfil.Data("display_name") : null;
            usuario = perfil.Ok ? perfil.Data("username") : null;
            avatar = perfil.Ok ? perfil.Data("profile_image") : null;
        }
        else
        {
            var perfil = await _api.SendAsync(new TikTokRequest("GET", TikTokApi.UserInfoUrl, tokens.Access), ct);
            nombre = perfil.Ok ? TikTokApi.User(perfil.Body, "display_name") : null;
            usuario = perfil.Ok ? TikTokApi.User(perfil.Body, "username") : null;
            avatar = perfil.Ok ? TikTokApi.User(perfil.Body, "avatar_url") : null;
        }

        var conn = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.OpenId == tokens.OpenId, ct);
        if (conn is null)
        {
            conn = new MarketingTikTokConnection { TenantId = tenantId, OpenId = tokens.OpenId, CreatedByName = await NombreActualAsync(ct) };
            _db.MarketingTikTokConnections.Add(conn);
        }
        conn.DisplayName = MarketingService.Clip(nombre, 200) ?? conn.DisplayName.NullIfEmpty() ?? MarketingService.Clip(usuario, 200) ?? "Cuenta de TikTok";
        conn.Username = MarketingService.Clip(usuario, 120) ?? conn.Username;
        conn.AvatarUrl = MarketingService.Clip(avatar, 1000);
        AplicarTokens(conn, tokens);
        conn.LastValidatedAtUtc = _clock.GetUtcNow();
        // Reconectar despausa: el motivo tipico de la pausa (acceso vencido o revocado) se acaba de resolver.
        conn.PausedAtUtc = null;
        conn.PausedReason = null;
        var r = await GuardarAsync(conn, "tiktok-connection.oauth", ct);
        return r.Ok ? new(true, null, conn.Id) : new(false, r.Error, null);
    }

    // ------------------------------------------------------------------ creator_info y diagnostico

    public async Task<TikTokCreatorInfoDto> CreatorInfoAsync(Guid id, CancellationToken ct = default)
    {
        var (canal, error) = await ResolverAsync(id, ct);
        if (canal is null) { return Vacio(error ?? "La cuenta no esta conectada."); }
        return await CreatorInfoAsync(_api, canal, ct);
    }

    /// <summary>creator_info/query de una cuenta ya resuelta (lo usa tambien el publicador antes de cada publicacion).</summary>
    internal static async Task<TikTokCreatorInfoDto> CreatorInfoAsync(ITikTokApiClient api, TikTokCanal canal, CancellationToken ct)
    {
        var r = await api.SendAsync(CreatorInfoRequest(canal), ct);
        return LeerCreatorInfo(r);
    }

    /// <summary>
    /// Consulta de lo que la cuenta permite publicar: creator_info (Developers) o /business/video/settings/ (API para
    /// negocios, ADR-0255), que devuelve los mismos campos salvo nombre y foto.
    /// </summary>
    internal static TikTokRequest CreatorInfoRequest(TikTokCanal canal) => canal.Negocios
        ? new TikTokRequest("GET", TikTokApi.BizSettingsUrl(canal.Conexion.OpenId), Headers: TikTokApi.BizAuth(canal.AccessToken))
        : new TikTokRequest("POST", TikTokApi.CreatorInfoUrl, canal.AccessToken, "{}");

    internal static TikTokCreatorInfoDto LeerCreatorInfo(TikTokResult r)
    {
        if (!r.Ok)
        {
            return Vacio(TikTokErrorPolicy.Traducir(r.ErrorCode) ?? ("TikTok no respondio sobre la cuenta: " + r.Describe()));
        }
        int? max = int.TryParse(r.Data("max_video_post_duration_sec"), out var m) ? m : null;
        return new TikTokCreatorInfoDto(r.Data("creator_nickname"), r.Data("creator_username"), r.Data("creator_avatar_url"),
            TikTokApi.DataList(r.Body, "privacy_level_options"), r.Data("comment_disabled") == "true", r.Data("duet_disabled") == "true",
            r.Data("stitch_disabled") == "true", max, null);
    }

    public async Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default)
    {
        var checks = new List<MetaCheckDto>();
        var (canal, error) = await ResolverAsync(id, ct);
        if (canal is null) { checks.Add(new("Conexion", false, error ?? "No existe.")); return checks; }
        var c = canal.Conexion;

        var vence = c.RefreshExpiresAtUtc is DateTimeOffset rv ? $"; la autorizacion vence el {rv:yyyy-MM-dd}" : string.Empty;
        checks.Add(new("Acceso", true, $"vigente (se renueva solo{vence})"));

        var faltan = new[] { "user.info.basic", "video.publish", "video.upload" }
            .Where(s => !(c.Scopes ?? string.Empty).Split(',').Contains(s)).ToList();
        checks.Add(new("Permisos", faltan.Count == 0,
            faltan.Count == 0 ? "user.info.basic, video.publish, video.upload"
                : "Faltan: " + string.Join(", ", faltan) + (faltan.SequenceEqual(new[] { "video.upload" }) ? " (sin el no se pueden enviar borradores)" : string.Empty),
            Advertencia: faltan.SequenceEqual(new[] { "video.upload" })));
        var conCifras = (c.Scopes ?? string.Empty).Split(',').Contains(TikTokInsights.Permiso);
        checks.Add(new("Cifras", true,
            conCifras ? "Puede leer vistas, me gusta, comentarios y compartidos (llegan con 24 a 48 horas de retraso)."
                : "Sin el permiso video.list ECOREX no ve las vistas: vuelve a conectar la cuenta y acepta todos los permisos.",
            Advertencia: !conCifras));

        var info = await CreatorInfoAsync(_api, canal, ct);
        if (info.Error is not null)
        {
            checks.Add(new("Puede publicar", false, info.Error));
        }
        else
        {
            var privs = string.Join(", ", info.Privacidades.Select(TikTokApi.EtiquetaPrivacidad));
            checks.Add(new("Puede publicar", true,
                $"{info.Nickname ?? c.DisplayName}: privacidades {privs}; video de hasta {info.MaxDuracionSeg?.ToString() ?? "?"} s"));
            var apagadas = new List<string>();
            if (info.ComentariosApagados) { apagadas.Add("comentarios"); }
            if (info.DuoApagado) { apagadas.Add("duo"); }
            if (info.StitchApagado) { apagadas.Add("stitch"); }
            if (apagadas.Count > 0)
            {
                checks.Add(new("Interacciones", true, "La cuenta tiene apagado: " + string.Join(", ", apagadas) + ".", Advertencia: true));
            }
            c.DisplayName = MarketingService.Clip(info.Nickname, 200) ?? c.DisplayName;
            c.Username = MarketingService.Clip(info.Username, 120) ?? c.Username;
            c.AvatarUrl = MarketingService.Clip(info.AvatarUrl, 1000) ?? c.AvatarUrl;
        }

        var app = await _app.GetCredentialsAsync(ct);
        if (app?.ApiNegocios == true)
        {
            var cfg = await _app.GetAsync(ct);
            checks.Add(new("Dominio de los medios", cfg?.PropiedadVerificada == true,
                cfg?.PropiedadVerificada == true
                    ? "TikTok tiene verificado " + cfg.PropiedadUrl + " (de ahi descarga videos y fotos)."
                    : "Falta verificar el prefijo /mk/ en Super Admin > App de TikTok: sin eso TikTok no descarga videos ni fotos."));
            checks.Add(new("App de TikTok", true, "App de TikTok API for Business: los videos salen en publico; las fotos respetan la privacidad elegida."));
        }
        else if (!await AppAuditadaAsync(ct))
        {
            checks.Add(new("App de TikTok", true,
                "La app de la plataforma aun no esta auditada por TikTok: solo publica en privado (\"Solo yo\") y la cuenta debe ser privada. Los borradores si funcionan.",
                Advertencia: true));
        }

        c.LastValidatedAtUtc = _clock.GetUtcNow();
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { /* el diagnostico no pisa un cambio simultaneo */ }
        return checks;
    }

    // ------------------------------------------------------------------ pausa, ajustes, desconectar

    public async Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default)
    {
        var c = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        var actor = await NombreActualAsync(ct);
        c.PausedAtUtc = _clock.GetUtcNow();
        c.PausedReason = MarketingService.Clip(string.IsNullOrWhiteSpace(motivo) ? $"Pausada a mano por {actor ?? "un usuario"}." : motivo, 1000);
        return await GuardarAsync(c, "tiktok-connection.pause", ct);
    }

    public async Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        c.PausedAtUtc = null;
        c.PausedReason = null;
        return await GuardarAsync(c, "tiktok-connection.resume", ct);
    }

    public async Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesTikTokRequest req, CancellationToken ct = default)
    {
        var error = MetaPacing.ValidarAjustes(req.MaxPorDia, req.MaxPorDia, req.MinutosEntre, req.MinutosVariacion, req.HoraInicio, req.HoraFin);
        if (error is not null) { return MarketingResult.Mal(error.Replace("de muro ", string.Empty)); }
        var c = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.Id == req.Id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        if (c.Version != req.Version) { return MarketingResult.Mal("Otra persona cambio esta conexion al mismo tiempo. Recarga e intenta de nuevo."); }
        c.MaxPorDia = req.MaxPorDia;
        c.MinutosEntre = req.MinutosEntre;
        c.MinutosVariacion = req.MinutosVariacion;
        c.HoraInicio = req.HoraInicio;
        c.HoraFin = req.HoraFin;
        c.RevisarPromesasSalud = req.RevisarPromesasSalud;
        return await GuardarAsync(c, "tiktok-connection.settings", ct);
    }

    public async Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La conexion no existe."); }
        var pendientes = await _db.MarketingPublications.AnyAsync(x => x.TikTokConnectionId == id
            && (x.Status == MarketingPublicationStatus.Programada || x.Status == MarketingPublicationStatus.Publicando
                || x.Status == MarketingPublicationStatus.RequiereRevision), ct);
        if (pendientes) { return MarketingResult.Mal("La cuenta tiene publicaciones pendientes: cancelalas antes de desconectarla."); }

        // Revoca el acceso en TikTok (mejor esfuerzo: si falla, igual se borran los tokens de ECOREX).
        var app = await _app.GetCredentialsAsync(ct);
        if (app is not null && !string.IsNullOrEmpty(c.AccessTokenEncrypted))
        {
            try
            {
                var token = _secrets.Unprotect(c.AccessTokenEncrypted);
                await _api.SendAsync(app.ApiNegocios
                    ? new TikTokRequest("POST", TikTokApi.BizRevokeUrl, JsonBody: TikTokApi.Json(new
                    {
                        client_id = app.ClientKey,
                        client_secret = app.ClientSecret,
                        access_token = token
                    }))
                    : new TikTokRequest("POST", TikTokApi.RevokeUrl, Form: new Dictionary<string, string>
                    {
                        ["client_key"] = app.ClientKey,
                        ["client_secret"] = app.ClientSecret,
                        ["token"] = token
                    }), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { /* token ilegible: se borra igual */ }
        }
        c.IsDeleted = true;
        c.DeletedAt = _clock.GetUtcNow();
        c.AccessTokenEncrypted = null;
        c.RefreshTokenEncrypted = null;
        return await GuardarAsync(c, "tiktok-connection.delete", ct);
    }

    // ------------------------------------------------------------------ uso interno

    public async Task<(TikTokCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return (null, "La cuenta de TikTok ya no esta conectada."); }
        if (string.IsNullOrEmpty(c.AccessTokenEncrypted)) { return (null, "La cuenta de TikTok no tiene acceso: reconectala."); }
        var ahora = _clock.GetUtcNow();
        if (c.AccessExpiresAtUtc is DateTimeOffset exp && exp - ahora > MargenRenovacion)
        {
            var vigente = Descifrar(c.AccessTokenEncrypted);
            var negocios = (await _app.GetCredentialsAsync(ct))?.ApiNegocios == true;
            return vigente is null ? (null, "No se pudo leer el acceso guardado: reconecta la cuenta de TikTok.") : (new TikTokCanal(c, vigente, negocios), null);
        }
        return await RenovarAsync(c, ct);
    }

    /// <summary>
    /// Renueva el token con el refresh token. TikTok ROTA el refresh token: se guarda el nuevo de inmediato. Si otro
    /// proceso renovo al mismo tiempo (conflicto de Version), se recarga la fila y se usa el token que dejo el otro.
    /// </summary>
    private async Task<(TikTokCanal? Canal, string? Error)> RenovarAsync(MarketingTikTokConnection c, CancellationToken ct)
    {
        var app = await _app.GetCredentialsAsync(ct);
        if (app is null) { return (null, "La app de TikTok de la plataforma no esta configurada: no se puede renovar el acceso."); }
        var refresh = Descifrar(c.RefreshTokenEncrypted);
        if (refresh is null) { return (null, "La cuenta de TikTok no tiene como renovar el acceso: reconectala."); }

        var r = await _api.SendAsync(app.ApiNegocios
            ? new TikTokRequest("POST", TikTokApi.BizRefreshUrl, JsonBody: TikTokApi.Json(new
            {
                client_id = app.ClientKey,
                client_secret = app.ClientSecret,
                grant_type = "refresh_token",
                refresh_token = refresh
            }))
            : new TikTokRequest("POST", TikTokApi.TokenUrl, Form: new Dictionary<string, string>
            {
                ["client_key"] = app.ClientKey,
                ["client_secret"] = app.ClientSecret,
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refresh
            }), ct);
        var tokens = r.Ok ? LeerTokens(r) : null;
        if (tokens is null)
        {
            return (null, "TikTok no renovo el acceso de la cuenta (" + (TikTokErrorPolicy.Traducir(r.ErrorCode) ?? r.Describe())
                + "). Reconecta la cuenta.");
        }
        AplicarTokens(c, tokens);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries) { await entry.ReloadAsync(ct); }
            var otro = Descifrar(c.AccessTokenEncrypted);
            if (otro is null || c.AccessExpiresAtUtc is not DateTimeOffset e || e <= _clock.GetUtcNow())
            {
                return (null, "Hubo un cruce al renovar el acceso a TikTok. Intenta de nuevo en un momento.");
            }
            return (new TikTokCanal(c, otro, app.ApiNegocios), null);
        }
        return (new TikTokCanal(c, tokens.Access, app.ApiNegocios), null);
    }

    // ------------------------------------------------------------------ privados

    private sealed record Tokens(string Access, string? Refresh, int? ExpiresIn, int? RefreshExpiresIn, string OpenId, IReadOnlyList<string> Scopes);

    private static Tokens? LeerTokens(TikTokResult r)
    {
        var access = r.Data("access_token");
        var openId = r.Data("open_id");
        if (string.IsNullOrWhiteSpace(access) || string.IsNullOrWhiteSpace(openId)) { return null; }
        int? exp = int.TryParse(r.Data("expires_in"), out var e) ? e : null;
        int? rexp = int.TryParse(r.Data("refresh_expires_in"), out var re) ? re : null;
        var scopes = (r.Data("scope") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new Tokens(access, r.Data("refresh_token"), exp, rexp, openId, scopes);
    }

    private void AplicarTokens(MarketingTikTokConnection c, Tokens t)
    {
        var ahora = _clock.GetUtcNow();
        c.AccessTokenEncrypted = _secrets.Protect(t.Access);
        c.AccessExpiresAtUtc = ahora.AddSeconds(t.ExpiresIn ?? 7200);
        if (!string.IsNullOrWhiteSpace(t.Refresh))
        {
            c.RefreshTokenEncrypted = _secrets.Protect(t.Refresh);
            c.RefreshExpiresAtUtc = t.RefreshExpiresIn is int rs ? ahora.AddSeconds(rs) : c.RefreshExpiresAtUtc;
        }
        if (t.Scopes.Count > 0) { c.Scopes = MarketingService.Clip(string.Join(',', t.Scopes), 500); }
    }

    private string? Descifrar(string? cifrado)
    {
        if (string.IsNullOrEmpty(cifrado)) { return null; }
        try { return _secrets.Unprotect(cifrado); }
        catch { return null; }
    }

    private static TikTokCreatorInfoDto Vacio(string error)
        => new(null, null, null, Array.Empty<string>(), false, false, false, null, error);

    private async Task<MarketingResult> GuardarAsync(MarketingTikTokConnection c, string accion, CancellationToken ct)
    {
        _audit.Write(_tenant.UserId ?? Guid.Empty, accion, nameof(MarketingTikTokConnection), c.Id, previousValue: null,
            newValue: new { c.OpenId, c.Username, c.DisplayName, paused = c.PausedAtUtc is not null, c.IsDeleted },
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

    private async Task<string?> NombreActualAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid platformUserId) { return null; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.PlatformUserId == platformUserId)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
        return u is null ? null : MarketingService.Clip(string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, 150);
    }

    private static TikTokConnectionDto Map(MarketingTikTokConnection c) => new(c.Id, c.OpenId, c.Username, c.DisplayName, c.AvatarUrl,
        c.AccessExpiresAtUtc, c.RefreshExpiresAtUtc, c.Scopes, c.LastValidatedAtUtc, c.PausedAtUtc, c.PausedReason, c.MaxPorDia,
        c.MinutosEntre, c.MinutosVariacion, c.HoraInicio, c.HoraFin, c.RevisarPromesasSalud, c.Version);
}

internal static class TikTokStringExt
{
    public static string? NullIfEmpty(this string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
