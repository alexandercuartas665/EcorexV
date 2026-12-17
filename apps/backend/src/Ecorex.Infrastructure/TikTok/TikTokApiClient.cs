using System.Net.Http.Headers;
using System.Text;
using Ecorex.Application.Marketing;
using Microsoft.Extensions.Logging;

namespace Ecorex.Infrastructure.TikTok;

/// <summary>
/// Cliente HTTP de la API de TikTok (ADR-0229): Login Kit (token/refresh/revoke) y Content Posting API v2. Un solo
/// metodo generico; la logica vive en Application. Nunca lanza: los errores de red o de TikTok vuelven en
/// <see cref="TikTokResult"/>. Solo habla con hosts https de *.tiktokapis.com y business-api.tiktok.com (el token nunca sale a otro host).
/// Traza opcional con ECOREX_TIKTOK_TRACE=1: metodo, ruta y respuesta, con tokens y secretos redactados.
/// </summary>
public sealed class TikTokApiClient : ITikTokApiClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(110);
    private static readonly bool Trace = Environment.GetEnvironmentVariable("ECOREX_TIKTOK_TRACE") == "1";

    private readonly HttpClient _http;
    private readonly ILogger<TikTokApiClient> _log;

    public TikTokApiClient(HttpClient http, ILogger<TikTokApiClient> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<TikTokResult> SendAsync(TikTokRequest request, CancellationToken ct = default)
    {
        try
        {
            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !EsHostDeTikTok(uri.Host))
            {
                return TikTokResult.Network("Host no permitido para la API de TikTok: " + (uri?.Host ?? request.Url));
            }
            using var msg = new HttpRequestMessage(new HttpMethod(request.Method.ToUpperInvariant()), uri);
            if (!string.IsNullOrEmpty(request.AccessToken))
            {
                msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.AccessToken);
            }
            string? contentType = null;
            if (request.Headers is not null)
            {
                foreach (var kv in request.Headers)
                {
                    if (kv.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase)) { contentType = kv.Value; continue; }
                    if (kv.Key.Equals("Content-Range", StringComparison.OrdinalIgnoreCase)) { continue; }
                    msg.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
                }
            }
            if (request.Bytes is not null)
            {
                var content = new ByteArrayContent(request.Bytes);
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType ?? "application/octet-stream");
                if (request.Headers is not null && request.Headers.TryGetValue("Content-Range", out var range))
                {
                    content.Headers.TryAddWithoutValidation("Content-Range", range);
                }
                msg.Content = content;
            }
            else if (request.Form is not null)
            {
                msg.Content = new FormUrlEncodedContent(request.Form);
            }
            else if (request.JsonBody is not null)
            {
                msg.Content = new StringContent(request.JsonBody, Encoding.UTF8, "application/json");
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(Timeout);
            using var resp = await _http.SendAsync(msg, cts.Token);
            var body = await resp.Content.ReadAsStringAsync(cts.Token);
            var status = (int)resp.StatusCode;
            if (Trace)
            {
                _log.LogInformation("TIKTOK {Method} {Path} -> {Status} {Body}", request.Method, uri.AbsolutePath, status,
                    Redact(body.Length > 600 ? body[..600] : body));
            }
            var (code, message) = TikTokApi.ParseError(body);
            if (resp.IsSuccessStatusCode && code is null) { return new TikTokResult(true, status, body); }
            return new TikTokResult(false, status, body, code,
                message ?? (string.IsNullOrWhiteSpace(body) ? resp.ReasonPhrase : body.Length > 200 ? body[..200] : body));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return TikTokResult.Network("TikTok no respondio a tiempo.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return TikTokResult.Network("No se pudo contactar a TikTok: " + ex.Message);
        }
    }

    internal static bool EsHostDeTikTok(string host)
        => host.Equals("tiktokapis.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".tiktokapis.com", StringComparison.OrdinalIgnoreCase)
            || host.Equals("business-api.tiktok.com", StringComparison.OrdinalIgnoreCase); // ADR-0249: API para negocios

    private static string Redact(string s)
        => System.Text.RegularExpressions.Regex.Replace(s,
            @"""(access_token|refresh_token|client_secret|secret|upload_url)""\s*:\s*""[^""]*""", "\"$1\":\"***REDACTED***\"");
}
