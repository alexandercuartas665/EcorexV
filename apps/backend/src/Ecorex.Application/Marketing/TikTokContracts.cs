using System.Text.Json;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0229: contratos de las cuentas de TikTok conectadas por la empresa. Ningun DTO lleva tokens ni secretos.
// ===========================================================================

/// <summary>Cuenta de TikTok conectada tal como la ve la UI (sin tokens).</summary>
public sealed record TikTokConnectionDto(
    Guid Id, string OpenId, string? Username, string DisplayName, string? AvatarUrl, DateTimeOffset? AccessExpiresAtUtc,
    DateTimeOffset? RefreshExpiresAtUtc, string? Scopes, DateTimeOffset? LastValidatedAtUtc, DateTimeOffset? PausedAtUtc,
    string? PausedReason, int MaxPorDia, int MinutosEntre, int MinutosVariacion, TimeOnly HoraInicio, TimeOnly HoraFin,
    bool RevisarPromesasSalud, long Version)
{
    public bool Pausada => PausedAtUtc is not null;

    public string Nombre => string.IsNullOrWhiteSpace(Username) ? DisplayName : "@" + Username;
}

/// <summary>Ajustes de ritmo y revision de una cuenta conectada (concurrencia optimista por Version).</summary>
public sealed record GuardarAjustesTikTokRequest(
    Guid Id, long Version, int MaxPorDia, int MinutosEntre, int MinutosVariacion, TimeOnly HoraInicio, TimeOnly HoraFin,
    bool RevisarPromesasSalud);

/// <summary>
/// Lo que TikTok dice de la cuenta justo ahora (creator_info): nombre a mostrar, privacidades permitidas, que
/// interacciones tiene apagadas y la duracion maxima de video. TikTok exige consultarlo cada vez que se muestra la
/// pantalla de publicacion. <see cref="Error"/> != null = la cuenta no puede publicar ahora (y por que).
/// </summary>
public sealed record TikTokCreatorInfoDto(
    string? Nickname, string? Username, string? AvatarUrl, IReadOnlyList<string> Privacidades, bool ComentariosApagados,
    bool DuoApagado, bool StitchApagado, int? MaxDuracionSeg, string? Error);

/// <summary>Resultado del canje del boton OAuth de TikTok.</summary>
public sealed record TikTokOAuthResultado(bool Ok, string? Error, Guid? ConnectionId);

/// <summary>
/// Cuenta lista para llamar a TikTok (uso interno de la cola y el publicador). Nunca sale de Application.
/// <see cref="Negocios"/> = la app de la plataforma es de TikTok API for Business (ADR-0255).
/// </summary>
public sealed record TikTokCanal(MarketingTikTokConnection Conexion, string AccessToken, bool Negocios = false);

/// <summary>
/// Opciones de una publicacion en TikTok, elegidas por el usuario como exige TikTok para la publicacion directa:
/// privacidad SIN valor por defecto, interacciones apagadas por defecto y divulgacion comercial (marca propia =
/// "Contenido promocional", contenido de marca = "Colaboracion pagada"). <see cref="Borrador"/> = se envia a la
/// bandeja de TikTok del creador para que la termine en la app (no se publica sola).
/// Se guarda como JSON en MarketingPublication.OpcionesCanal.
/// </summary>
public sealed record TikTokOpciones(
    string? Privacidad,
    bool PermitirComentarios = false,
    bool PermitirDuo = false,
    bool PermitirStitch = false,
    bool Divulgar = false,
    bool MarcaPropia = false,
    bool ContenidoDeMarca = false,
    bool ContenidoIa = false,
    bool Borrador = false)
{
    private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };

    public string ToJson() => JsonSerializer.Serialize(this);

    public static TikTokOpciones? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try { return JsonSerializer.Deserialize<TikTokOpciones>(json, Opts); }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Valida las reglas de TikTok. <paramref name="info"/> (si se tiene) restringe la privacidad a las de la cuenta.
    /// Null si sirven, o el error para el usuario.
    /// </summary>
    public string? Validar(TikTokCreatorInfoDto? info)
    {
        if (Borrador)
        {
            // En borrador el creador elige todo en la app; solo se valida la divulgacion si se marco.
            return Divulgar && !MarcaPropia && !ContenidoDeMarca
                ? "Marcaste divulgacion comercial: indica si es tu marca o contenido de marca (o desmarcala)." : null;
        }
        if (string.IsNullOrWhiteSpace(Privacidad)) { return "Elige quien puede ver la publicacion en TikTok."; }
        if (!TikTokApi.Privacidades.Contains(Privacidad)) { return "Privacidad de TikTok no valida."; }
        if (info is { Privacidades.Count: > 0 } && !info.Privacidades.Contains(Privacidad))
        {
            return $"La cuenta de TikTok no permite la privacidad \"{TikTokApi.EtiquetaPrivacidad(Privacidad)}\".";
        }
        if (Divulgar && !MarcaPropia && !ContenidoDeMarca)
        {
            return "Marcaste divulgacion comercial: indica si es tu marca o contenido de marca (o desmarcala).";
        }
        if (Divulgar && ContenidoDeMarca && Privacidad == "SELF_ONLY")
        {
            return "El contenido de marca no puede ser privado: TikTok exige que lo vean otras personas.";
        }
        return null;
    }
}

public interface ITikTokConnectionService
{
    Task<IReadOnlyList<TikTokConnectionDto>> ListarAsync(CancellationToken ct = default);

    /// <summary>Si el boton "Conectar con TikTok" esta disponible (app de la plataforma configurada y habilitada).</summary>
    Task<bool> OAuthDisponibleAsync(CancellationToken ct = default);

    /// <summary>Si la app de TikTok de la plataforma ya paso la auditoria (si no, solo publica en privado).</summary>
    Task<bool> AppAuditadaAsync(CancellationToken ct = default);

    /// <summary>ADR-0255: la app de la plataforma es de TikTok API for Business (los videos salen siempre en publico).</summary>
    Task<bool> ApiNegociosAsync(CancellationToken ct = default);

    /// <summary>URL del dialogo de TikTok para el boton. Null si la app de la plataforma no esta habilitada.</summary>
    Task<string?> UrlAutorizacionAsync(string redirectUri, string state, CancellationToken ct = default);

    /// <summary>Canjea el code del callback, lee el perfil y guarda (o actualiza) la cuenta conectada.</summary>
    Task<TikTokOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default);

    /// <summary>Consulta en vivo lo que la cuenta permite publicar (creator_info).</summary>
    Task<TikTokCreatorInfoDto> CreatorInfoAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default);

    Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default);

    Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default);

    Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesTikTokRequest req, CancellationToken ct = default);

    Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Uso interno (cola/publicador): cuenta + token vigente. Si el token vence en menos de 5 minutos lo renueva con
    /// el refresh token y guarda los nuevos (TikTok los rota). Error legible si no se puede.
    /// </summary>
    Task<(TikTokCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default);
}

/// <summary>
/// Clasificacion de errores de TikTok (regla PURA), con la misma politica de la cola que Meta:
/// - Bloqueante (pausa la cuenta y avisa): token invalido o revocado, permisos, riesgo de spam, cuenta vetada, tope
///   de creadores activos de la app.
/// - Transitorio (reintento con espera): limite de velocidad, error interno, red.
/// - Contenido (falla esa publicacion): parametros, formato, duracion, dominio no verificado, privacidad no permitida.
/// </summary>
public static class TikTokErrorPolicy
{
    private static readonly HashSet<string> Bloqueantes = new(StringComparer.OrdinalIgnoreCase)
    {
        "access_token_invalid", "scope_not_authorized", "scope_permission_missed", "invalid_grant", "auth_removed",
        "spam_risk_too_many_posts", "spam_risk_user_banned_from_posting", "spam_risk_too_many_pending_share",
        "spam_risk", "reached_active_user_cap",
        // ADR-0255, API para negocios: sin permiso, acceso vencido/vacio/invalido, usuario invalido, refresh vencido
        // o invalido, app bloqueada o fuera de la lista, desarrollador sin permiso.
        "40001", "40102", "40103", "40104", "40105", "40106", "40107", "40113", "40118", "40125"
    };

    private static readonly HashSet<string> Transitorios = new(StringComparer.OrdinalIgnoreCase)
    {
        "rate_limit_exceeded", "internal_error", "internal", "temporarily_unavailable", "server_error",
        // ADR-0255, API para negocios: demasiadas llamadas.
        "40016", "40100", "40132", "40133"
    };

    public static PublishErrorKind Clasificar(string? code, int httpStatus)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return httpStatus == 0 || httpStatus >= 500 || httpStatus == 429 ? PublishErrorKind.Transitorio : PublishErrorKind.Contenido;
        }
        if (Bloqueantes.Contains(code)) { return PublishErrorKind.Bloqueante; }
        // API para negocios: 5xxxx = error del sistema de TikTok.
        var sistema = code.Length == 5 && code[0] == '5' && code.All(char.IsAsciiDigit);
        if (Transitorios.Contains(code) || sistema || httpStatus == 429 || httpStatus >= 500) { return PublishErrorKind.Transitorio; }
        return PublishErrorKind.Contenido;
    }

    /// <summary>Explicacion en espanol de los codigos mas comunes (para la bitacora y el error de la publicacion).</summary>
    public static string? Traducir(string? code) => code switch
    {
        "access_token_invalid" or "invalid_grant" => "El acceso a TikTok vencio o fue revocado: reconecta la cuenta.",
        "auth_removed" => "El usuario quito el permiso a la app en TikTok: reconecta la cuenta.",
        "scope_not_authorized" or "scope_permission_missed" => "Falta un permiso de TikTok (publicar o subir): reconecta la cuenta y acepta todos los permisos.",
        "spam_risk_too_many_posts" => "TikTok dice que la cuenta llego a su tope diario de publicaciones.",
        "spam_risk_user_banned_from_posting" => "TikTok tiene a la cuenta vetada para publicar.",
        "spam_risk_too_many_pending_share" => "Hay demasiados borradores pendientes en TikTok (maximo 5 en 24 h): que el creador los termine o descarte.",
        "spam_risk" or "spam_risk_text" => "TikTok lo marco como posible spam.",
        "reached_active_user_cap" => "La app de TikTok de la plataforma llego a su tope diario de cuentas que publican.",
        "unaudited_client_can_only_post_to_private_accounts" => "La app de TikTok aun no esta auditada: solo puede publicar en privado (\"Solo yo\") y la cuenta debe ser privada.",
        "url_ownership_unverified" => "TikTok no tiene verificado el dominio de las imagenes: hay que verificar el prefijo /mk/ en la app de TikTok.",
        "privacy_level_option_mismatch" => "La privacidad elegida ya no esta permitida en la cuenta: reprograma eligiendo otra.",
        "file_format_check_failed" => "TikTok no acepto el formato del archivo.",
        "duration_check_failed" => "El video es mas largo de lo que la cuenta puede publicar.",
        "frame_rate_check_failed" => "TikTok no acepto los cuadros por segundo del video (23 a 60).",
        "picture_size_check_failed" => "TikTok no acepto el tamano de la imagen o del video.",
        "video_pull_failed" or "photo_pull_failed" => "TikTok no pudo descargar el medio desde ECOREX.",
        "publish_cancelled" => "La publicacion se cancelo en TikTok.",
        "app_version_check_failed" => "El creador necesita una version mas reciente de la app de TikTok para recibir borradores.",
        "rate_limit_exceeded" or "40016" or "40100" or "40132" or "40133" => "TikTok pidio bajar el ritmo de llamadas.",
        "40001" => "La app de TikTok no tiene permiso para esta operacion: revisa los permisos de la app y reconecta la cuenta.",
        "40102" or "40104" or "40105" or "40106" => "El acceso a TikTok vencio o fue revocado: reconecta la cuenta.",
        "40103" or "40107" => "La autorizacion de TikTok vencio: reconecta la cuenta.",
        "40110" => "TikTok rechazo el codigo de autorizacion (vencio o ya se uso): conecta de nuevo.",
        "40113" => "TikTok bloqueo la app de la plataforma o no la encuentra.",
        "40118" or "40125" => "La app de TikTok de la plataforma no tiene acceso a esta funcion.",
        _ => null
    };

    public static string Explicar(PublishErrorKind kind) => kind switch
    {
        PublishErrorKind.Bloqueante => "TikTok bloqueo la publicacion o el acceso dejo de servir. La cuenta quedo PAUSADA: revisala en TikTok, reconecta si hace falta y reanuda.",
        PublishErrorKind.Transitorio => "TikTok no respondio o pidio bajar el ritmo.",
        PublishErrorKind.Duplicado => "TikTok dice que esta publicacion ya existe.",
        _ => "TikTok rechazo el contenido."
    };
}
