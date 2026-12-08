using System.Net.Http.Headers;
using Ecorex.Application.Marketing;
using Microsoft.Extensions.Logging;

namespace Ecorex.Infrastructure.Meta;

/// <summary>
/// Cliente HTTP de la Graph API de Meta (ADR-0227): paginas de Facebook e Instagram profesional. Un solo metodo
/// generico; la logica de cada operacion vive en Application. Nunca lanza: los errores de red o de Meta vuelven
/// en <see cref="MetaResult"/>.
/// - Graph API (graph.facebook.com): token y appsecret_proof como parametros (query en GET/DELETE, form en POST).
/// - Otro host (rupload.facebook.com): token en "Authorization: OAuth {token}" mas los headers dados.
/// Traza opcional con ECOREX_META_TRACE=1: metodo, ruta y respuesta, con token y proof redactados.
/// </summary>
public sealed class MetaGraphClient : IMetaGraphClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);
    private static readonly bool Trace = Environment.GetEnvironmentVariable("ECOREX_META_TRACE") == "1";

    private readonly HttpClient _http;
    private readonly ILogger<MetaGraphClient> _log;

    public MetaGraphClient(HttpClient http, ILogger<MetaGraphClient> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default)
    {
        try
        {
            var absolute = Uri.TryCreate(request.Path, UriKind.Absolute, out var abs);
            // El token solo viaja a hosts https de Meta (p.ej. upload_url de rupload.facebook.com que devuelve Meta).
            if (absolute && (abs!.Scheme != Uri.UriSchemeHttps || !EsHostDeMeta(abs.Host)))
            {
                return MetaResult.Network($"Host no permitido para la Graph API: {abs!.Host}");
            }
            var isGraph = !absolute || abs!.Host.Equals("graph.facebook.com", StringComparison.OrdinalIgnoreCase);
            var fields = new List<KeyValuePair<string, string>>();
            if (request.Fields is not null)
            {
                fields.AddRange(request.Fields.Where(kv => kv.Value is not null));
            }
            if (request.Creds is { } creds && isGraph)
            {
                fields.Add(new("access_token", creds.AccessToken));
                if (!string.IsNullOrWhiteSpace(creds.AppSecret))
                {
                    fields.Add(new("appsecret_proof", MetaGraph.AppSecretProof(creds.AccessToken, creds.AppSecret)));
                }
            }

            var baseUrl = absolute ? request.Path : MetaGraph.GraphHost + request.Path.TrimStart('/');
            var method = new HttpMethod(request.Method.ToUpperInvariant());
            HttpRequestMessage msg;
            if (method == HttpMethod.Post)
            {
                msg = new HttpRequestMessage(method, baseUrl);
                if (request.File is { } file)
                {
                    var multi = new MultipartFormDataContent();
                    foreach (var kv in fields) { multi.Add(new StringContent(kv.Value), kv.Key); }
                    var bytes = new ByteArrayContent(file.Content);
                    bytes.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
                    multi.Add(bytes, file.FieldName, file.FileName);
                    msg.Content = multi;
                }
                else if (fields.Count > 0)
                {
                    msg.Content = new FormUrlEncodedContent(fields);
                }
            }
            else
            {
                var query = string.Join('&', fields.Select(kv => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value)));
                var sep = baseUrl.Contains('?') ? "&" : "?";
                msg = new HttpRequestMessage(method, query.Length == 0 ? baseUrl : baseUrl + sep + query);
            }

            using (msg)
            {
                if (!isGraph && request.Creds is { } c)
                {
                    msg.Headers.TryAddWithoutValidation("Authorization", "OAuth " + c.AccessToken);
                }
                if (request.Headers is not null)
                {
                    foreach (var kv in request.Headers) { msg.Headers.TryAddWithoutValidation(kv.Key, kv.Value); }
                }

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(Timeout);
                using var resp = await _http.SendAsync(msg, cts.Token);
                var body = await resp.Content.ReadAsStringAsync(cts.Token);
                var status = (int)resp.StatusCode;
                if (Trace)
                {
                    _log.LogInformation("META {Method} {Path} -> {Status} {Body}", request.Method, Redact(request.Path),
                        status, Redact(body.Length > 600 ? body[..600] : body));
                }
                if (resp.IsSuccessStatusCode)
                {
                    var (ec, es, em) = MetaGraph.ParseError(body);
                    return ec is null ? new MetaResult(true, status, body) : new MetaResult(false, status, body, ec, es, em);
                }
                var (code, sub, message) = MetaGraph.ParseError(body);
                return new MetaResult(false, status, body, code, sub,
                    message ?? (body.Length > 200 ? body[..200] : body));
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return MetaResult.Network("Meta no respondio a tiempo.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return MetaResult.Network("No se pudo contactar a Meta: " + ex.Message);
        }
    }

    internal static bool EsHostDeMeta(string host)
        => host.Equals("facebook.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".facebook.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".instagram.com", StringComparison.OrdinalIgnoreCase);

    private static string Redact(string s)
        => System.Text.RegularExpressions.Regex.Replace(s,
            @"(access_token|appsecret_proof|input_token|fb_exchange_token|client_secret)=([^&\s""]+)", "$1=***REDACTED***");
}
