using System.Text;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Pasos de un publicador de Meta (ADR-0223): manda cada llamada a la Graph API o, en simulacro, la anota en texto
/// (sin token) y devuelve una respuesta ficticia con ids "sim-N" para que el flujo siga igual.
/// </summary>
internal sealed class MetaPasos
{
    private readonly IMetaGraphClient _graph;
    private readonly MetaCreds _creds;
    private readonly bool _simular;
    private readonly CancellationToken _ct;
    private readonly List<string> _log = new();
    private int _n;

    public MetaPasos(IMetaGraphClient graph, MetaCreds creds, bool simular, CancellationToken ct)
    {
        _graph = graph;
        _creds = creds;
        _simular = simular;
        _ct = ct;
    }

    public bool Simulando => _simular;

    public string Detalle => string.Join("\n", _log);

    public void Nota(string texto) => _log.Add(texto);

    public async Task<MetaResult> SendAsync(string method, string path, IReadOnlyDictionary<string, string>? fields = null,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        if (_simular)
        {
            _n++;
            _log.Add($"{method} {path}{Formatear(fields)}{(headers is { Count: > 0 } ? " headers" + Formatear(headers) : string.Empty)}");
            var id = "sim-" + _n;
            return new MetaResult(true, 200,
                $"{{\"id\":\"{id}\",\"post_id\":\"{id}\",\"video_id\":\"{id}\",\"upload_url\":\"https://rupload.facebook.com/video-upload/sim/{id}\",\"success\":true,\"status_code\":\"FINISHED\"}}");
        }
        return await _graph.SendAsync(new MetaRequest(method, path, fields, _creds, headers), _ct);
    }

    private static string Formatear(IReadOnlyDictionary<string, string>? campos)
    {
        if (campos is null || campos.Count == 0) { return string.Empty; }
        var sb = new StringBuilder(" {");
        var primero = true;
        foreach (var (k, v) in campos)
        {
            if (!primero) { sb.Append(", "); }
            primero = false;
            var val = v.Replace("\n", " ");
            sb.Append(k).Append('=').Append(val.Length > 90 ? val[..90] + "..." : val);
        }
        return sb.Append('}').ToString();
    }
}

/// <summary>Utilidades comunes de los publicadores de Facebook e Instagram (ADR-0223).</summary>
internal static class MetaPublish
{
    /// <summary>URL publica del medio (/mk/...). En simulacro una URL no publica queda como advertencia.</summary>
    public static (string? Url, string? Error) Url(INotifyLinkBuilder links, MarketingPublishItem m, MetaPasos pasos)
    {
        var url = links.ToAbsoluteUrl(MarketingService.PublicMediaPath(m.FileId, m.FileName));
        var error = WhatsAppStatusPublisher.ValidarUrlPublica(url, "Meta");
        if (error is null) { return (url, null); }
        if (pasos.Simulando)
        {
            pasos.Nota("OJO: " + error);
            return (url ?? MarketingService.PublicMediaPath(m.FileId, m.FileName), null);
        }
        return (null, error);
    }

    public static MarketingPublishResult Fail(int partes, string error, PublishErrorKind? kind = PublishErrorKind.Contenido,
        IReadOnlyList<string>? ids = null)
        => new(false, partes, ids ?? Array.Empty<string>(), error, ErrorKind: kind);

    /// <summary>Falla con el error de Meta clasificado (bloqueante, transitorio, duplicado o contenido).</summary>
    public static MarketingPublishResult FailMeta(int partes, MetaResult r, string contexto, IReadOnlyList<string>? ids = null)
    {
        var kind = MetaErrorPolicy.Clasificar(r.ErrorCode, r.ErrorSubcode, r.HttpStatus);
        return new(false, partes, ids ?? Array.Empty<string>(), $"{contexto}: {r.Describe()}", ErrorKind: kind);
    }

    /// <summary>permalink_url de Facebook puede venir relativo ("/pagina/videos/1"): se completa.</summary>
    public static string? Absoluta(string? permalink)
    {
        if (string.IsNullOrWhiteSpace(permalink)) { return null; }
        if (permalink.StartsWith('/')) { return "https://www.facebook.com" + permalink; }
        return Uri.TryCreate(permalink, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? permalink : null;
    }

    public static bool EsVideo(MarketingPublishItem m) => m.Kind == MarketingAssetKind.Video;
}
