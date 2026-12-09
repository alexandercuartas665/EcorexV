using System.Text.Json;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0229: acceso a la API de TikTok (Login Kit + Content Posting API v2, open.tiktokapis.com).
// Igual que con Meta, el cliente HTTP es generico (un solo SendAsync) y la logica de cada operacion vive en la
// capa de aplicacion (conexiones y publicador) para probarla con un doble que registra las llamadas.
// ===========================================================================

/// <summary>
/// Una llamada a TikTok. <see cref="Url"/> es absoluta y siempre de *.tiktokapis.com (el cliente rechaza otros
/// hosts). El token va en "Authorization: Bearer". Cuerpo: JSON (<see cref="JsonBody"/>), formulario
/// (<see cref="Form"/>, endpoints OAuth) o bytes (<see cref="Bytes"/>, PUT de un trozo de video).
/// </summary>
public sealed record TikTokRequest(
    string Method,
    string Url,
    string? AccessToken = null,
    string? JsonBody = null,
    IReadOnlyDictionary<string, string>? Form = null,
    byte[]? Bytes = null,
    IReadOnlyDictionary<string, string>? Headers = null);

/// <summary>
/// Resultado de una llamada. Nunca lanza. <see cref="ErrorCode"/> es el codigo de TikTok ("access_token_invalid",
/// "spam_risk_too_many_posts", ...) o el "error" de OAuth; null en errores de red.
/// </summary>
public sealed record TikTokResult(bool Ok, int HttpStatus, string? Body, string? ErrorCode = null, string? ErrorMessage = null)
{
    public static TikTokResult Network(string message) => new(false, 0, null, null, message);

    /// <summary>Propiedad de texto dentro de "data" (respuestas de la API) o de primer nivel (OAuth).</summary>
    public string? Data(string property) => TikTokApi.Data(Body, property) ?? MetaGraph.Str(Body, property);

    public string Describe()
    {
        if (Ok) { return "ok"; }
        var http = HttpStatus > 0 ? $"HTTP {HttpStatus}: " : string.Empty;
        var code = ErrorCode is null ? string.Empty : $" ({ErrorCode})";
        return $"{http}{(string.IsNullOrWhiteSpace(ErrorMessage) ? "error desconocido" : ErrorMessage)}{code}";
    }
}

/// <summary>Cliente HTTP de TikTok. La implementacion vive en Infrastructure (typed HttpClient).</summary>
public interface ITikTokApiClient
{
    Task<TikTokResult> SendAsync(TikTokRequest request, CancellationToken ct = default);
}

/// <summary>Utilidades puras de la API de TikTok (sin red): URLs, trozos de subida y lectura de JSON.</summary>
public static class TikTokApi
{
    public const string ApiHost = "https://open.tiktokapis.com";
    public const string AuthorizeUrl = "https://www.tiktok.com/v2/auth/authorize/";
    public const string TokenUrl = ApiHost + "/v2/oauth/token/";
    public const string RevokeUrl = ApiHost + "/v2/oauth/revoke/";
    public const string UserInfoUrl = ApiHost + "/v2/user/info/?fields=open_id,avatar_url,display_name,username";
    public const string CreatorInfoUrl = ApiHost + "/v2/post/publish/creator_info/query/";
    public const string VideoInitUrl = ApiHost + "/v2/post/publish/video/init/";
    public const string InboxVideoInitUrl = ApiHost + "/v2/post/publish/inbox/video/init/";
    public const string ContentInitUrl = ApiHost + "/v2/post/publish/content/init/";
    public const string StatusUrl = ApiHost + "/v2/post/publish/status/fetch/";

    /// <summary>Permisos que pide el boton: perfil basico, publicacion directa y envio a borradores.</summary>
    public const string Scopes = "user.info.basic,video.publish,video.upload";

    /// <summary>Hasta este tamano el video sube en un solo trozo (TikTok: trozos de 5 a 64 MB; menos de 5 MB = uno).</summary>
    public const long MaxUnTrozo = 64L * 1024 * 1024;

    /// <summary>Trozo para videos grandes. El ultimo absorbe el resto (TikTok admite hasta 128 MB en el ultimo).</summary>
    public const long TrozoGrande = 32L * 1024 * 1024;

    /// <summary>Privacidades que define TikTok (la cuenta ofrece un subconjunto en creator_info).</summary>
    public static readonly string[] Privacidades = ["PUBLIC_TO_EVERYONE", "MUTUAL_FOLLOW_FRIENDS", "FOLLOWER_OF_CREATOR", "SELF_ONLY"];

    public static string EtiquetaPrivacidad(string? p) => p switch
    {
        "PUBLIC_TO_EVERYONE" => "Todos",
        "MUTUAL_FOLLOW_FRIENDS" => "Amigos (se siguen mutuamente)",
        "FOLLOWER_OF_CREATOR" => "Seguidores",
        "SELF_ONLY" => "Solo yo (privado)",
        _ => p ?? string.Empty
    };

    /// <summary>
    /// Plan de subida por trozos (FILE_UPLOAD): tamano de trozo y cuantos. Hasta 64 MB va en uno solo; mas grande,
    /// trozos de 32 MB y el ultimo se lleva el resto (total = piso(tamano / trozo), como pide TikTok).
    /// </summary>
    public static (long ChunkSize, int TotalChunks) PlanTrozos(long size)
    {
        if (size <= 0) { return (0, 0); }
        if (size <= MaxUnTrozo) { return (size, 1); }
        return (TrozoGrande, (int)(size / TrozoGrande));
    }

    /// <summary>Rango [desde, hasta] (inclusive) del trozo <paramref name="index"/> (0-based) segun el plan.</summary>
    public static (long Desde, long Hasta) RangoTrozo(long size, long chunkSize, int totalChunks, int index)
    {
        var desde = index * chunkSize;
        var hasta = index == totalChunks - 1 ? size - 1 : desde + chunkSize - 1;
        return (desde, hasta);
    }

    /// <summary>Content-Type de video que acepta la subida de TikTok.</summary>
    public static string MimeVideo(string? fileName) => Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
    {
        ".mov" => "video/quicktime",
        ".webm" => "video/webm",
        _ => "video/mp4"
    };

    /// <summary>
    /// Enlace publico aproximado de una publicacion (TikTok no documenta como armarlo; el patron es el que usa la
    /// app). Null si falta el usuario o el id.
    /// </summary>
    public static string? Permalink(string? username, string? postId, bool esFoto)
        => string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(postId) || !postId.All(char.IsDigit)
            ? null
            : $"https://www.tiktok.com/@{username.TrimStart('@')}/{(esFoto ? "photo" : "video")}/{postId}";

    public static string Json(object body) => JsonSerializer.Serialize(body);

    /// <summary>Texto de data.{property} (numeros tambien). Null si no existe.</summary>
    public static string? Data(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out var d)
                && d.ValueKind == JsonValueKind.Object && d.TryGetProperty(property, out var p)
                ? MetaGraph.AsText(p) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Lista de textos en data.{property} (privacy_level_options, publicaly_available_post_id).</summary>
    public static IReadOnlyList<string> DataList(string? json, string property)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(json)) { return list; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out var d)
                && d.ValueKind == JsonValueKind.Object && d.TryGetProperty(property, out var p) && p.ValueKind == JsonValueKind.Array)
            {
                list.AddRange(p.EnumerateArray().Select(MetaGraph.AsText).Where(s => !string.IsNullOrWhiteSpace(s))!);
            }
        }
        catch (JsonException) { }
        return list;
    }

    /// <summary>Lee data.user.{property} (respuesta de /v2/user/info/).</summary>
    public static string? User(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object
                && d.TryGetProperty("user", out var u) && u.ValueKind == JsonValueKind.Object && u.TryGetProperty(property, out var p)
                ? MetaGraph.AsText(p) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Lee el error de TikTok. API: {"error":{"code":"...","message":"..."}} (code "ok" = sin error). OAuth:
    /// {"error":"invalid_grant","error_description":"..."}. (null, null) si no hay error.
    /// </summary>
    public static (string? Code, string? Message) ParseError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return (null, null); }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("error", out var err))
            {
                return (null, null);
            }
            if (err.ValueKind == JsonValueKind.String)
            {
                var desc = doc.RootElement.TryGetProperty("error_description", out var ed) ? ed.GetString() : null;
                var code = err.GetString();
                return string.IsNullOrWhiteSpace(code) ? (null, null) : (code, desc);
            }
            if (err.ValueKind == JsonValueKind.Object)
            {
                var code = err.TryGetProperty("code", out var c) ? c.GetString() : null;
                var msg = err.TryGetProperty("message", out var m) ? m.GetString() : null;
                return string.IsNullOrWhiteSpace(code) || code == "ok" ? (null, null) : (code, msg);
            }
        }
        catch (JsonException) { }
        return (null, null);
    }
}
