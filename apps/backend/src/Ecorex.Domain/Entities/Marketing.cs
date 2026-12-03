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
    Cancelada = 5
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

/// <summary>Bitacora APPEND-ONLY de una pieza (cambios de estado, programaciones, resultados).</summary>
public sealed class MarketingPostEvent : TenantEntity
{
    public Guid PostId { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public string? Detalle { get; set; }

    public string? ActorNombre { get; set; }
}
