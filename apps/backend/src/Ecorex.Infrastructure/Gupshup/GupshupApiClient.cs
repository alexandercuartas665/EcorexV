using System.Net.Http.Json;
using System.Text.Json;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Ecorex.Infrastructure.Gupshup;

/// <summary>
/// Implementacion de IGupshupApiClient (ADR-0215). Self-serve contra api.gupshup.io (header <c>apikey</c>,
/// form-urlencoded); partner contra partner.gupshup.io (header <c>Authorization</c> con el token de la app,
/// envio v3 en formato Meta). El secreto llega ya descifrado por llamada; NUNCA se loguea (repo publico).
/// Errores HTTP -> Error en el resultado, sin throw.
/// </summary>
internal sealed class GupshupApiClient : IGupshupApiClient
{
    private const string SelfServeBase = "https://api.gupshup.io";
    private const string PartnerBase = "https://partner.gupshup.io";
    private const int PageSize = 100;
    private const int MaxPages = 20;

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GupshupApiClient> _logger;

    // ECOREX_GUPSHUP_TRACE=1: registra cada request (secreto redactado) y su respuesta. Off por defecto.
    private static readonly bool TraceEnabled = ReadTraceFlag();

    public GupshupApiClient(HttpClient http, IMemoryCache cache, ILogger<GupshupApiClient> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    private static bool ReadTraceFlag()
    {
        var v = Environment.GetEnvironmentVariable("ECOREX_GUPSHUP_TRACE");
        return !string.IsNullOrWhiteSpace(v) && (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
    }

    // ===== Validar ===========================================================================

    public async Task<GupshupCheckResult> CheckAsync(GupshupCreds creds, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(creds.AppId)) { return new GupshupCheckResult(false, null, "Falta el App ID de Gupshup."); }
        if (creds.IsPartner)
        {
            var r = await SendAsync(creds, HttpMethod.Get, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/wallet/balance", null, cancellationToken);
            if (!r.Ok) { return new GupshupCheckResult(false, null, r.Error); }
            string? detail = null;
            if (r.Doc?.RootElement.TryGetProperty("walletResponse", out var w) == true && w.ValueKind == JsonValueKind.Object)
            {
                detail = $"Saldo {Raw(w, "currentBalance")} {Str(w, "currency")}".Trim();
            }
            r.Doc?.Dispose();
            return new GupshupCheckResult(true, detail, null);
        }

        if (string.IsNullOrWhiteSpace(creds.AppName))
        {
            return new GupshupCheckResult(false, null, "Falta el nombre de la app de Gupshup (src.name).");
        }
        var s = await SendAsync(creds, HttpMethod.Get, $"{SelfServeBase}/wa/app/{Esc(creds.AppId)}/template?pageNo=0&pageSize=1", null, cancellationToken);
        s.Doc?.Dispose();
        return s.Ok ? new GupshupCheckResult(true, null, null) : new GupshupCheckResult(false, null, s.Error);
    }

    // ===== Enviar ============================================================================

    public Task<GupshupSendResult> SendTextAsync(GupshupCreds creds, string toPhone, string text, CancellationToken cancellationToken = default)
        => creds.IsPartner
            ? SendV3Async(creds, GupshupPayloads.V3Text(toPhone, text), cancellationToken)
            : SendSelfServeAsync(creds, "/wa/api/v1/msg",
                GupshupPayloads.SelfServeMessageForm(creds, toPhone, GupshupPayloads.SessionMessageJson(MessageMediaType.None, text, null, null, null)),
                cancellationToken);

    public Task<GupshupSendResult> SendMediaAsync(GupshupCreds creds, string toPhone, MessageMediaType kind, string mediaUrl, string? caption, string? fileName, CancellationToken cancellationToken = default)
        => creds.IsPartner
            ? SendV3Async(creds, GupshupPayloads.V3Media(toPhone, kind, mediaUrl, caption, fileName), cancellationToken)
            : SendSelfServeAsync(creds, "/wa/api/v1/msg",
                GupshupPayloads.SelfServeMessageForm(creds, toPhone, GupshupPayloads.SessionMessageJson(kind, null, mediaUrl, caption, fileName)),
                cancellationToken);

    public Task<GupshupSendResult> SendTemplateAsync(GupshupCreds creds, string toPhone, string templateName, string? templateId, string language,
        IReadOnlyList<string> bodyParams, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null,
        IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default)
    {
        if (creds.IsPartner)
        {
            return SendV3Async(creds, GupshupPayloads.V3Template(toPhone, templateName, language, bodyParams,
                headerMediaType, headerMediaUrl, headerMediaFileName, urlButtons), cancellationToken);
        }
        if (string.IsNullOrWhiteSpace(templateId))
        {
            return Task.FromResult(new GupshupSendResult(false, null,
                $"La plantilla '{templateName}' no tiene id de Gupshup: importala desde Gupshup (Plantillas > Importar) antes de enviarla."));
        }
        return SendSelfServeAsync(creds, "/wa/api/v1/template/msg",
            GupshupPayloads.SelfServeTemplateForm(creds, toPhone, templateId!, bodyParams, headerMediaType, headerMediaUrl, headerMediaFileName),
            cancellationToken);
    }

    public Task<GupshupSendResult> SendReactionAsync(GupshupCreds creds, string toPhone, string messageId, string emoji, CancellationToken cancellationToken = default)
        => creds.IsPartner
            ? SendV3Async(creds, GupshupPayloads.V3Reaction(toPhone, messageId, emoji), cancellationToken)
            : Task.FromResult(new GupshupSendResult(false, null, "Las reacciones en Gupshup solo estan disponibles con cuenta partner."));

    private async Task<GupshupSendResult> SendSelfServeAsync(GupshupCreds creds, string path, IReadOnlyList<KeyValuePair<string, string>> form, CancellationToken ct)
    {
        var r = await SendAsync(creds, HttpMethod.Post, SelfServeBase + path, new FormUrlEncodedContent(form), ct);
        using var doc = r.Doc;
        if (!r.Ok) { return new GupshupSendResult(false, null, r.Error); }
        var root = doc?.RootElement ?? default;
        var status = Str(root, "status");
        if (string.Equals(status, "error", StringComparison.OrdinalIgnoreCase))
        {
            return new GupshupSendResult(false, null, Str(root, "message") ?? "Gupshup rechazo el envio.");
        }
        return new GupshupSendResult(true, Str(root, "messageId"), null);
    }

    private async Task<GupshupSendResult> SendV3Async(GupshupCreds creds, object payload, CancellationToken ct)
    {
        var r = await SendAsync(creds, HttpMethod.Post, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/v3/message", JsonContent.Create(payload), ct);
        using var doc = r.Doc;
        if (!r.Ok) { return new GupshupSendResult(false, null, r.Error); }
        string? id = null;
        if (doc?.RootElement.TryGetProperty("messages", out var msgs) == true && msgs.ValueKind == JsonValueKind.Array && msgs.GetArrayLength() > 0)
        {
            id = Str(msgs[0], "id");
        }
        id ??= Str(doc?.RootElement ?? default, "messageId");
        return new GupshupSendResult(true, id, null);
    }

    // ===== Plantillas ========================================================================

    public async Task<GupshupTemplateListResult> ListTemplatesAsync(GupshupCreds creds, CancellationToken cancellationToken = default)
    {
        var list = new List<WhatsAppRemoteTemplate>();
        if (creds.IsPartner)
        {
            var r = await SendAsync(creds, HttpMethod.Get, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/templates", null, cancellationToken);
            using var doc = r.Doc;
            if (!r.Ok) { return new GupshupTemplateListResult(false, list, r.Error); }
            Collect(doc!.RootElement, list);
            return new GupshupTemplateListResult(true, list, null);
        }

        for (var page = 0; page < MaxPages; page++)
        {
            var r = await SendAsync(creds, HttpMethod.Get,
                $"{SelfServeBase}/wa/app/{Esc(creds.AppId)}/template?pageNo={page}&pageSize={PageSize}", null, cancellationToken);
            using var doc = r.Doc;
            if (!r.Ok) { return new GupshupTemplateListResult(false, list, r.Error); }
            var count = Collect(doc!.RootElement, list);
            if (count < PageSize) { break; }
        }
        return new GupshupTemplateListResult(true, list, null);
    }

    private static int Collect(JsonElement root, List<WhatsAppRemoteTemplate> into)
    {
        if (!root.TryGetProperty("templates", out var arr) || arr.ValueKind != JsonValueKind.Array) { return 0; }
        foreach (var it in arr.EnumerateArray())
        {
            if (GupshupTemplateParser.ParseItem(it) is { } t) { into.Add(t); }
        }
        return arr.GetArrayLength();
    }

    public async Task<GupshupTemplateResult> CreateTemplateAsync(GupshupCreds creds, GupshupTemplateDraft draft, CancellationToken cancellationToken = default)
    {
        if (!creds.IsPartner)
        {
            return new GupshupTemplateResult(false, null, null,
                "Con cuenta Gupshup self-serve la plantilla se crea en el panel de Gupshup; luego usa Importar.");
        }
        string? handle = null;
        if (!string.IsNullOrWhiteSpace(draft.HeaderMediaUrl))
        {
            var up = await UploadExampleMediaAsync(creds, draft.HeaderMediaUrl!, cancellationToken);
            if (up.Error is not null) { return new GupshupTemplateResult(false, null, null, up.Error); }
            handle = up.Handle;
        }
        var r = await SendAsync(creds, HttpMethod.Post, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/templates",
            new FormUrlEncodedContent(GupshupPayloads.CreateTemplateForm(draft, handle)), cancellationToken);
        using var doc = r.Doc;
        if (!r.Ok) { return new GupshupTemplateResult(false, null, null, r.Error); }
        var tpl = doc?.RootElement.TryGetProperty("template", out var t) == true && t.ValueKind == JsonValueKind.Object ? t : default;
        return new GupshupTemplateResult(true, Str(tpl, "id"), Str(tpl, "status")?.ToUpperInvariant() ?? "PENDING", null);
    }

    // Sube el archivo de ejemplo del header (Meta lo exige al revisar) y devuelve el handle (handleId.message).
    private async Task<(string? Handle, string? Error)> UploadExampleMediaAsync(GupshupCreds creds, string mediaUrl, CancellationToken ct)
    {
        byte[] bytes;
        string mime;
        try
        {
            using var res = await _http.GetAsync(mediaUrl, ct);
            if (!res.IsSuccessStatusCode) { return (null, $"No se pudo descargar el archivo del encabezado (HTTP {(int)res.StatusCode})."); }
            bytes = await res.Content.ReadAsByteArrayAsync(ct);
            mime = res.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        }
        catch (Exception ex) { return (null, $"No se pudo descargar el archivo del encabezado: {ex.Message}"); }

        using var content = new MultipartFormDataContent
        {
            { new StringContent(mime), "file_type" },
            { new ByteArrayContent(bytes), "file", FileName(mediaUrl) }
        };
        var r = await SendAsync(creds, HttpMethod.Post, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/upload/media", content, ct);
        using var doc = r.Doc;
        if (!r.Ok) { return (null, $"Gupshup no acepto el archivo del encabezado: {r.Error}"); }
        var root = doc?.RootElement ?? default;
        var handle = root.TryGetProperty("handleId", out var h)
            ? (h.ValueKind == JsonValueKind.Object ? Str(h, "message") : h.ValueKind == JsonValueKind.String ? h.GetString() : null)
            : null;
        return string.IsNullOrWhiteSpace(handle) ? (null, "Gupshup no devolvio el handle del archivo del encabezado.") : (handle, null);
    }

    // ===== Webhook (partner) =================================================================

    public async Task<GupshupResult> SetWebhookAsync(GupshupCreds creds, string callbackUrl, CancellationToken cancellationToken = default)
    {
        if (!creds.IsPartner) { return new GupshupResult(false, "Con cuenta self-serve el webhook se configura en el panel de Gupshup."); }
        const string Tag = "ecorex";
        var baseUrl = $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/subscription";
        var form = new List<KeyValuePair<string, string>>
        {
            new("modes", "MESSAGE,SENT,DELIVERED,READ,FAILED,TEMPLATE"),
            new("tag", Tag),
            new("url", callbackUrl),
            new("version", "2"),
            new("showOnUI", "false")
        };

        // Si ya existe una suscripcion con nuestro tag se ACTUALIZA (el tag es unico por app); si no, se crea.
        string? existingId = null;
        var list = await SendAsync(creds, HttpMethod.Get, baseUrl, null, cancellationToken);
        using (var ldoc = list.Doc)
        {
            if (list.Ok && ldoc?.RootElement.TryGetProperty("subscriptions", out var subs) == true && subs.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in subs.EnumerateArray())
                {
                    if (string.Equals(Str(s, "tag"), Tag, StringComparison.OrdinalIgnoreCase)) { existingId = Str(s, "id"); break; }
                }
            }
        }
        var r = existingId is null
            ? await SendAsync(creds, HttpMethod.Post, baseUrl, new FormUrlEncodedContent(form), cancellationToken)
            : await SendAsync(creds, HttpMethod.Put, $"{baseUrl}/{Esc(existingId)}", new FormUrlEncodedContent(form), cancellationToken);
        r.Doc?.Dispose();
        return new GupshupResult(r.Ok, r.Error);
    }

    // ===== Transporte ========================================================================

    private sealed record Reply(bool Ok, JsonDocument? Doc, string? Error);

    /// <summary>Forma de autenticar una llamada: header y valor (el valor NUNCA se loguea).</summary>
    private sealed record AuthScheme(string Header, string Value, string Label);

    /// <summary>JWT (Universal Token / token de app acunado): tres segmentos base64url que empiezan por "eyJ".</summary>
    internal static bool LooksLikeJwt(string? s) =>
        !string.IsNullOrWhiteSpace(s) && s.Trim().StartsWith("eyJ", StringComparison.Ordinal) && s.Trim().Count(c => c == '.') == 2;

    /// <summary>
    /// Esquemas a probar EN ORDEN. Self-serve: header <c>apikey</c> (API key de la app/cuenta); si el secreto es un
    /// JWT (Universal Token, valido tambien en api.gupshup.io) va primero <c>Authorization: Bearer</c>. Partner: el
    /// token (sk_ o acunado) tal cual y, de respaldo, con "Bearer ". El primero que no de 401 gana y se recuerda.
    /// </summary>
    private static List<AuthScheme> SchemesFor(GupshupCreds creds, string partnerToken)
    {
        var secret = creds.Secret.Trim();
        if (creds.IsPartner)
        {
            var raw = partnerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? partnerToken[7..] : partnerToken;
            return
            [
                new("Authorization", raw, "Authorization"),
                new("Authorization", "Bearer " + raw, "Authorization Bearer")
            ];
        }
        var apikey = new AuthScheme("apikey", secret, "apikey");
        var bearer = new AuthScheme("Authorization", "Bearer " + secret, "Authorization Bearer");
        return LooksLikeJwt(secret) ? [bearer, apikey] : [apikey, bearer];
    }

    private static bool IsAuthFailure(System.Net.HttpStatusCode status, string text) =>
        status is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden
        || text.Contains("Authentication Failed", StringComparison.OrdinalIgnoreCase)
        || text.Contains("Invalid token", StringComparison.OrdinalIgnoreCase);

    private async Task<Reply> SendAsync(GupshupCreds creds, HttpMethod method, string url, HttpContent? content, CancellationToken ct)
    {
        string partnerToken;
        try { partnerToken = creds.IsPartner ? await PartnerTokenAsync(creds, ct) : ""; }
        catch (Exception ex) { return new Reply(false, null, ex.Message); }

        // El cuerpo se bufferiza para poder reintentar con otro esquema de autenticacion.
        byte[]? bodyBytes = null;
        System.Net.Http.Headers.MediaTypeHeaderValue? contentType = null;
        if (content is not null)
        {
            bodyBytes = await content.ReadAsByteArrayAsync(ct);
            contentType = content.Headers.ContentType;
            content.Dispose();
        }

        var schemes = SchemesFor(creds, partnerToken);
        var memoKey = "gupshup:auth:" + (creds.IsPartner ? "p" : "s") + ":" + Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(creds.Secret)))[..16];
        if (_cache.TryGetValue(memoKey, out string? preferred) && preferred is not null)
        {
            schemes = [.. schemes.OrderBy(s => s.Label == preferred ? 0 : 1)];
        }

        Reply? last = null;
        foreach (var scheme in schemes)
        {
            var (reply, authFailed) = await SendOnceAsync(method, url, bodyBytes, contentType, scheme, ct);
            if (!authFailed)
            {
                _cache.Set(memoKey, scheme.Label, TimeSpan.FromHours(12));
                return reply;
            }
            last = reply;
        }
        var hint = !creds.IsPartner && LooksLikeJwt(creds.Secret)
            ? " (la clave parece un Universal Token de Partner: prueba con tipo de cuenta Partner)"
            : creds.IsPartner ? "" : " (revisa que sea la API key de ESTA app en el panel de Gupshup y que el App ID corresponda)";
        return last! with { Error = (last!.Error ?? "Authentication Failed") + hint };
    }

    private async Task<(Reply Reply, bool AuthFailed)> SendOnceAsync(
        HttpMethod method, string url, byte[]? bodyBytes, System.Net.Http.Headers.MediaTypeHeaderValue? contentType,
        AuthScheme scheme, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, url);
        if (bodyBytes is not null)
        {
            var c = new ByteArrayContent(bodyBytes);
            if (contentType is not null) { c.Headers.ContentType = contentType; }
            req.Content = c;
        }
        req.Headers.TryAddWithoutValidation(scheme.Header, scheme.Value);
        if (TraceEnabled)
        {
            var body = bodyBytes is null ? "" : System.Text.Encoding.UTF8.GetString(bodyBytes);
            _logger.LogInformation("[GUPSHUP TRACE] {Method} {Url} ({Auth}: ***REDACTED***) body={Body}",
                method, url, scheme.Label, body.Length > 4000 ? body[..4000] : body);
        }
        try
        {
            using var res = await _http.SendAsync(req, ct);
            var text = await res.Content.ReadAsStringAsync(ct);
            if (TraceEnabled) { _logger.LogInformation("[GUPSHUP TRACE] RESPONSE HTTP {Status} body={Body}", (int)res.StatusCode, text); }
            if (!res.IsSuccessStatusCode)
            {
                var err = new Reply(false, null, ExtractError(text) ?? $"HTTP {(int)res.StatusCode}");
                return (err, IsAuthFailure(res.StatusCode, text));
            }
            JsonDocument? doc = null;
            if (!string.IsNullOrWhiteSpace(text))
            {
                try { doc = JsonDocument.Parse(text); } catch (JsonException) { /* respuesta no JSON: exito sin cuerpo */ }
            }
            if (doc is not null && string.Equals(Str(doc.RootElement, "status"), "error", StringComparison.OrdinalIgnoreCase))
            {
                var err = Str(doc.RootElement, "message") ?? "Gupshup respondio error.";
                doc.Dispose();
                return (new Reply(false, null, err), IsAuthFailure(System.Net.HttpStatusCode.OK, err));
            }
            return (new Reply(true, doc, null), false);
        }
        catch (Exception ex)
        {
            if (TraceEnabled) { _logger.LogWarning(ex, "[GUPSHUP TRACE] EXCEPTION {Method} {Url}", method, url); }
            return (new Reply(false, null, ex.Message), false);
        }
    }

    /// <summary>Token para el header Authorization del partner. Un token de app (sk_...) se usa tal cual; si no,
    /// se trata como Universal Token y se acuna un token de app (cacheado ~20h). Si el acunado es rechazado se
    /// usa el secreto directo (otro formato de token de app).</summary>
    private async Task<string> PartnerTokenAsync(GupshupCreds creds, CancellationToken ct)
    {
        if (creds.Secret.Trim().StartsWith("sk_", StringComparison.Ordinal)) { return creds.Secret.Trim(); }
        var key = "gupshup:uat:" + creds.AppId + ":" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(creds.Secret)))[..16];
        if (_cache.TryGetValue(key, out string? cached) && !string.IsNullOrWhiteSpace(cached)) { return cached!; }

        using var req = new HttpRequestMessage(HttpMethod.Post, $"{PartnerBase}/partner/app/{Esc(creds.AppId)}/token")
        {
            // El nombre debe ser unico entre los UAT activos de la app: se sella con la hora.
            Content = new FormUrlEncodedContent([new("name", "ecorex-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture))])
        };
        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + creds.Secret.Trim());
        using var res = await _http.SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        if (TraceEnabled) { _logger.LogInformation("[GUPSHUP TRACE] MINT UAT HTTP {Status} ok={Ok}", (int)res.StatusCode, res.IsSuccessStatusCode); }
        if (!res.IsSuccessStatusCode) { return creds.Secret.Trim(); }
        string? token = null;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            token = root.TryGetProperty("token", out var t)
                ? (t.ValueKind == JsonValueKind.String ? t.GetString() : t.ValueKind == JsonValueKind.Object ? Str(t, "token") : null)
                : null;
        }
        catch (JsonException) { /* sin token: se usa el secreto directo */ }
        if (string.IsNullOrWhiteSpace(token)) { return creds.Secret; }
        _cache.Set(key, token, TimeSpan.FromHours(20));
        return token!;
    }

    private static string Esc(string s) => Uri.EscapeDataString(s.Trim());

    private static string FileName(string url)
    {
        var last = url.Split('?', '#')[0].TrimEnd('/').Split('/').LastOrDefault();
        return string.IsNullOrWhiteSpace(last) ? "archivo" : last;
    }

    private static string? Str(JsonElement el, string prop)
        => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static string Raw(JsonElement el, string prop)
        => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) ? v.ToString() : string.Empty;

    /// <summary>Mensaje de error de Gupshup: {"message"}, {"status":"error","message"} o {"error":{"message"}}.</summary>
    private static string? ExtractError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) { return null; }
            if (root.TryGetProperty("error", out var err))
            {
                if (err.ValueKind == JsonValueKind.String) { return err.GetString(); }
                if (err.ValueKind == JsonValueKind.Object) { return Str(err, "message") ?? Str(err, "error_user_msg"); }
            }
            return Str(root, "message");
        }
        catch (JsonException) { return body.Length > 300 ? body[..300] : body; }
    }
}
