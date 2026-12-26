using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0227: contratos de las paginas de Meta (Facebook + Instagram) conectadas por la empresa.
// Ningun DTO lleva tokens ni secretos.
// ===========================================================================

/// <summary>Pagina conectada tal como la ve la UI (sin token).</summary>
public sealed record MetaConnectionDto(
    Guid Id, string PageId, string PageName, string? IgUserId, string? IgUsername, MetaConnectionMode Mode,
    bool HasOwnApp, DateTimeOffset? TokenExpiresAtUtc, string? Scopes, DateTimeOffset? LastValidatedAtUtc,
    DateTimeOffset? PausedAtUtc, string? PausedReason, int MaxFeedPorDia, int MaxHistoriasPorDia, int MinutosEntre,
    int MinutosVariacion, TimeOnly HoraInicio, TimeOnly HoraFin, bool RevisarPromesasSalud, long Version)
{
    public bool Pausada => PausedAtUtc is not null;

    public string Nombre => IgUsername is null ? PageName : $"{PageName} / @{IgUsername}";
}

/// <summary>Conectar una pagina pegando el token (Usuario del sistema, token de pagina o app propia del cliente).</summary>
public sealed record ConectarMetaManualRequest(string PageId, string AccessToken, string? OwnAppId, string? OwnAppSecret);

/// <summary>Ajustes de ritmo y revision de una pagina conectada (concurrencia optimista por Version).</summary>
public sealed record GuardarAjustesMetaRequest(
    Guid Id, long Version, int MaxFeedPorDia, int MaxHistoriasPorDia, int MinutosEntre, int MinutosVariacion,
    TimeOnly HoraInicio, TimeOnly HoraFin, bool RevisarPromesasSalud);

/// <summary>Pagina devuelta por Meta tras el boton "Conectar con Facebook", para que el usuario elija (sin token).</summary>
public sealed record MetaPaginaCandidataDto(string PageId, string PageName, string? IgUsername, bool PuedePublicar, bool YaConectada);

/// <summary>Una verificacion del diagnostico de una pagina conectada.</summary>
public sealed record MetaCheckDto(string Nombre, bool Ok, string Detalle, bool Advertencia = false);

/// <summary>Resultado del canje del boton OAuth: nonce con las paginas candidatas (en memoria 10 min) o error.</summary>
public sealed record MetaOAuthResultado(bool Ok, string? Error, string? Nonce);

/// <summary>
/// Pagina lista para llamar a Meta (uso interno de la cola y los publicadores): la conexion, la credencial ya
/// descifrada y la version de la Graph API. Nunca sale de la capa de aplicacion.
/// </summary>
public sealed record MetaCanal(MarketingMetaConnection Conexion, MetaCreds Creds, string Version);

public interface IMetaConnectionService
{
    Task<IReadOnlyList<MetaConnectionDto>> ListarAsync(CancellationToken ct = default);

    /// <summary>Si el boton "Conectar con Facebook" esta disponible (app de la plataforma configurada y habilitada).</summary>
    Task<bool> OAuthDisponibleAsync(CancellationToken ct = default);

    Task<MarketingResult> ConectarManualAsync(ConectarMetaManualRequest req, CancellationToken ct = default);

    /// <summary>URL del dialogo de Meta para el boton. Null si la app de la plataforma no esta habilitada.</summary>
    /// <param name="incluirAnuncios">ADR-0265: pide tambien los permisos de publicidad (boton "Conectar cuenta publicitaria").</param>
    Task<string?> UrlAutorizacionAsync(string redirectUri, string state, bool incluirAnuncios = false, CancellationToken ct = default);

    /// <summary>Canjea el code del callback y deja las paginas candidatas en memoria bajo un nonce (10 min).</summary>
    Task<MetaOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default);

    /// <summary>Paginas candidatas de un nonce (solo del mismo tenant y usuario que inicio el boton).</summary>
    Task<IReadOnlyList<MetaPaginaCandidataDto>> CandidatasAsync(string nonce, CancellationToken ct = default);

    /// <summary>ADR-0265: cuentas publicitarias del mismo nonce (vacio si el usuario no concedio permisos de anuncios).</summary>
    Task<IReadOnlyList<MetaCuentaCandidataDto>> CuentasCandidatasAsync(string nonce, CancellationToken ct = default);

    /// <summary>Guarda las paginas y (ADR-0265) las cuentas publicitarias elegidas; al menos una de las dos.</summary>
    Task<MarketingResult> GuardarCandidatasAsync(string nonce, IReadOnlyList<string> pageIds, IReadOnlyList<string>? adAccountIds = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default);

    /// <summary>Sube una imagen de la biblioteca como foto NO publicada y la borra: prueba el permiso sin dejar rastro.</summary>
    Task<MarketingResult> PruebaOcultaAsync(Guid id, CancellationToken ct = default);

    Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default);

    Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default);

    Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesMetaRequest req, CancellationToken ct = default);

    Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default);

    /// <summary>Uso interno (cola/publicadores): conexion + credencial descifrada. Error legible si no se puede.</summary>
    Task<(MetaCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default);
}
