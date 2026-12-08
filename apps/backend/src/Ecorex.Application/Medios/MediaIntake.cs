namespace Ecorex.Application.Medios;

/// <summary>
/// Destino de una imagen o video que entra al sistema por la IA (ADR-0228): la GALERIA de plantillas (correo y
/// WhatsApp, URL publica /i/...) o la BIBLIOTECA del Estudio de contenido (piezas y estados).
/// </summary>
public enum MediaDestino
{
    GaleriaPlantillas = 0,
    BibliotecaEstudio = 1,
}

/// <summary>Claves en texto de <see cref="MediaDestino"/> (las que ve la IA) y sus limites.</summary>
public static class MediaDestinos
{
    public const string Galeria = "galeria_plantillas";
    public const string Biblioteca = "biblioteca_estudio";

    public static MediaDestino? Parse(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        Galeria or "galeria" or "plantillas" => MediaDestino.GaleriaPlantillas,
        Biblioteca or "biblioteca" or "estudio" => MediaDestino.BibliotecaEstudio,
        _ => null,
    };

    public static string Key(MediaDestino d) => d == MediaDestino.GaleriaPlantillas ? Galeria : Biblioteca;

    public static string Nombre(MediaDestino d) => d == MediaDestino.GaleriaPlantillas
        ? "Galeria de plantillas (correo y WhatsApp)"
        : "Biblioteca del Estudio de contenido";

    /// <summary>Formatos y topes legibles (pagina de subida y descripcion de las herramientas).</summary>
    public static string Formatos(MediaDestino d) => d == MediaDestino.GaleriaPlantillas
        ? "Imagenes PNG, JPG o GIF de hasta 3 MB (ideal menos de 300 KB para correos)."
        : "Imagenes JPG, PNG, GIF o WEBP de hasta 20 MB, o videos MP4, M4V, MOV o WEBM de hasta 500 MB.";

    /// <summary>Atributo accept del selector de archivos.</summary>
    public static string Accept(MediaDestino d) => d == MediaDestino.GaleriaPlantillas
        ? "image/png,image/jpeg,image/gif"
        : "image/*,video/mp4,video/quicktime,video/webm,.m4v";

    /// <summary>Tope en bytes de UN archivo (el mayor del destino; el servicio afina por tipo).</summary>
    public static long MaxBytes(MediaDestino d) => d == MediaDestino.GaleriaPlantillas
        ? Gestor.TemplateGalleryService.MaxBytes
        : Marketing.MarketingRules.MaxVideoBytes;
}

/// <summary>
/// Enlace de subida (ADR-0228). Viaja CIFRADO dentro del token (Data Protection, proposito propio), sin fila en BD:
/// tenant, usuario dueno del token MCP que lo pidio, destino, campana/descripcion opcionales, tope de archivos y
/// vencimiento. Las subidas hechas con el quedan marcadas en el gestor de archivos (Ref2 = <see cref="FileTag"/>).
/// </summary>
public sealed record UploadTicket(
    Guid Id, Guid TenantId, Guid PlatformUserId, MediaDestino Destino, Guid? CampaignId, string? Descripcion,
    int MaxArchivos, DateTimeOffset ExpiresAt)
{
    /// <summary>Marca de los archivos subidos con este enlace (Ref2 del StoredFile).</summary>
    public string FileTag => FileTagOf(Id);

    public static string FileTagOf(Guid ticketId) => $"subida:{ticketId:N}";
}

/// <summary>Cifra/descifra el enlace de subida. Implementado en Infrastructure con Data Protection.</summary>
public interface IUploadTicketProtector
{
    string Protect(UploadTicket ticket);

    /// <summary>El ticket o null si el token esta alterado / es de otro entorno. NO valida el vencimiento.</summary>
    UploadTicket? Unprotect(string token);
}

/// <summary>Enlace emitido: la URL para la persona y la del API para un agente con codigo (mismo token).</summary>
public sealed record UploadTicketIssued(Guid TicketId, MediaDestino Destino, string Token, string Url, string ApiUrl,
    DateTimeOffset ExpiresAt, int MaxArchivos);

/// <summary>Estado de un enlace para la pagina publica (sin datos del tenant salvo el nombre de la empresa).</summary>
public sealed record UploadTicketView(bool Valido, string? Motivo, string? Empresa, MediaDestino Destino, int Subidos,
    int Restantes, DateTimeOffset ExpiresAt);

/// <summary>Un archivo de la galeria o la biblioteca, como lo ve la IA.</summary>
public sealed record MediaItem(Guid Id, MediaDestino Destino, string Nombre, string Tipo, string? Url, string? MimeType,
    long Bytes, int? Ancho, int? Alto, string? Descripcion);

/// <summary>Resultado de guardar un archivo.</summary>
public sealed record MediaIntakeResult(bool Ok, string? Error, MediaItem? Item = null)
{
    public static MediaIntakeResult Mal(string error) => new(false, error);
}

/// <summary>Un archivo leido de un origen interno (adjunto, mensaje, galeria) para copiarlo.</summary>
public sealed record MediaSource(byte[] Content, string FileName, string? ContentType);

/// <summary>
/// Entrada de imagenes y videos por la IA (ADR-0228). El protocolo MCP no transporta archivos, asi que:
/// (1) <see cref="EmitirEnlaceAsync"/> da un enlace temporal donde la PERSONA sube el archivo (pagina /subir/{token})
/// o un AGENTE con codigo lo envia por HTTP (PUT/POST /api/subir/{token}); (2) <see cref="EstadoAsync"/> dice que se
/// subio con el; (3) <see cref="GuardarAsync"/> guarda en el destino un archivo que ya esta en el sistema o en una URL.
/// Todo pasa por las validaciones de la galeria / la biblioteca (formato real, tamano, dimensiones). Tenant-scoped.
/// </summary>
public interface IMediaIntakeService
{
    public const int MaxArchivosPorEnlace = 10;
    public const int MaxMinutosEnlace = 120;

    Task<UploadTicketIssued?> EmitirEnlaceAsync(MediaDestino destino, Guid platformUserId, Guid? campaignId, string? descripcion,
        int maxArchivos, int minutos, CancellationToken ct = default);

    /// <summary>Descifra y valida (firma + vencimiento) sin tocar la BD. Null con motivo si no sirve.</summary>
    (UploadTicket? Ticket, string? Motivo) LeerEnlace(string? token);

    /// <summary>Estado del enlace. Requiere el tenant del enlace como tenant activo (la pagina lo fija).</summary>
    Task<UploadTicketView> VerEnlaceAsync(string? token, CancellationToken ct = default);

    /// <summary>Sube UN archivo con el enlace. Requiere el tenant del enlace como tenant activo.</summary>
    Task<MediaIntakeResult> SubirConEnlaceAsync(string? token, Stream content, string? fileName, string? contentType,
        CancellationToken ct = default);

    /// <summary>Lo subido con un enlace (por su id), en el tenant activo.</summary>
    Task<IReadOnlyList<MediaItem>> EstadoAsync(Guid ticketId, CancellationToken ct = default);

    /// <summary>Guarda un archivo en el destino (copiar desde otro origen). Ref2 opcional para marcarlo.</summary>
    Task<MediaIntakeResult> GuardarAsync(MediaDestino destino, Stream content, string? fileName, string? contentType,
        string? descripcion, Guid? campaignId, string? fileRef2 = null, CancellationToken ct = default);

    /// <summary>Lee un archivo interno por su ruta (/archivo/{id}, /i/{id}.ext o /uploads/...). Null si no existe.</summary>
    Task<MediaSource?> LeerRutaAsync(string? ruta, CancellationToken ct = default);

    /// <summary>Lee el binario de una imagen de la galeria o un medio de la biblioteca por su id.</summary>
    Task<(MediaSource? Source, string? Error)> LeerMedioAsync(MediaDestino origen, Guid id, CancellationToken ct = default);
}
