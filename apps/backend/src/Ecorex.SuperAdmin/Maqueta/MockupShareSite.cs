using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.SuperAdmin.Auth;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;

namespace Ecorex.SuperAdmin.Maqueta;

/// <summary>
/// Sitio publico de un enlace de maqueta (ADR-0259): /mq/{token}/... Sin acceso muestra la pagina de la clave; con la
/// clave correcta deja una cookie firmada, HttpOnly y limitada a la ruta de ESE enlace, y sirve la version actual desde
/// la misma cache que el editor. En CADA archivo se vuelve a mirar el enlace en la BD: desactivarlo, vencerlo o cambiarle
/// la clave corta tambien a quien ya habia entrado. No pasa por Blazor ni usa la sesion de ECOREX.
/// Si el enlace recibe sugerencias (ADR-0261), la raiz abre un marco con la maqueta en un iframe y la barra para dejar
/// comentarios; la maqueta en si se sirve igual, sin tocarla.
/// </summary>
public static class MockupShareSite
{
    public const string PathPrefix = "/mq";
    public const string CookieName = "ecorex.mq";

    /// <summary>Lo que dura la entrada sin volver a pedir la clave (nunca mas alla del vencimiento del enlace).</summary>
    public static readonly TimeSpan AccessDuration = TimeSpan.FromHours(12);

    private const string ProtectorPurpose = "Ecorex.MockupShareAccess.v1";
    private const long MaxFormBytes = 4 * 1024;

    /// <summary>Listar (GET) y enviar (POST) sugerencias. Prefijo propio para no chocar con archivos de la maqueta.</summary>
    public const string SuggestionsSubPath = "/_ecx/sugerencias";

    /// <summary>Captura en base64 (4/3 de su tamano) mas los textos.</summary>
    private const long MaxSuggestionBytes = MockupSuggestionService.MaxCaptureBytes * 4L / 3 + 64 * 1024;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private sealed record SuggestionBody(string? Autor, string? Texto, string? Archivo, string? Pantalla, string? Selector, string? Tag,
        string? TextoElemento, string? Ventana, string? Captura);

    /// <summary>Ruta del enlace: /mq/{token}.</summary>
    public static string PathFor(string token) => $"{PathPrefix}/{token}";

    /// <summary>True si es un intento de clave o una sugerencia (lo que limita por IP el limitador global).</summary>
    public static bool IsUnlockAttempt(HttpContext ctx)
        => HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Path.StartsWithSegments(PathPrefix);

    /// <summary>Middleware del area /mq. Va DESPUES de UseRateLimiter (tope de intentos por IP).</summary>
    public static IApplicationBuilder UseMockupShareSite(this IApplicationBuilder app)
        => app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments(PathPrefix, StringComparison.OrdinalIgnoreCase),
            branch => branch.Run(HandleAsync));

    /// <summary>/mq/{token}[/resto] -> (token, "/resto"). El token distingue mayusculas.</summary>
    public static bool TryParsePath(PathString path, out string token, out PathString subPath)
    {
        token = string.Empty;
        subPath = PathString.Empty;
        if (!path.StartsWithSegments(PathPrefix, StringComparison.OrdinalIgnoreCase, out var rest) || !rest.HasValue || rest.Value!.Length < 2) { return false; }
        var value = rest.Value;
        var slash = value.IndexOf('/', 1);
        token = slash < 0 ? value[1..] : value[1..slash];
        subPath = slash < 0 ? PathString.Empty : new PathString(value[slash..]);
        return token.Length is > 0 and <= 64 && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
    }

    /// <summary>
    /// La maqueta la sube un tenant y comparte dominio con la consola. Una maqueta necesita correr su JS y leer sus propios
    /// iframes (los manuales lo hacen), asi que no se puede aislar con sandbox: se le cierra el paso al RESTO del dominio.
    /// Peticiones, iframes y formularios solo dentro de su enlace; y COOP corta el acceso a ventanas de la consola. Asi un
    /// enlace abierto por alguien con sesion en ECOREX (de esta u otra empresa) no puede actuar en su nombre.
    /// </summary>
    public static string BuildCsp(string siteRoot)
        => $"connect-src {siteRoot} data: blob:; frame-src {siteRoot} data: blob:; object-src {siteRoot}; "
           + $"form-action {siteRoot.TrimEnd('/')} {siteRoot}; "
           + "worker-src blob:; base-uri 'self'; frame-ancestors 'self'";

    private static async Task HandleAsync(HttpContext ctx)
    {
        var res = ctx.Response;
        if (!TryParsePath(ctx.Request.Path, out var token, out var subPath))
        {
            SetSecurityHeaders(ctx, null);
            await WriteMessageAsync(ctx, StatusCodes.Status404NotFound, UnavailableTitle, UnavailableText);
            return;
        }
        var linkPath = ctx.Request.PathBase.Add(PathFor(token)).ToUriComponent();
        SetSecurityHeaders(ctx, $"{ctx.Request.Scheme}://{ctx.Request.Host.ToUriComponent()}{linkPath}/");

        var isRead = HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method);
        if (!isRead && !HttpMethods.IsPost(ctx.Request.Method))
        {
            res.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        var shares = ctx.RequestServices.GetRequiredService<IMockupShareService>();
        var (lookup, target) = await shares.ResolveAsync(token, ctx.RequestAborted);
        if (target is null)
        {
            await (lookup == MockupShareLookup.Expired
                ? WriteMessageAsync(ctx, StatusCodes.Status410Gone, "El enlace venci&oacute;", "P&iacute;dele a quien te lo envi&oacute; que lo renueve.")
                : WriteMessageAsync(ctx, StatusCodes.Status404NotFound, UnavailableTitle, UnavailableText));
            return;
        }

        var protector = ctx.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(ProtectorPurpose).ToTimeLimitedDataProtector();
        if (subPath.Equals(SuggestionsSubPath, StringComparison.OrdinalIgnoreCase))
        {
            await SuggestionsAsync(ctx, target, isRead, HasAccess(ctx, protector, target));
            return;
        }
        if (!isRead)
        {
            await UnlockAsync(ctx, shares, protector, token, target, linkPath);
            return;
        }
        if (!HasAccess(ctx, protector, target))
        {
            // Una pantalla pide la clave ahi mismo; un css/js/imagen suelto solo responde 401.
            if (IsPage(subPath)) { await WritePasswordPageAsync(ctx, StatusCodes.Status200OK, null); }
            else { res.StatusCode = StatusCodes.Status401Unauthorized; }
            return;
        }
        await ServeAsync(ctx, target, subPath, linkPath);
    }

    private static async Task UnlockAsync(HttpContext ctx, IMockupShareService shares, ITimeLimitedDataProtector protector, string token,
        MockupShareTarget target, string linkPath)
    {
        var sizeLimit = ctx.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeLimit is { IsReadOnly: false }) { sizeLimit.MaxRequestBodySize = MaxFormBytes; }
        if (!ctx.Request.HasFormContentType || ctx.Request.ContentLength is null or > MaxFormBytes)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        var form = await ctx.Request.ReadFormAsync(ctx.RequestAborted);
        switch (await shares.UnlockAsync(token, form["clave"].ToString(), ctx.RequestAborted))
        {
            case MockupShareUnlock.Ok:
                var now = DateTimeOffset.UtcNow;
                var until = target.ExpiresAt < now + AccessDuration ? target.ExpiresAt : now + AccessDuration;
                ctx.Response.Cookies.Append(CookieName, protector.Protect(AccessPayload(target), until), new CookieOptions
                {
                    HttpOnly = true,
                    Secure = ctx.Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = linkPath,
                    Expires = until,
                    IsEssential = true
                });
                ctx.Response.StatusCode = StatusCodes.Status303SeeOther;
                // Quien entro por una pantalla concreta la ve dentro del marco de sugerencias; un iframe se queda donde estaba.
                ctx.Response.Headers.Location = target.AllowSuggestions && !IsInsideFrame(ctx)
                    ? linkPath + (TryParsePath(ctx.Request.Path, out _, out var asked) && asked.HasValue && asked.Value != "/" ? "#" + asked.ToUriComponent() : string.Empty)
                    : ctx.Request.PathBase.Add(ctx.Request.Path).ToUriComponent() + ctx.Request.QueryString.ToUriComponent();
                break;
            case MockupShareUnlock.WrongPassword:
                await WritePasswordPageAsync(ctx, StatusCodes.Status401Unauthorized, "La clave no es correcta.");
                break;
            case MockupShareUnlock.Locked:
                await WritePasswordPageAsync(ctx, StatusCodes.Status429TooManyRequests,
                    $"Demasiados intentos. Vuelve a probar en {(int)MockupShareService.LockDuration.TotalMinutes} minutos.");
                break;
            default:
                await WriteMessageAsync(ctx, StatusCodes.Status404NotFound, UnavailableTitle, UnavailableText);
                break;
        }
    }

    private static async Task ServeAsync(HttpContext ctx, MockupShareTarget target, PathString subPath, string linkPath)
    {
        // Scope propio con la empresa del ENLACE: aunque quien abre tenga sesion en otra, el filtro global mira esta.
        using var ambient = AmbientTenantContext.Begin(target.TenantId);
        await using var scope = ctx.RequestServices.CreateAsyncScope();
        var mockup = await scope.ServiceProvider.GetRequiredService<IMockupService>().ResolveForServingAsync(target.Slug, null, ctx.RequestAborted);
        if (mockup is null)
        {
            await WriteMessageAsync(ctx, StatusCodes.Status404NotFound, UnavailableTitle, UnavailableText);
            return;
        }
        if (!subPath.HasValue || subPath.Value == "/")
        {
            var entry = mockup.EntryPath == MockupService.AnotadorEntry ? "index.html" : mockup.EntryPath;
            if (target.AllowSuggestions && !IsInsideFrame(ctx))
            {
                await WriteShellAsync(ctx, target.ProjectName, linkPath + "/", entry);
                return;
            }
            ctx.Response.Redirect(linkPath + new PathString("/" + entry).ToUriComponent());
            return;
        }
        var cache = ctx.RequestServices.GetRequiredService<MockupSiteCache>();
        var root = await cache.EnsureExtractedAsync(mockup, scope.ServiceProvider.GetRequiredService<IFileStorageService>());
        if (await cache.TryServeAsync(ctx, mockup.VersionId, root, subPath)) { return; }
        if (IsPage(subPath)) { await WriteMessageAsync(ctx, StatusCodes.Status404NotFound, "Esta pantalla no existe", "La maqueta no tiene esa pantalla."); }
        else { ctx.Response.StatusCode = StatusCodes.Status404NotFound; }
    }

    private static bool IsInsideFrame(HttpContext ctx) => ctx.Request.Headers["Sec-Fetch-Dest"].ToString() is "iframe" or "frame";

    /// <summary>Sugerencias del enlace. La cookie es SameSite=Lax y el cuerpo es JSON: otro sitio no puede enviarlas por el visitante.</summary>
    private static async Task SuggestionsAsync(HttpContext ctx, MockupShareTarget target, bool isRead, bool hasAccess)
    {
        if (!target.AllowSuggestions) { ctx.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        if (!hasAccess)
        {
            await WriteErrorAsync(ctx, StatusCodes.Status401Unauthorized, "Tu acceso termin\u00f3. Recarga la p\u00e1gina y escribe la clave.");
            return;
        }
        MockupSuggestionInput? input = null;
        if (!isRead)
        {
            var sizeLimit = ctx.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (sizeLimit is { IsReadOnly: false }) { sizeLimit.MaxRequestBodySize = MaxSuggestionBytes; }
            if (!ctx.Request.HasJsonContentType()) { ctx.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType; return; }
            if (ctx.Request.ContentLength is null or > MaxSuggestionBytes)
            {
                await WriteErrorAsync(ctx, StatusCodes.Status413PayloadTooLarge, "La sugerencia es demasiado grande.");
                return;
            }
            try
            {
                if (await ctx.Request.ReadFromJsonAsync<SuggestionBody>(Json, ctx.RequestAborted) is { } b)
                {
                    input = new MockupSuggestionInput(b.Autor, b.Texto, b.Archivo, b.Pantalla, b.Selector, b.Tag, b.TextoElemento, b.Ventana,
                        string.IsNullOrEmpty(b.Captura) ? null : Convert.FromBase64String(b.Captura));
                }
            }
            catch (Exception ex) when (ex is JsonException or FormatException) { /* cuerpo roto: 400 abajo */ }
            if (input is null)
            {
                await WriteErrorAsync(ctx, StatusCodes.Status400BadRequest, "No se pudo leer la sugerencia.");
                return;
            }
        }

        using var ambient = AmbientTenantContext.Begin(target.TenantId);
        await using var scope = ctx.RequestServices.CreateAsyncScope();
        var suggestions = scope.ServiceProvider.GetRequiredService<IMockupSuggestionService>();
        if (input is null)
        {
            await ctx.Response.WriteAsJsonAsync(await suggestions.ListForLinkAsync(target.LinkId, ctx.RequestAborted), Json, ctx.RequestAborted);
            return;
        }
        // Sin RequestAborted: si el visitante cierra la pestana al enviar, la sugerencia no queda a medias.
        var saved = await suggestions.SubmitAsync(target.LinkId, input);
        if (saved.IsOk)
        {
            ctx.Response.StatusCode = StatusCodes.Status201Created;
            await ctx.Response.WriteAsJsonAsync(saved.Value, Json, ctx.RequestAborted);
            return;
        }
        await WriteErrorAsync(ctx, saved.Status switch
        {
            TaskCoreStatus.NotFound => StatusCodes.Status404NotFound,
            TaskCoreStatus.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        }, saved.Error ?? "No se pudo guardar la sugerencia.");
    }

    private static Task WriteErrorAsync(HttpContext ctx, int status, string error)
    {
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(new { error }, Json, ctx.RequestAborted);
    }

    private static string AccessPayload(MockupShareTarget target) => $"{target.LinkId:N}|{target.AccessStamp}";

    private static bool HasAccess(HttpContext ctx, ITimeLimitedDataProtector protector, MockupShareTarget target)
    {
        if (!ctx.Request.Cookies.TryGetValue(CookieName, out var cookie) || string.IsNullOrEmpty(cookie)) { return false; }
        try { return protector.Unprotect(cookie) == AccessPayload(target); }
        catch (CryptographicException) { return false; }
    }

    private static bool IsPage(PathString subPath)
    {
        var ext = Path.GetExtension(subPath.Value ?? string.Empty);
        return ext.Length == 0 || ext.Equals(".html", StringComparison.OrdinalIgnoreCase) || ext.Equals(".htm", StringComparison.OrdinalIgnoreCase);
    }

    private static void SetSecurityHeaders(HttpContext ctx, string? siteRoot)
        => ctx.Response.OnStarting(() =>
        {
            var h = ctx.Response.Headers;
            // Nada de caches compartidas ni buscadores, y el token de la URL no sale en el Referer hacia terceros.
            h.CacheControl = "private, no-cache";
            h["X-Robots-Tag"] = "noindex, nofollow";
            h["Referrer-Policy"] = "same-origin";
            h.XContentTypeOptions = "nosniff";
            h.XFrameOptions = "SAMEORIGIN";
            h["Cross-Origin-Opener-Policy"] = "same-origin";
            h.ContentSecurityPolicy = siteRoot is null ? "default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'self'" : BuildCsp(siteRoot);
            return Task.CompletedTask;
        });

    // ---- Paginas (HTML propio, sin Blazor ni archivos externos) ----

    private const string UnavailableTitle = "Este enlace no est&aacute; disponible";
    private const string UnavailableText = "Puede estar incompleto o desactivado. P&iacute;dele uno nuevo a quien te lo envi&oacute;.";

    private static Task WriteMessageAsync(HttpContext ctx, int status, string titleHtml, string textHtml)
        => WriteHtmlAsync(ctx, status, titleHtml, $"<h1>{titleHtml}</h1><p>{textHtml}</p>");

    private static Task WritePasswordPageAsync(HttpContext ctx, int status, string? error)
    {
        var alert = error is null ? string.Empty : $"<div class=\"err\" id=\"err\" role=\"alert\">{WebUtility.HtmlEncode(error)}</div>";
        var described = error is null ? string.Empty : " aria-invalid=\"true\" aria-describedby=\"err\"";
        return WriteHtmlAsync(ctx, status, "Maqueta protegida", $"""
            <h1>Maqueta protegida</h1>
            <p>Escribe la clave que te compartieron para verla.</p>
            <form method="post" autocomplete="off">
            <label for="clave">Clave</label>
            <input id="clave" name="clave" type="password" maxlength="{MockupShareService.MaxPasswordLength}" autocomplete="off" required autofocus{described}>
            {alert}
            <button type="submit">Ver la maqueta</button>
            </form>
            """);
    }

    /// <summary>
    /// Marco del enlace que recibe sugerencias: barra arriba y la maqueta en un iframe de su mismo enlace. La logica vive en
    /// js/maqueta-sugerencias.js, que reutiliza el selector de elementos del editor (js/maqueta-agente.js).
    /// </summary>
    private static Task WriteShellAsync(HttpContext ctx, string projectName, string siteRoot, string entry)
    {
        ctx.Response.ContentType = "text/html; charset=utf-8";
        if (HttpMethods.IsHead(ctx.Request.Method)) { return Task.CompletedTask; }
        var name = WebUtility.HtmlEncode(projectName);
        return ctx.Response.WriteAsync($"""
            <!DOCTYPE html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{name}</title>
            <link rel="stylesheet" href="/css/maqueta-sugerencias.css?v=1">
            </head><body data-base="{WebUtility.HtmlEncode(siteRoot)}" data-entry="{WebUtility.HtmlEncode(entry)}">
            <header class="bar" id="bar">
            <strong class="name" title="{name}">{name}</strong>
            <button type="button" class="btn" id="toggle" aria-expanded="false" aria-controls="panel">Sugerencias <span class="count" id="count" hidden></span></button>
            <button type="button" class="btn primary" id="start">Sugerir un cambio</button>
            </header>
            <div class="bar picking" id="picking" hidden>
            <span class="tip" id="tip" role="status">Toca lo que quieres cambiar</span>
            <button type="button" class="btn" id="whole">Comentar toda la pantalla</button>
            <button type="button" class="btn" id="cancel">Cancelar</button>
            </div>
            <div class="stage">
            <iframe id="frame" title="{name}"></iframe>
            <aside class="panel" id="panel" aria-label="Sugerencias" hidden>
            <div class="panel-head"><h1 id="panel-title">Sugerencias</h1><button type="button" class="close" id="close" aria-label="Cerrar">&times;</button></div>
            <form id="form" hidden novalidate>
            <div class="target"><img id="shot" alt="Captura de lo que elegiste" hidden><div><div id="target-page" class="where"></div><div id="target-el" class="el"></div><div id="shot-state" class="hint"></div></div></div>
            <label for="author">Tu nombre</label>
            <input id="author" maxlength="{MockupSuggestionService.MaxAuthorLength}" autocomplete="name" required>
            <label for="text">&iquest;Qu&eacute; cambiar&iacute;as?</label>
            <textarea id="text" maxlength="{MockupSuggestionService.MaxTextLength}" rows="5" required></textarea>
            <p class="hint">Tu nombre y tu comentario los ve el equipo y quien entre con este mismo enlace.</p>
            <div class="err" id="err" role="alert" hidden></div>
            <div class="actions"><button type="submit" class="btn primary" id="send">Enviar</button><button type="button" class="btn" id="discard">Descartar</button></div>
            </form>
            <div id="done" class="done" role="status" hidden></div>
            <ul id="list" class="list"></ul>
            <p id="empty" class="hint empty" hidden>A&uacute;n no hay sugerencias. Pulsa <b>Sugerir un cambio</b> y toca lo que quieras comentar.</p>
            </aside>
            </div>
            <script src="/js/maqueta-sugerencias.js?v=1"></script>
            </body></html>
            """, ctx.RequestAborted);
    }

    private static Task WriteHtmlAsync(HttpContext ctx, int status, string titleHtml, string bodyHtml)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        if (HttpMethods.IsHead(ctx.Request.Method)) { return Task.CompletedTask; }
        return ctx.Response.WriteAsync($$"""
            <!DOCTYPE html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{titleHtml}}</title>
            <style>
            *{box-sizing:border-box}
            body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;padding:20px;background:#fafafa;color:#1b1b1e;font:15px/1.5 'Hanken Grotesk',system-ui,-apple-system,'Segoe UI',sans-serif}
            main{width:100%;max-width:380px;background:#fff;border:1px solid rgba(20,20,25,.12);border-radius:14px;padding:28px}
            h1{margin:0 0 6px;font-size:20px;line-height:1.3;font-weight:650}
            p{margin:0;color:#5c5c66}
            form{margin-top:20px}
            label{display:block;margin-bottom:6px;font-size:13px;font-weight:600}
            input{width:100%;height:44px;padding:0 12px;border:1px solid rgba(20,20,25,.3);border-radius:10px;font:inherit;font-size:16px;color:inherit;background:#fff}
            input:focus-visible,button:focus-visible{outline:2px solid #2563eb;outline-offset:2px}
            input[aria-invalid]{border-color:#c81e40}
            .err{margin-top:8px;font-size:13.5px;color:#c81e40}
            button{width:100%;height:44px;margin-top:16px;border:0;border-radius:10px;background:#1b1b1e;color:#fff;font:inherit;font-weight:600;cursor:pointer}
            button:hover{background:#000}
            </style></head><body><main>{{bodyHtml}}</main></body></html>
            """, ctx.RequestAborted);
    }
}
