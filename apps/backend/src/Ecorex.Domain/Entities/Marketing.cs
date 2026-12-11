using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// ===========================================================================
// Modulo MARKETING - Estudio de contenido (ADR-0217).
// Biblioteca de medios (imagenes y videos), piezas de contenido con su estado
// (Idea -> En desarrollo -> Listo -> Programado -> Publicado), campanas, calendario
// y cola de publicacion programada por canal. Fase 1: estados de WhatsApp (linea
// Evolution). Facebook, Instagram, LinkedIn y TikTok entran como canales nuevos
// (IMarketingChannelPublisher) en fases siguientes.
// ===========================================================================

/// <summary>Tipo de medio de la biblioteca de marketing.</summary>
public enum MarketingAssetKind
{
    Imagen = 1,
    Video = 2
}

/// <summary>
/// Estado de una pieza de contenido. Sin etapa de revision (decision del usuario 2026-12-01): solo una pieza
/// en <see cref="Listo"/> se puede programar; <see cref="Programado"/> y <see cref="Publicado"/> los pone el
/// sistema segun su cola de publicaciones.
/// </summary>
public enum MarketingPostStatus
{
    Idea = 1,
    EnDesarrollo = 2,
    Listo = 3,
    Programado = 4,
    Publicado = 5,
    Archivado = 6
}

/// <summary>Canal al que se publica una pieza.</summary>
public enum MarketingChannel
{
    /// <summary>Estado (historia) de WhatsApp desde una linea Evolution. Meta/YCloud/Gupshup no publican estados.</summary>
    WhatsAppEstado = 1,
    Facebook = 2,
    Instagram = 3,
    LinkedIn = 4,
    TikTok = 5
}

/// <summary>Estado de una publicacion programada (pieza x canal x fecha).</summary>
public enum MarketingPublicationStatus
{
    Programada = 1,
    Publicando = 2,
    Publicada = 3,
    Fallida = 4,
    Cancelada = 5,

    /// <summary>
    /// Retenida para revision humana (ADR-0227): el texto tiene promesas de salud y la conexion de Meta pide
    /// revisarlas. La cola NO la toma hasta que alguien la apruebe (pasa a Programada) o la descarte (Cancelada).
    /// </summary>
    RequiereRevision = 6
}

/// <summary>Formato de una publicacion en Facebook/Instagram (ADR-0227). WhatsApp siempre es estado.</summary>
public enum MarketingPublicationFormat
{
    /// <summary>Publicacion del muro / feed (texto, foto, varias fotos o video; carrusel en Instagram).</summary>
    Feed = 1,

    /// <summary>Historia (24 h): una historia por medio, en orden.</summary>
    Historia = 2,

    /// <summary>Reel de Instagram (un video).</summary>
    Reel = 3
}

/// <summary>Como se conecto una pagina de Meta (ADR-0227).</summary>
public enum MetaConnectionMode
{
    /// <summary>Boton "Conectar con Facebook" (app de Meta de la plataforma).</summary>
    OAuth = 1,

    /// <summary>Token pegado a mano (Usuario del sistema o app propia del cliente).</summary>
    Manual = 2
}

/// <summary>Campana: agrupa piezas con un objetivo y un rango de fechas. TENANT-SCOPED, borrado logico.</summary>
public sealed class MarketingCampaign : TenantEntity, ISoftDeletable
{
    public string Nombre { get; set; } = string.Empty;

    public string? Objetivo { get; set; }

    /// <summary>Color hex para el calendario y las etiquetas (ej. "#2F6FEB").</summary>
    public string? Color { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>
/// Medio de la biblioteca (imagen o video). El binario vive en el gestor unificado de archivos (StoredFile,
/// modulo "marketing"); se sirve con sesion para la app y por una URL publica no adivinable para que los
/// canales (Evolution, Meta) lo descarguen al publicar. TENANT-SCOPED, borrado logico (el binario se conserva
/// para no romper lo ya publicado).
/// </summary>
public sealed class MarketingAsset : TenantEntity, ISoftDeletable
{
    public Guid StoredFileId { get; set; }

    public MarketingAssetKind Kind { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string? MimeType { get; set; }

    public long SizeBytes { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    /// <summary>Descripcion / texto alternativo.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Etiquetas separadas por coma (busqueda y filtro).</summary>
    public string? Etiquetas { get; set; }

    public Guid? CampaignId { get; set; }

    public string? CreatedByName { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>
/// Pieza de contenido (la publicacion): texto base, hashtags, enlace y sus medios. Agregado raiz con
/// concurrencia optimista (regla 8). TENANT-SCOPED, borrado logico.
/// </summary>
public sealed class MarketingPost : TenantEntity, ISoftDeletable, IVersioned
{
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Texto base (caption) de la publicacion.</summary>
    public string? Texto { get; set; }

    public string? Hashtags { get; set; }

    public string? Enlace { get; set; }

    public MarketingPostStatus Status { get; set; } = MarketingPostStatus.Idea;

    public Guid? CampaignId { get; set; }

    /// <summary>Usuario del tenant responsable de la pieza (opcional).</summary>
    public Guid? ResponsableUserId { get; set; }

    public string? ResponsableNombre { get; set; }

    /// <summary>Fecha objetivo de salida (dia en la zona del tenant), informativa para el calendario.</summary>
    public DateOnly? FechaObjetivo { get; set; }

    /// <summary>Orden dentro de su columna del tablero.</summary>
    public int Orden { get; set; }

    /// <summary>Color de fondo para un estado de WhatsApp de solo texto.</summary>
    public string? ColorFondo { get; set; }

    public DateTimeOffset? PublicadoAt { get; set; }

    public string? CreatedByName { get; set; }

    public ICollection<MarketingPostAsset> Medios { get; set; } = new List<MarketingPostAsset>();

    public long Version { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Medio de una pieza, en orden (carrusel). Vive y muere con la pieza.</summary>
public sealed class MarketingPostAsset : TenantEntity
{
    public Guid PostId { get; set; }
    public MarketingPost? Post { get; set; }

    public Guid AssetId { get; set; }
    public MarketingAsset? Asset { get; set; }

    public int Orden { get; set; }
}

/// <summary>
/// Publicacion programada de una pieza en un canal a una fecha (UTC). La cola la procesa el worker de
/// marketing. <see cref="PartesPublicadas"/> permite reanudar una pieza de varios medios sin repetir los ya
/// publicados. Concurrencia optimista para que dos ciclos no tomen la misma publicacion.
/// </summary>
public sealed class MarketingPublication : TenantEntity, IVersioned
{
    public Guid PostId { get; set; }
    public MarketingPost? Post { get; set; }

    public MarketingChannel Channel { get; set; }

    /// <summary>Linea de WhatsApp (Evolution) para el canal WhatsAppEstado.</summary>
    public Guid? WhatsAppLineId { get; set; }

    /// <summary>Pagina de Meta conectada (canales Facebook e Instagram, ADR-0227).</summary>
    public Guid? MetaConnectionId { get; set; }

    /// <summary>Cuenta de TikTok conectada (canal TikTok, ADR-0229).</summary>
    public Guid? TikTokConnectionId { get; set; }

    /// <summary>
    /// Opciones propias del canal en JSON (TikTok: privacidad, comentarios, duo, stitch, divulgacion comercial,
    /// modo directo o borrador). Null en los canales que no las usan.
    /// </summary>
    public string? OpcionesCanal { get; set; }

    /// <summary>Formato en Facebook/Instagram (feed, historia o reel). Null en WhatsApp.</summary>
    public MarketingPublicationFormat? Formato { get; set; }

    /// <summary>Enlace publico de lo publicado (permalink de Meta), cuando el canal lo da.</summary>
    public string? Permalink { get; set; }

    public DateTimeOffset ScheduledAtUtc { get; set; }

    public MarketingPublicationStatus Status { get; set; } = MarketingPublicationStatus.Programada;

    /// <summary>Texto propio para este canal; null = usa el texto base de la pieza.</summary>
    public string? TextoCanal { get; set; }

    public int Intentos { get; set; }

    public DateTimeOffset? UltimoIntentoAtUtc { get; set; }

    public DateTimeOffset? PublicadaAtUtc { get; set; }

    /// <summary>Cuantos medios de la pieza ya salieron (reanudacion sin duplicar).</summary>
    public int PartesPublicadas { get; set; }

    /// <summary>Id(s) externos devueltos por el canal, separados por coma.</summary>
    public string? ExternalIds { get; set; }

    public string? Error { get; set; }

    public string? CreatedByName { get; set; }

    public long Version { get; set; }
}

/// <summary>
/// Una persona que VIO una publicacion (hoy: estado de WhatsApp). Llega por el webhook de Evolution (parche
/// propio de evo2, ADR-0219) con el id del estado y el jid de quien lo vio. Una fila por (publicacion, persona):
/// si ve varias partes del mismo estado cuenta una vez. Append-only.
/// </summary>
public sealed class MarketingPublicationView : TenantEntity
{
    public Guid PublicationId { get; set; }

    /// <summary>Id del estado (parte) visto, tal como lo devolvio el canal al publicar.</summary>
    public string ExternalMessageId { get; set; } = string.Empty;

    /// <summary>Jid de quien lo vio (573001112233@s.whatsapp.net o un @lid privado).</summary>
    public string ViewerJid { get; set; } = string.Empty;

    /// <summary>Solo digitos cuando el jid trae el numero; null para jids privados (@lid).</summary>
    public string? ViewerPhone { get; set; }

    public DateTimeOffset VistoAtUtc { get; set; }
}

/// <summary>
/// Cifras de una publicacion en Facebook o Instagram (ADR-0227): una fila por publicacion, se actualiza en cada
/// consulta. Meta solo entrega totales, no quien vio. Va aparte de <see cref="MarketingPublication"/> para no chocar
/// con su control de concurrencia.
/// </summary>
public sealed class MarketingPublicationStats : TenantEntity
{
    public Guid PublicationId { get; set; }

    public long? Vistas { get; set; }

    /// <summary>Personas distintas que la vieron.</summary>
    public long? Alcance { get; set; }

    public long? MeGusta { get; set; }

    public long? Comentarios { get; set; }

    public long? Compartidos { get; set; }

    /// <summary>Solo Instagram.</summary>
    public long? Guardados { get; set; }

    /// <summary>Ultima consulta que trajo cifras; null si aun no ha traido ninguna.</summary>
    public DateTimeOffset? ActualizadoAtUtc { get; set; }

    /// <summary>Ultima consulta a Meta, con o sin exito.</summary>
    public DateTimeOffset IntentoAtUtc { get; set; }

    /// <summary>Por que falta alguna cifra (permiso, conexion); null si todo vino.</summary>
    public string? Error { get; set; }
}

/// <summary>Bitacora APPEND-ONLY de una pieza (cambios de estado, programaciones, resultados).</summary>
public sealed class MarketingPostEvent : TenantEntity
{
    public Guid PostId { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public string? Detalle { get; set; }

    public string? ActorNombre { get; set; }
}

/// <summary>
/// Pagina de Facebook (y su Instagram profesional vinculado, si lo tiene) conectada por una empresa para publicar
/// desde el Estudio de contenido (ADR-0227). Una fila por pagina. El token (de pagina o de Usuario del sistema) y
/// el App Secret propio se guardan CIFRADOS (ISecretProtector) y nunca se exponen ni se loggean.
/// Lleva los controles de ritmo que protegen la cuenta de Meta (tope diario, separacion, franja horaria) y la
/// pausa: ante un bloqueo (368), token invalido (190) o permisos (10, 200-299) la cola deja de publicar en esta
/// pagina hasta que alguien la reanude. TENANT-SCOPED, borrado logico, concurrencia optimista.
/// </summary>
public sealed class MarketingMetaConnection : TenantEntity, ISoftDeletable, IVersioned
{
    public string PageId { get; set; } = string.Empty;

    public string PageName { get; set; } = string.Empty;

    /// <summary>Id de la cuenta profesional de Instagram vinculada a la pagina (null si no tiene).</summary>
    public string? IgUserId { get; set; }

    public string? IgUsername { get; set; }

    public MetaConnectionMode Mode { get; set; } = MetaConnectionMode.Manual;

    /// <summary>Token de acceso de la pagina (o de Usuario del sistema), cifrado en reposo.</summary>
    public string? AccessTokenEncrypted { get; set; }

    /// <summary>
    /// App Secret de la app de Meta PROPIA del cliente (modo manual), cifrado. Null = se usa el de la app de la
    /// plataforma (MetaAppConfig) para el appsecret_proof, o ninguno si la plataforma no tiene app.
    /// </summary>
    public string? OwnAppSecretEncrypted { get; set; }

    /// <summary>App ID de la app propia del cliente (modo manual, para debug_token). No es secreto.</summary>
    public string? OwnAppId { get; set; }

    /// <summary>Vencimiento del token segun Meta (debug_token). Null = no vence o desconocido.</summary>
    public DateTimeOffset? TokenExpiresAtUtc { get; set; }

    /// <summary>Permisos concedidos (separados por coma), segun la ultima validacion.</summary>
    public string? Scopes { get; set; }

    public DateTimeOffset? LastValidatedAtUtc { get; set; }

    /// <summary>Si tiene valor, la cola no publica en esta pagina (pausa manual o por error bloqueante).</summary>
    public DateTimeOffset? PausedAtUtc { get; set; }

    public string? PausedReason { get; set; }

    // ---- Ritmo (valores por defecto del encargo; ajustables por empresa) ----

    /// <summary>Maximo de publicaciones de muro/feed (y reels) por dia, por red.</summary>
    public int MaxFeedPorDia { get; set; } = 3;

    /// <summary>Maximo de historias por dia, por red.</summary>
    public int MaxHistoriasPorDia { get; set; } = 5;

    /// <summary>Separacion minima entre publicaciones de esta pagina, en minutos.</summary>
    public int MinutosEntre { get; set; } = 45;

    /// <summary>Variacion aleatoria que se suma al reprogramar, en minutos (ritmo humano).</summary>
    public int MinutosVariacion { get; set; } = 10;

    /// <summary>Hora local (zona del tenant) desde la que se puede publicar.</summary>
    public TimeOnly HoraInicio { get; set; } = new(7, 0);

    /// <summary>Hora local (zona del tenant) a partir de la que ya no se publica.</summary>
    public TimeOnly HoraFin { get; set; } = new(21, 0);

    /// <summary>Retener para revision humana los textos con promesas de salud (politica de Meta).</summary>
    public bool RevisarPromesasSalud { get; set; } = true;

    public string? CreatedByName { get; set; }

    public long Version { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>
/// Cuenta de TikTok conectada por una empresa para publicar desde el Estudio de contenido (ADR-0229). Una fila por
/// cuenta (open_id de TikTok). Se conecta SOLO con el boton OAuth de la app de TikTok de la plataforma: el token de
/// acceso dura 2 h y se renueva con el refresh token (180 dias, rota en cada renovacion); ambos se guardan CIFRADOS (ISecretProtector) y
/// nunca se exponen ni se loggean. Lleva los mismos controles de ritmo y la pausa que las paginas de Meta.
/// TENANT-SCOPED, borrado logico, concurrencia optimista.
/// </summary>
public sealed class MarketingTikTokConnection : TenantEntity, ISoftDeletable, IVersioned
{
    /// <summary>Identificador del usuario de TikTok para la app (open_id).</summary>
    public string OpenId { get; set; } = string.Empty;

    /// <summary>Usuario (@) de la cuenta, cuando TikTok lo entrega.</summary>
    public string? Username { get; set; }

    /// <summary>Nombre visible de la cuenta (display_name / creator_nickname).</summary>
    public string DisplayName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    /// <summary>Token de acceso (2 h), cifrado.</summary>
    public string? AccessTokenEncrypted { get; set; }

    public DateTimeOffset? AccessExpiresAtUtc { get; set; }

    /// <summary>Refresh token (180 dias), cifrado. TikTok devuelve uno nuevo en cada renovacion: siempre se guarda el ultimo.</summary>
    public string? RefreshTokenEncrypted { get; set; }

    public DateTimeOffset? RefreshExpiresAtUtc { get; set; }

    /// <summary>Permisos concedidos (separados por coma).</summary>
    public string? Scopes { get; set; }

    public DateTimeOffset? LastValidatedAtUtc { get; set; }

    /// <summary>Si tiene valor, la cola no publica en esta cuenta (pausa manual o por error bloqueante).</summary>
    public DateTimeOffset? PausedAtUtc { get; set; }

    public string? PausedReason { get; set; }

    // ---- Ritmo (mismos criterios del encargo de Meta; ajustables por empresa) ----

    /// <summary>Maximo de publicaciones por dia en esta cuenta.</summary>
    public int MaxPorDia { get; set; } = 3;

    /// <summary>Separacion minima entre publicaciones de esta cuenta, en minutos.</summary>
    public int MinutosEntre { get; set; } = 45;

    /// <summary>Variacion aleatoria que se suma al reprogramar, en minutos.</summary>
    public int MinutosVariacion { get; set; } = 10;

    public TimeOnly HoraInicio { get; set; } = new(7, 0);

    public TimeOnly HoraFin { get; set; } = new(21, 0);

    /// <summary>Retener para revision humana los textos con promesas de salud.</summary>
    public bool RevisarPromesasSalud { get; set; } = true;

    public string? CreatedByName { get; set; }

    public long Version { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}
