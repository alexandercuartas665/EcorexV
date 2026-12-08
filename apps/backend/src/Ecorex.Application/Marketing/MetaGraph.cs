using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0227: acceso a la Graph API de Meta (paginas de Facebook + Instagram profesional).
// El cliente HTTP es generico (un solo SendAsync); la logica de cada operacion vive en la capa de aplicacion
// (conexiones y publicadores) para poder probarla con un doble que registra las llamadas.
// ===========================================================================

/// <summary>Credencial de una llamada: token de acceso y, si hay, App Secret para el appsecret_proof.</summary>
public sealed record MetaCreds(string AccessToken, string? AppSecret);

/// <summary>Archivo para subir por multipart (campo "source" de /photos, por ejemplo).</summary>
public sealed record MetaFilePart(string FieldName, string FileName, string ContentType, byte[] Content);

/// <summary>
/// Una llamada a Meta. <see cref="Path"/> es relativo a https://graph.facebook.com/ (ej. "v27.0/123/feed") o una URL
/// absoluta (subida de video a rupload.facebook.com). En la Graph API el token y el appsecret_proof van como
/// parametros; en una URL absoluta de otro host van en el header Authorization: OAuth {token}.
/// </summary>
public sealed record MetaRequest(
    string Method,
    string Path,
    IReadOnlyDictionary<string, string>? Fields = null,
    MetaCreds? Creds = null,
    IReadOnlyDictionary<string, string>? Headers = null,
    MetaFilePart? File = null);

/// <summary>
/// Resultado de una llamada. Nunca lanza: los errores de red y de Meta vienen aqui. <see cref="ErrorCode"/> y
/// <see cref="ErrorSubcode"/> son los de Meta ({"error":{"code","error_subcode"}}); null en errores de red.
/// </summary>
public sealed record MetaResult(
    bool Ok, int HttpStatus, string? Body, int? ErrorCode = null, int? ErrorSubcode = null, string? ErrorMessage = null)
{
    public static MetaResult Network(string message) => new(false, 0, null, null, null, message);

    /// <summary>Valor de texto de una propiedad de primer nivel del cuerpo (o null).</summary>
    public string? Str(string property) => MetaGraph.Str(Body, property);

    /// <summary>Mensaje legible del error para el usuario y la bitacora.</summary>
    public string Describe()
    {
        if (Ok) { return "ok"; }
        var code = ErrorCode is int c ? $" (codigo {c}{(ErrorSubcode is int s ? "/" + s : string.Empty)})" : string.Empty;
        var http = HttpStatus > 0 ? $"HTTP {HttpStatus}: " : string.Empty;
        return $"{http}{ErrorMessage ?? "error desconocido"}{code}";
    }
}

/// <summary>Cliente HTTP de la Graph API. La implementacion vive en Infrastructure (typed HttpClient).</summary>
public interface IMetaGraphClient
{
    Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default);
}

/// <summary>Utilidades puras de la Graph API (sin red): version, appsecret_proof y lectura de JSON.</summary>
public static class MetaGraph
{
    public const string DefaultVersion = "v27.0";
    public const string GraphHost = "https://graph.facebook.com/";

    /// <summary>"v27.0" + "123/feed" -> "v27.0/123/feed". Version vacia o invalida -> la por defecto.</summary>
    public static string Path(string? version, string path)
        => $"{NormalizarVersion(version)}/{path.TrimStart('/')}";

    public static string NormalizarVersion(string? version)
    {
        var v = (version ?? string.Empty).Trim();
        if (v.Length == 0) { return DefaultVersion; }
        if (!v.StartsWith('v')) { v = "v" + v; }
        return System.Text.RegularExpressions.Regex.IsMatch(v, @"^v\d{1,3}\.\d{1,2}$") ? v : DefaultVersion;
    }

    /// <summary>appsecret_proof = HMAC-SHA256(clave = app secret, mensaje = token) en hexadecimal minuscula.</summary>
    public static string AppSecretProof(string accessToken, string appSecret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(accessToken));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Propiedad de primer nivel como texto (numeros tambien). Null si no existe o el cuerpo no es JSON.</summary>
    public static string? Str(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(property, out var p)
                ? AsText(p) : null;
        }
        catch (JsonException) { return null; }
    }

    public static string? AsText(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => e.GetString(),
        JsonValueKind.Number => e.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => null
    };

    /// <summary>Lee el error de Meta ({"error":{"message","code","error_subcode"}}). Null si no viene.</summary>
    public static (int? Code, int? Subcode, string? Message) ParseError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return (null, null, null); }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("error", out var err)
                || err.ValueKind != JsonValueKind.Object)
            {
                return (null, null, null);
            }
            int? code = err.TryGetProperty("code", out var c) && c.TryGetInt32(out var ci) ? ci : null;
            int? sub = err.TryGetProperty("error_subcode", out var s) && s.TryGetInt32(out var si) ? si : null;
            var msg = err.TryGetProperty("error_user_msg", out var um) && um.ValueKind == JsonValueKind.String
                ? um.GetString()
                : err.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
            return (code, sub, msg);
        }
        catch (JsonException) { return (null, null, null); }
    }
}
