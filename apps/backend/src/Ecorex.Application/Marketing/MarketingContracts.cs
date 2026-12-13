using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// Modulo Marketing - Estudio de contenido (ADR-0217): contratos de la capa de aplicacion.
// ===========================================================================

/// <summary>Resultado de una operacion del modulo: ok + error legible para el usuario + id afectado.</summary>
public sealed record MarketingResult(bool Ok, string? Error, Guid? Id = null)
{
    public static MarketingResult Bien(Guid? id = null) => new(true, null, id);
    public static MarketingResult Mal(string error) => new(false, error);
}

public sealed record MarketingCampaignDto(
    Guid Id, string Nombre, string? Objetivo, string? Color, DateOnly? FechaInicio, DateOnly? FechaFin, int Piezas);

public sealed record MarketingAssetDto(
    Guid Id, Guid FileId, MarketingAssetKind Kind, string FileName, string? MimeType, long SizeBytes,
    int? Width, int? Height, string? Descripcion, string? Etiquetas, Guid? CampaignId, DateTimeOffset CreatedAt,
    string? CreatedByName, int UsosEnPiezas)
{
    /// <summary>URL con sesion (streaming con rangos) para ver el medio dentro de la app.</summary>
    public string Url => MarketingService.MediaUrl(FileId);
}

/// <summary>Tarjeta de una pieza en el tablero.</summary>
public sealed record MarketingPostCardDto(
    Guid Id, string Titulo, string? Texto, MarketingPostStatus Status, Guid? CampaignId, string? CampaignNombre,
    string? CampaignColor, string? ResponsableNombre, DateOnly? FechaObjetivo, int Orden, Guid? PortadaFileId,
    MarketingAssetKind? PortadaKind, int Medios, DateTimeOffset? ProximaPublicacionUtc, int PublicacionesFallidas,
    IReadOnlyList<MarketingChannel> Canales, long Version);

public sealed record MarketingPublicationDto(
    Guid Id, Guid PostId, string PostTitulo, MarketingChannel Channel, Guid? WhatsAppLineId, string? LineaNombre,
    DateTimeOffset ScheduledAtUtc, MarketingPublicationStatus Status, int Intentos, DateTimeOffset? PublicadaAtUtc,
    string? Error, int PartesPublicadas, string? TextoCanal, Guid? CampaignId, string? CampaignColor, int Vistas = 0,
    Guid? MetaConnectionId = null, MarketingPublicationFormat? Formato = null, string? Permalink = null,
    Guid? TikTokConnectionId = null, MarketingCifrasDto? Cifras = null);

/// <summary>Cifras de una publicacion en Facebook/Instagram. Null = Meta aun no la entrega.</summary>
public sealed record MarketingCifrasDto(long? Vistas, long? Alcance, long? MeGusta, long? Comentarios, long? Compartidos,
    long? Guardados, DateTimeOffset? ActualizadoAtUtc, string? Error);

/// <summary>Una persona que vio una publicacion (estado de WhatsApp). Nombre resuelto desde las conversaciones
/// de la empresa cuando se conoce; Telefono null si WhatsApp entrego un id privado (@lid).</summary>
public sealed record MarketingViewerDto(string ViewerJid, string? Telefono, string? Nombre, DateTimeOffset VistoAtUtc);

public sealed record MarketingEventDto(DateTimeOffset At, string Tipo, string? Detalle, string? Actor);

public sealed record MarketingPostDetailDto(
    Guid Id, string Titulo, string? Texto, string? Hashtags, string? Enlace, MarketingPostStatus Status,
    Guid? CampaignId, Guid? ResponsableUserId, string? ResponsableNombre, DateOnly? FechaObjetivo, string? ColorFondo,
    DateTimeOffset? PublicadoAt, string? CreatedByName, DateTimeOffset CreatedAt, long Version,
    IReadOnlyList<MarketingAssetDto> Medios, IReadOnlyList<MarketingPublicationDto> Publicaciones,
    IReadOnlyList<MarketingEventDto> Bitacora);

public sealed record MarketingLineOptionDto(Guid Id, string Nombre, string? Numero, bool Conectada);

public sealed record MarketingUserOptionDto(Guid Id, string Nombre);

public sealed record GuardarCampanaRequest(
    Guid? Id, string Nombre, string? Objetivo, string? Color, DateOnly? FechaInicio, DateOnly? FechaFin);

/// <summary>
/// Crear o editar una pieza. <see cref="Version"/> es obligatorio al editar (concurrencia optimista). Los
/// medios se reemplazan por la lista dada, en ese orden.
/// </summary>
public sealed record GuardarPiezaRequest(
    Guid? Id, long? Version, string Titulo, string? Texto, string? Hashtags, string? Enlace, Guid? CampaignId,
    Guid? ResponsableUserId, DateOnly? FechaObjetivo, string? ColorFondo, IReadOnlyList<Guid> AssetIds,
    MarketingPostStatus? StatusInicial = null);

/// <summary>
/// Programar una pieza en un canal. <see cref="FechaHoraLocal"/> esta en la zona del tenant; null = publicar
/// ya (el worker la toma en su siguiente ciclo).
/// </summary>
/// <summary>Programar una pieza. WhatsApp: linea. Facebook/Instagram (ADR-0227): pagina conectada + formato.</summary>
public sealed record ProgramarPublicacionRequest(
    Guid PostId, MarketingChannel Channel, Guid? WhatsAppLineId, DateTime? FechaHoraLocal, string? TextoCanal,
    Guid? MetaConnectionId = null, MarketingPublicationFormat? Formato = null,
    Guid? TikTokConnectionId = null, TikTokOpciones? TikTok = null);

public interface IMarketingService
{
    // ---- Campanas ----
    Task<IReadOnlyList<MarketingCampaignDto>> ListarCampanasAsync(CancellationToken ct = default);
    Task<MarketingResult> GuardarCampanaAsync(GuardarCampanaRequest req, CancellationToken ct = default);
    Task<MarketingResult> EliminarCampanaAsync(Guid id, CancellationToken ct = default);

    // ---- Biblioteca ----
    Task<IReadOnlyList<MarketingAssetDto>> ListarMediosAsync(string? buscar = null, MarketingAssetKind? kind = null,
        Guid? campaignId = null, CancellationToken ct = default);
    /// <param name="fileRef2">Ref2 opcional del archivo en el gestor (p.ej. el enlace de subida que lo trajo, ADR-0228).</param>
    Task<MarketingResult> SubirMedioAsync(Stream content, string fileName, string? contentType, Guid? campaignId,
        CancellationToken ct = default, string? fileRef2 = null);
    Task<MarketingResult> ActualizarMedioAsync(Guid id, string? descripcion, string? etiquetas, Guid? campaignId,
        CancellationToken ct = default);
    Task<MarketingResult> EliminarMedioAsync(Guid id, CancellationToken ct = default);

    // ---- Piezas ----
    Task<IReadOnlyList<MarketingPostCardDto>> TableroAsync(Guid? campaignId = null, string? buscar = null,
        bool incluirArchivadas = false, CancellationToken ct = default);
    Task<MarketingPostDetailDto?> DetalleAsync(Guid id, CancellationToken ct = default);
    Task<MarketingResult> GuardarPiezaAsync(GuardarPiezaRequest req, CancellationToken ct = default);
    Task<MarketingResult> MoverAsync(Guid id, MarketingPostStatus destino, long version, CancellationToken ct = default);
    Task<MarketingResult> MarcarPublicadaAsync(Guid id, string? nota, CancellationToken ct = default);
    Task<MarketingResult> EliminarPiezaAsync(Guid id, CancellationToken ct = default);

    // ---- Publicaciones ----
    Task<MarketingResult> ProgramarAsync(ProgramarPublicacionRequest req, CancellationToken ct = default);
    Task<MarketingResult> CancelarPublicacionAsync(Guid publicationId, CancellationToken ct = default);
    Task<MarketingResult> ReintentarPublicacionAsync(Guid publicationId, CancellationToken ct = default);

    /// <summary>ADR-0227: aprueba una publicacion en "Requiere revision" (promesas de salud) y la devuelve a la cola.</summary>
    Task<MarketingResult> AprobarRevisionAsync(Guid publicationId, CancellationToken ct = default);
    Task<IReadOnlyList<MarketingPublicationDto>> ListarPublicacionesAsync(DateTimeOffset? desdeUtc = null,
        DateTimeOffset? hastaUtc = null, CancellationToken ct = default);

    /// <summary>Quienes vieron una publicacion (mas recientes primero).</summary>
    Task<IReadOnlyList<MarketingViewerDto>> ListarVistasAsync(Guid publicationId, CancellationToken ct = default);

    // ---- Opciones ----
    Task<IReadOnlyList<MarketingLineOptionDto>> LineasEstadoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MarketingUserOptionDto>> UsuariosAsync(CancellationToken ct = default);
    Task<TimeZoneInfo> ZonaAsync(CancellationToken ct = default);
}

/// <summary>Un medio de la pieza tal como lo necesita un canal para publicarlo.</summary>
public sealed record MarketingPublishItem(MarketingAssetKind Kind, Guid FileId, string FileName, string? MimeType, long SizeBytes);

/// <summary>Lo que se publica en un canal: texto ya compuesto + medios en orden.</summary>
public sealed record MarketingPublishRequest(
    Guid PublicationId, MarketingChannel Channel, Guid? WhatsAppLineId, string Texto, string? ColorFondo,
    IReadOnlyList<MarketingPublishItem> Medios, int PartesYaPublicadas,
    Guid? MetaConnectionId = null, MarketingPublicationFormat? Formato = null, bool Simular = false,
    Guid? TikTokConnectionId = null, string? OpcionesCanal = null);

/// <summary>
/// Resultado de publicar: cuantas partes (medios) quedaron publicadas en total y los ids externos. Meta (ADR-0227)
/// agrega el enlace publico, el tipo de error (la cola decide pausar, reintentar o fallar) y, en simulacro, el
/// detalle de las llamadas.
/// </summary>
public sealed record MarketingPublishResult(bool Ok, int PartesPublicadas, IReadOnlyList<string> ExternalIds, string? Error,
    string? Permalink = null, PublishErrorKind? ErrorKind = null, string? Detalle = null);

/// <summary>
/// Publicador de UN canal (estrategia). Fase 1: estados de WhatsApp; Facebook, Instagram, LinkedIn y TikTok
/// se agregan como nuevas implementaciones sin tocar la cola ni la UI.
/// </summary>
public interface IMarketingChannelPublisher
{
    MarketingChannel Channel { get; }

    Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default);
}

/// <summary>Cola de publicacion: la procesa el worker de marketing cada minuto.</summary>
public interface IMarketingPublishService
{
    /// <summary>Barrido de PLATAFORMA (sin tenant): tenants con publicaciones vencidas o colgadas. Solo ids.</summary>
    Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default);

    /// <summary>Publica lo vencido del tenant activo (AmbientTenantContext). Devuelve cuantas publicaciones proceso.</summary>
    Task<int> PublishDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default);

    /// <summary>
    /// Simulacro (ADR-0227): valida la pieza contra el canal y arma las llamadas que haria el publicador, sin
    /// enviar nada a Meta. Detalle = las llamadas en texto (sin tokens).
    /// </summary>
    Task<MarketingSimulacion> SimularAsync(ProgramarPublicacionRequest req, CancellationToken ct = default);
}

/// <summary>Resultado del simulacro: error de validacion o las llamadas que se harian.</summary>
public sealed record MarketingSimulacion(bool Ok, string? Error, string? Detalle);
