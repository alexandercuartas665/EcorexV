using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Microsoft.AspNetCore.DataProtection;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Entrega de medios del Estudio de contenido (ADR-0217).
/// - /marketing/medio/{fileId}: imagen o video para verlo DENTRO de la app (sesion + permiso Ver de "marketing"),
///   por streaming con rangos HTTP (adelantar un video sin cargarlo en memoria). Tenant-scoped.
/// - /mk/{fileId}{ext}: la MISMA pieza por una ruta PUBLICA y anonima para que los canales (Evolution descarga el
///   medio del estado; despues Meta) la bajen sin sesion. Solo sirve archivos del modulo "marketing"; la llave es
///   un Guid no adivinable. Contenido inmutable -> cache larga.
/// </summary>
public static class MarketingEndpoints
{
    public const string ModuleKey = "marketing";
    public const string ViewPolicy = "Perm:marketing:View";
    public const string CreatePolicy = "Perm:marketing:Create";
    public const string EditPolicy = "Perm:marketing:Edit";
    public const string DeletePolicy = "Perm:marketing:Delete";

    public static void MapMarketingEndpoints(WebApplication app)
    {
        app.MapGet("/marketing/medio/{fileId:guid}", async (Guid fileId, HttpContext http, IFileStorageService files, CancellationToken ct) =>
        {
            var meta = await files.GetAsync(fileId, ct);
            if (meta is null || meta.Module != MarketingRules.FileModule) { return Results.NotFound(); }
            var file = await files.OpenReadAsync(fileId, ct);
            if (file is null) { return Results.NotFound(); }
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Response.Headers.CacheControl = "private, max-age=3600";
            var dl = http.Request.Query.ContainsKey("dl");
            return Results.File(file.Content, file.ContentType, fileDownloadName: dl ? file.FileName : null, enableRangeProcessing: true);
        }).RequireAuthorization(ViewPolicy);

        app.MapMethods("/mk/{name}", new[] { HttpMethods.Get, HttpMethods.Head }, async (string name, HttpContext http, IFileStorageService files,
            ITikTokAppConfigService tiktokApp, CancellationToken ct) =>
        {
            var stem = Path.GetFileNameWithoutExtension(name ?? string.Empty);
            if (stem.Length != 32 || !Guid.TryParseExact(stem, "N", out var fileId))
            {
                // ADR-0255: archivo de firma con el que TikTok API for Business verifica el prefijo /mk/ (es publico).
                if (TikTokApi.NombreArchivoFirmaValido(name) && await tiktokApp.ArchivoFirmaAsync(ct) is { } firma
                    && string.Equals(firma.Archivo, name, StringComparison.Ordinal))
                {
                    http.Response.Headers.CacheControl = "no-store";
                    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                    return Results.Text(firma.Firma, "text/plain");
                }
                return Results.NotFound();
            }
            var file = await files.OpenReadPublicAsync(fileId, MarketingRules.FileModule, ct);
            if (file is null) { return Results.NotFound(); }
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(file.Content, file.ContentType, enableRangeProcessing: true);
        }).AllowAnonymous();

        // ADR-0227: boton "Conectar con Facebook". El state va firmado (DataProtection, 10 min) con tenant + usuario
        // + nonce, y el nonce ademas en una cookie HttpOnly: el callback solo acepta su propio flujo. Los tokens de
        // Meta nunca pasan por la URL: el servicio deja las paginas candidatas en memoria bajo el nonce.
        app.MapGet(MetaConnectPath, async (HttpContext http, IMetaConnectionService svc, ITenantContext tenant,
            IDataProtectionProvider dp, CancellationToken ct) =>
        {
            if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid userId)
            {
                return Results.Redirect(ConexionesUrl(error: "No hay empresa activa."));
            }
            var nonce = Guid.NewGuid().ToString("N");
            var state = Protector(dp).Protect($"{tenantId:N}.{userId:N}.{nonce}", MetaStateLifetime);
            // ADR-0265: ?anuncios=1 pide tambien los permisos de publicidad (boton "Conectar cuenta publicitaria").
            var url = await svc.UrlAutorizacionAsync(MetaRedirectUri(http), state, http.Request.Query["anuncios"] == "1", ct);
            if (url is null)
            {
                return Results.Redirect(ConexionesUrl(error: "La conexion con Facebook no esta habilitada en la plataforma. Usa \"Agregar con token\"."));
            }
            http.Response.Cookies.Append(MetaNonceCookie, nonce, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps,
                MaxAge = MetaStateLifetime,
                Path = "/marketing/meta"
            });
            return Results.Redirect(url);
        }).RequireAuthorization(EditPolicy);

        app.MapGet(MetaCallbackPath, async (HttpContext http, IMetaConnectionService svc, ITenantContext tenant,
            IDataProtectionProvider dp, CancellationToken ct) =>
        {
            var q = http.Request.Query;
            var cookie = http.Request.Cookies[MetaNonceCookie];
            http.Response.Cookies.Delete(MetaNonceCookie, new CookieOptions { Path = "/marketing/meta" });
            if (!string.IsNullOrEmpty(q["error"]))
            {
                var motivo = q["error_reason"].ToString() == "user_denied" ? "Cancelaste la autorizacion en Facebook." : "Facebook no autorizo la conexion.";
                return Results.Redirect(ConexionesUrl(error: motivo));
            }
            if (!TryReadState(dp, q["state"], out var stTenant, out var stUser, out var stNonce)
                || string.IsNullOrEmpty(cookie) || !string.Equals(cookie, stNonce, StringComparison.Ordinal)
                || tenant.TenantId != stTenant || tenant.UserId != stUser)
            {
                return Results.Redirect(ConexionesUrl(error: "La autorizacion de Facebook vencio o no corresponde a esta sesion. Intenta de nuevo."));
            }
            var code = q["code"].ToString();
            if (string.IsNullOrWhiteSpace(code)) { return Results.Redirect(ConexionesUrl(error: "Facebook no devolvio el codigo de autorizacion.")); }
            var r = await svc.CompletarOAuthAsync(code, MetaRedirectUri(http), ct);
            return Results.Redirect(r.Ok ? ConexionesUrl(elegir: r.Nonce) : ConexionesUrl(error: r.Error));
        }).RequireAuthorization(EditPolicy);

        // ADR-0229: boton "Conectar con TikTok". Mismo esquema que Meta: state firmado (10 min) con tenant + usuario +
        // nonce, nonce tambien en cookie HttpOnly. El servicio canjea el code y guarda la cuenta (tokens cifrados).
        app.MapGet(TikTokConnectPath, async (HttpContext http, ITikTokConnectionService svc, ITenantContext tenant,
            IDataProtectionProvider dp, CancellationToken ct) =>
        {
            if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid userId)
            {
                return Results.Redirect(ConexionesUrl(error: "No hay empresa activa."));
            }
            var nonce = Guid.NewGuid().ToString("N");
            var state = Protector(dp, TikTokPurpose).Protect($"{tenantId:N}.{userId:N}.{nonce}", MetaStateLifetime);
            var url = await svc.UrlAutorizacionAsync(TikTokRedirectUri(http), state, ct);
            if (url is null)
            {
                return Results.Redirect(ConexionesUrl(error: "La conexion con TikTok no esta habilitada en la plataforma."));
            }
            http.Response.Cookies.Append(TikTokNonceCookie, nonce, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps,
                MaxAge = MetaStateLifetime,
                Path = "/marketing/tiktok"
            });
            return Results.Redirect(url);
        }).RequireAuthorization(EditPolicy);

        app.MapGet(TikTokCallbackPath, async (HttpContext http, ITikTokConnectionService svc, ITenantContext tenant,
            IDataProtectionProvider dp, CancellationToken ct) =>
        {
            var q = http.Request.Query;
            var cookie = http.Request.Cookies[TikTokNonceCookie];
            http.Response.Cookies.Delete(TikTokNonceCookie, new CookieOptions { Path = "/marketing/tiktok" });
            if (!string.IsNullOrEmpty(q["error"]))
            {
                var motivo = q["error"].ToString() == "access_denied" ? "Cancelaste la autorizacion en TikTok." : "TikTok no autorizo la conexion.";
                return Results.Redirect(ConexionesUrl(error: motivo));
            }
            if (!TryReadState(dp, TikTokPurpose, q["state"], out var stTenant, out var stUser, out var stNonce)
                || string.IsNullOrEmpty(cookie) || !string.Equals(cookie, stNonce, StringComparison.Ordinal)
                || tenant.TenantId != stTenant || tenant.UserId != stUser)
            {
                return Results.Redirect(ConexionesUrl(error: "La autorizacion de TikTok vencio o no corresponde a esta sesion. Intenta de nuevo."));
            }
            var code = q["code"].ToString();
            if (string.IsNullOrWhiteSpace(code)) { return Results.Redirect(ConexionesUrl(error: "TikTok no devolvio el codigo de autorizacion.")); }
            var r = await svc.CompletarOAuthAsync(code, TikTokRedirectUri(http), ct);
            return Results.Redirect(r.Ok ? "/marketing?tab=conexiones&tiktok=ok" : ConexionesUrl(error: r.Error));
        }).RequireAuthorization(EditPolicy);
    }

    public const string TikTokConnectPath = "/marketing/tiktok/conectar";
    public const string TikTokCallbackPath = "/marketing/tiktok/callback";
    private const string TikTokNonceCookie = "mk_tiktok_nonce";
    private const string TikTokPurpose = "marketing.tiktok.oauth.v1";
    private const string MetaPurpose = "marketing.meta.oauth.v1";

    /// <summary>Redirect URI que se registra en la app de TikTok (misma que se manda al dialogo y al canje).</summary>
    public static string TikTokRedirectUri(HttpContext http) => $"{http.Request.Scheme}://{http.Request.Host}{TikTokCallbackPath}";

    public const string MetaConnectPath = "/marketing/meta/conectar";

    /// <summary>ADR-0265: mismo boton de Meta pidiendo tambien los permisos de publicidad.</summary>
    public const string MetaConnectAdsPath = MetaConnectPath + "?anuncios=1";
    public const string MetaCallbackPath = "/marketing/meta/callback";
    private const string MetaNonceCookie = "mk_meta_nonce";
    private static readonly TimeSpan MetaStateLifetime = TimeSpan.FromMinutes(10);

    /// <summary>Redirect URI que se registra en la app de Meta (misma que se manda al dialogo y al canje).</summary>
    public static string MetaRedirectUri(HttpContext http) => $"{http.Request.Scheme}://{http.Request.Host}{MetaCallbackPath}";

    private static string ConexionesUrl(string? error = null, string? elegir = null)
    {
        var url = "/marketing?tab=conexiones";
        if (!string.IsNullOrWhiteSpace(elegir)) { url += "&elegir=" + Uri.EscapeDataString(elegir); }
        if (!string.IsNullOrWhiteSpace(error))
        {
            url += "&metaerror=" + Uri.EscapeDataString(error.Length > 300 ? error[..300] : error);
        }
        return url;
    }

    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider dp, string purpose = MetaPurpose)
        => dp.CreateProtector(purpose).ToTimeLimitedDataProtector();

    private static bool TryReadState(IDataProtectionProvider dp, string? state, out Guid tenantId, out Guid userId, out string nonce)
        => TryReadState(dp, MetaPurpose, state, out tenantId, out userId, out nonce);

    private static bool TryReadState(IDataProtectionProvider dp, string purpose, string? state, out Guid tenantId, out Guid userId, out string nonce)
    {
        tenantId = Guid.Empty;
        userId = Guid.Empty;
        nonce = string.Empty;
        if (string.IsNullOrWhiteSpace(state) || state.Length > 800) { return false; }
        try
        {
            var parts = Protector(dp, purpose).Unprotect(state).Split('.');
            if (parts.Length != 3) { return false; }
            nonce = parts[2];
            return Guid.TryParseExact(parts[0], "N", out tenantId) && Guid.TryParseExact(parts[1], "N", out userId) && nonce.Length == 32;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }
}
