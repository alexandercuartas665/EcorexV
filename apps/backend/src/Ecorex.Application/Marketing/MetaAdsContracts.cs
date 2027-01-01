using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0265: contratos de la publicidad pagada en Meta. Ningun DTO lleva tokens ni secretos.
// ===========================================================================

/// <summary>Cuenta publicitaria tal como la ve la UI (sin token).</summary>
public sealed record MetaAdAccountDto(
    Guid Id, string AdAccountId, string Nombre, string Moneda, string? ZonaHoraria, int EstadoCuenta, bool TieneMedioPago,
    long? MinimoDiarioMinor, MetaConnectionMode Mode, bool HasOwnApp, DateTimeOffset? TokenExpiresAtUtc, string? Scopes,
    DateTimeOffset? LastValidatedAtUtc, Guid? MetaConnectionId, decimal? TopeDiarioMax, decimal? TopeMensual,
    DateTimeOffset? PausedAtUtc, string? PausedReason, decimal GastoMes, long Version)
{
    public bool Pausada => PausedAtUtc is not null;

    public bool Activa => EstadoCuenta == 1 && TieneMedioPago && !Pausada;

    public string EstadoTexto => MetaAdsRules.DescribirEstadoCuenta(EstadoCuenta);
}

/// <summary>Cuenta publicitaria devuelta por Meta tras el boton OAuth, para elegir (sin token).</summary>
public sealed record MetaCuentaCandidataDto(string AdAccountId, string Nombre, string Moneda, int EstadoCuenta, bool YaConectada);

/// <summary>Conectar una cuenta publicitaria pegando un token (Usuario del sistema, recomendado: no vence).</summary>
public sealed record ConectarCuentaAdsManualRequest(string AdAccountId, string AccessToken, string? OwnAppId, string? OwnAppSecret);

/// <summary>Topes de gasto y pagina por defecto (concurrencia optimista por Version). Montos en la moneda de la cuenta.</summary>
public sealed record GuardarTopesAdsRequest(Guid Id, long Version, decimal? TopeDiarioMax, decimal? TopeMensual, Guid? MetaConnectionId);

/// <summary>Publicacion que se puede promocionar (publicada en Facebook o Instagram, muro o reel).</summary>
public sealed record MetaPromocionableDto(
    Guid PublicationId, Guid PostId, string Titulo, MarketingChannel Canal, MarketingPublicationFormat? Formato,
    DateTimeOffset? PublicadaAtUtc, string? Permalink, string Cuenta, bool TieneEnlace, int Promociones);

/// <summary>Pedido de "Promocionar" desde la UI. Montos en la moneda de la cuenta; fechas en UTC.</summary>
public sealed record PromocionarRequest(
    Guid PublicationId, Guid AdAccountId, MarketingAdObjective Objetivo, MarketingAdBudgetType PresupuestoTipo, decimal Presupuesto,
    DateTimeOffset InicioUtc, DateTimeOffset? FinUtc, MetaAdsPublico Publico, Guid? WhatsAppLineId = null, string? MensajeBienvenida = null);

/// <summary>
/// ADR-0276: linea de WhatsApp que se puede elegir para "Mensajes por WhatsApp". CuentaConversaciones: la linea informa de
/// que anuncio llega el cliente (Evolution, YCloud y Meta Cloud; ver MetaAdsRules.LeeOrigenDeAnuncio). En las demas el
/// conteo de ECOREX quedaria siempre en 0.
/// </summary>
public sealed record MetaAdsLineaWhatsAppDto(Guid Id, string Nombre, string Numero, bool Conectada, bool CuentaConversaciones = true);

/// <summary>Resultado del Simular: las llamadas que se harian (sin token) o el problema que lo impide.</summary>
public sealed record SimulacionAdsDto(bool Ok, string? Error, IReadOnlyList<string> Llamadas, string? Resumen, bool AvisoSalud);

/// <summary>Promocion con sus cifras, tal como la ve la pestana Anuncios.</summary>
public sealed record MetaAdCampaignDto(
    Guid Id, Guid PublicationId, Guid PostId, string Titulo, MarketingChannel Canal, string? Permalink, Guid AdAccountRefId,
    string CuentaNombre, string Nombre, MarketingAdObjective Objetivo, MarketingAdBudgetType PresupuestoTipo, decimal Presupuesto,
    string Moneda, DateTimeOffset InicioUtc, DateTimeOffset? FinUtc, string PublicoTexto, MarketingAdCampaignStatus Estado,
    string? EstadoMeta, string? MotivoRechazo, string? AprobadaPorNombre, DateTimeOffset? AprobadaAtUtc, string? Error,
    string? ExternalCampaignId, DateTimeOffset? SincronizadaAtUtc, string? CreatedByName, DateTimeOffset CreatedAt,
    decimal Gasto, long Impresiones, long Alcance, long Clics, long Resultados, decimal? CostoPorResultado,
    DateTimeOffset? CifrasAtUtc, long Version, string? WhatsAppNumero = null, int ConversacionesEcorex = 0,
    bool CuentaConversaciones = true)
{
    public string EstadoMetaTexto => MetaAdsRules.DescribirEstadoMeta(EstadoMeta);

    /// <summary>Gasto maximo posible (null si es diaria sin fin).</summary>
    public decimal? GastoMaximo => MetaAdsRules.GastoMaximo(new MetaAdsPedido(Objetivo, PresupuestoTipo, Presupuesto, InicioUtc, FinUtc,
        MetaAdsPublico.Colombia));
}

/// <summary>Ciudad encontrada en Meta para el publico.</summary>
public sealed record MetaCiudadDto(string Key, string Nombre, string? Region, string? Pais);

/// <summary>
/// Cuenta lista para llamar a Meta (uso interno): la entidad, la credencial descifrada y la version. Nunca sale de la
/// capa de aplicacion.
/// </summary>
public sealed record MetaAdsCanal(MarketingAdAccount Cuenta, MetaCreds Creds, string Version);

public interface IMetaAdsService
{
    // ---- cuentas publicitarias
    Task<IReadOnlyList<MetaAdAccountDto>> ListarCuentasAsync(CancellationToken ct = default);

    Task<MarketingResult> ConectarCuentaManualAsync(ConectarCuentaAdsManualRequest req, CancellationToken ct = default);

    /// <summary>Relee la cuenta en Meta (estado, moneda, medio de pago, minimo) y revisa el token y sus permisos.</summary>
    Task<IReadOnlyList<MetaCheckDto>> DiagnosticoCuentaAsync(Guid id, CancellationToken ct = default);

    Task<MarketingResult> GuardarTopesAsync(GuardarTopesAdsRequest req, CancellationToken ct = default);

    Task<MarketingResult> PausarCuentaAsync(Guid id, string? motivo, CancellationToken ct = default);

    Task<MarketingResult> ReanudarCuentaAsync(Guid id, CancellationToken ct = default);

    /// <summary>Quita la cuenta (soft-delete, borra el token). No deja si tiene promociones activas o por aprobar.</summary>
    Task<MarketingResult> DesconectarCuentaAsync(Guid id, CancellationToken ct = default);

    // ---- promociones
    Task<IReadOnlyList<MetaPromocionableDto>> PromocionablesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<MetaCiudadDto>> BuscarCiudadesAsync(Guid adAccountId, string texto, string? pais, CancellationToken ct = default);

    /// <summary>
    /// ADR-0273: busca en Meta intereses, cargos, industrias o comportamientos para el publico. Sin tipo busca
    /// intereses, cargos e industrias a la vez. Industrias y comportamientos se filtran por nombre (Meta da la lista).
    /// </summary>
    Task<MetaBusquedaPerfiles> BuscarPerfilesAsync(Guid adAccountId, string texto, MetaAdsPerfilTipo? tipo, CancellationToken ct = default);

    /// <summary>
    /// Lista completa de una categoria de Meta (industrias o comportamientos), que llega entera y sin busqueda por texto.
    /// "Sugerir con IA" se la pasa a la IA para que elija por nombre exacto. Otro tipo devuelve vacio.
    /// </summary>
    Task<MetaBusquedaPerfiles> ListarCategoriasAsync(Guid adAccountId, MetaAdsPerfilTipo tipo, CancellationToken ct = default);

    /// <summary>
    /// Varias busquedas de un tipo cada una, en paralelo con un limite bajo (la cuenta se resuelve una sola vez, sin usar
    /// la BD en paralelo). Devuelve un resultado por busqueda, en el mismo orden; cada una trae como maximo
    /// <paramref name="maxPorBusqueda"/> perfiles.
    /// </summary>
    Task<IReadOnlyList<MetaBusquedaPerfiles>> BuscarVariosAsync(Guid adAccountId, IReadOnlyList<(string Texto, MetaAdsPerfilTipo Tipo)> busquedas,
        int maxPorBusqueda, CancellationToken ct = default);

    /// <summary>Valida y arma las llamadas sin enviar nada.</summary>
    Task<SimulacionAdsDto> SimularAsync(PromocionarRequest req, CancellationToken ct = default);

    /// <summary>ADR-0276: lineas de WhatsApp del tenant con numero, para el objetivo "Mensajes por WhatsApp".</summary>
    Task<IReadOnlyList<MetaAdsLineaWhatsAppDto>> LineasWhatsAppAsync(CancellationToken ct = default);

    /// <summary>Crea la promocion en Meta TODO EN PAUSA. Queda PendienteAprobacion; no gasta.</summary>
    Task<MarketingResult> CrearAsync(PromocionarRequest req, CancellationToken ct = default);

    /// <summary>Continua una creacion interrumpida desde el ultimo paso que Meta confirmo.</summary>
    Task<MarketingResult> ReintentarCreacionAsync(Guid id, CancellationToken ct = default);

    /// <summary>Activa campana, conjunto y anuncio en Meta (empieza a gastar). El llamador debe tener el permiso.</summary>
    Task<MarketingResult> AprobarYActivarAsync(Guid id, long version, CancellationToken ct = default);

    Task<MarketingResult> PausarAsync(Guid id, CancellationToken ct = default);

    /// <summary>Reactiva una promocion pausada (vuelve a gastar). El llamador debe tener el permiso de aprobar.</summary>
    Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default);

    /// <summary>Pausa y archiva en Meta; queda Finalizada. Nunca borra.</summary>
    Task<MarketingResult> FinalizarAsync(Guid id, CancellationToken ct = default);

    /// <summary>Descarta una promocion que no alcanzo a gastar (borrador, fallida o por aprobar): archiva en Meta lo creado.</summary>
    Task<MarketingResult> DescartarAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<MetaAdCampaignDto>> ListarAsync(CancellationToken ct = default);

    /// <summary>Sincroniza ya (estado y cifras) las promociones vivas del tenant actual. Devuelve cuantas.</summary>
    Task<int> SincronizarAhoraAsync(CancellationToken ct = default);

    // ---- worker
    Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default);

    Task<int> SyncDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default);
}
