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

    // ------------------------------------------------------------------ ADR-0255: TikTok API for Business

    /// <summary>API para negocios (cuentas de empresa). El token va en el encabezado "Access-Token".</summary>
    public const string BizHost = "https://business-api.tiktok.com/open_api/v1.3";
    public const string BizTokenUrl = BizHost + "/tt_user/oauth2/token/";
    public const string BizRefreshUrl = BizHost + "/tt_user/oauth2/refresh_token/";
    public const string BizRevokeUrl = BizHost + "/tt_user/oauth2/revoke/";
    public const string BizVideoPublishUrl = BizHost + "/business/video/publish/";
    public const string BizPhotoPublishUrl = BizHost + "/business/photo/publish/";
    public const string BizPropertyAddUrl = BizHost + "/business/property/add/";
    public const string BizPropertyVerifyUrl = BizHost + "/business/property/verify/";

    /// <summary>
    /// Permisos de cuenta que pide el boton con una app de negocios (deben estar activos en la app). video.list es para
    /// leer las cifras de lo publicado (vistas, me gusta, comentarios, compartidos).
    /// </summary>
    public const string ScopesNegocios = "user.info.basic,user.info.username,video.publish,video.upload,video.list";

    /// <summary>Perfil de la cuenta (nombre, foto y usuario). business_id = open_id del canje.</summary>
    public static string BizProfileUrl(string businessId)
        => BizHost + "/business/get/?business_id=" + Uri.EscapeDataString(businessId)
            + "&fields=" + Uri.EscapeDataString("[\"display_name\",\"profile_image\",\"username\"]");

    /// <summary>Lo que la cuenta permite publicar (equivale a creator_info).</summary>
    public static string BizSettingsUrl(string businessId) => BizHost + "/business/video/settings/?business_id=" + Uri.EscapeDataString(businessId);

    public static string BizStatusUrl(string businessId, string publishId)
        => BizHost + "/business/publish/status/?business_id=" + Uri.EscapeDataString(businessId) + "&publish_id=" + Uri.EscapeDataString(publishId);

    /// <summary>Encabezado de autenticacion de la API para negocios.</summary>
    public static IReadOnlyDictionary<string, string> BizAuth(string accessToken) => new Dictionary<string, string> { ["Access-Token"] = accessToken };

    /// <summary>Alta o verificacion del prefijo de URL de los medios (property_type 2 = prefijo). Va con App ID y Secret.</summary>
    public static TikTokRequest PropiedadRequest(string url, Ecorex.Application.Admin.TikTokAppCredentials app, string prefijo)
        => new("POST", url, JsonBody: Json(new { app_id = app.ClientKey, secret = app.ClientSecret, url_property_meta = new { property_type = 2, url = prefijo } }));

    /// <summary>Lee data.url_property_info.{property} (alta y verificacion de propiedades de URL).</summary>
    public static string? Propiedad(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out var d)
                && d.ValueKind == JsonValueKind.Object && d.TryGetProperty("url_property_info", out var i) && i.ValueKind == JsonValueKind.Object
                && i.TryGetProperty(property, out var p) ? MetaGraph.AsText(p) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// El archivo de firma se sirve en una ruta publica: solo se acepta un nombre simple .txt (letras, numeros, punto,
    /// guion y guion bajo), para que no pueda pisar otra ruta ni salir de /mk/.
    /// </summary>
    public static bool NombreArchivoFirmaValido(string? nombre)
        => !string.IsNullOrWhiteSpace(nombre) && nombre.Length <= 120 && nombre.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
            && !nombre.StartsWith('.') && nombre.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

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
    /// {"error":"invalid_grant","error_description":"..."}. API para negocios (ADR-0255): {"code":40105,"message":"..."}
    /// (code 0 = sin error; responde HTTP 200 aun con error). (null, null) si no hay error.
    /// </summary>
    public static (string? Code, string? Message) ParseError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return (null, null); }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("code", out var num)
                && num.ValueKind == JsonValueKind.Number)
            {
                var msg = doc.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
                return num.TryGetInt64(out var n) && n == 0 ? (null, null) : (num.GetRawText(), msg);
            }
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
