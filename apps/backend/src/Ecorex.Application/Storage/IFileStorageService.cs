namespace Ecorex.Application.Storage;

/// <summary>Datos de un archivo almacenado (sin el binario). Lo que ven los modulos.</summary>
public sealed record StoredFileDto(
    Guid Id, string Module, string? Ref1, string? Ref2, string FileName,
    string? ContentType, long SizeBytes, DateTimeOffset CreatedAt, string Provider)
{
    /// <summary>URL para descargar/ver el archivo (proxy por el server; contenedor privado).</summary>
    public string Url => $"/archivo/{Id}";
}

/// <summary>Peticion para guardar un binario. El servicio arma la ruta, sube a blob (o disco) y registra.</summary>
public sealed record FileStorageSaveRequest(
    string Module, string? Ref1, string? Ref2, string FileName, string? ContentType, byte[] Content);

/// <summary>Contenido de un archivo para servirlo (descarga).</summary>
public sealed record FileStorageContent(byte[] Content, string ContentType, string FileName);

/// <summary>Peticion para guardar un binario GRANDE por stream (videos): no se carga entero en memoria (ADR-0202).</summary>
public sealed record FileStorageStreamSaveRequest(
    string Module, string? Ref1, string? Ref2, string FileName, string? ContentType, Stream Content);

/// <summary>
/// Archivo abierto para LEER por stream (ADR-0202). El stream es buscable (seek) para servir rangos HTTP (adelantar
/// un video). Quien lo recibe debe disponerlo (Results.File lo hace al terminar la respuesta).
/// </summary>
public sealed record FileStorageStream(Stream Content, string ContentType, string FileName, long? Length);

/// <summary>
/// Gestor UNIFICADO y transversal del almacenamiento de archivos del sistema (Azure Blob con fallback a disco).
/// Todo modulo que suba/lea binarios pasa por aqui: deja una fila en StoredFile (llave = Id) y el binario en
/// el proveedor activo. Multi-tenant por el filtro global (un tenant no lee archivos de otro). La implementacion
/// vive en la capa de presentacion porque usa el SDK de Azure y WebRootPath.
/// </summary>
public interface IFileStorageService
{
    /// <summary>Guarda el binario, registra el StoredFile y devuelve sus metadatos (incluida la llave Id y la Url).</summary>
    Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default);

    /// <summary>Lista los archivos de un modulo, opcionalmente filtrando por Ref1 (p. ej. todos los de un CUFE) y Ref2.</summary>
    Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default);

    /// <summary>Metadatos de un archivo por su llave (o null si no existe / no es del tenant).</summary>
    Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>Contenido de un archivo por su llave, para servirlo (o null si no existe / no es del tenant).</summary>
    Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>
    /// Igual que <see cref="ReadAsync"/> pero SIN depender del tenant en contexto: busca el archivo por su llave
    /// acotado al <paramref name="tenantId"/> dado (IgnoreQueryFilters). Para procesos sin sesion que ya conocen
    /// el tenant del dueño del archivo (ej. render del PDF en loopback anonimo que embebe la firma como data URI).
    /// </summary>
    Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default);

    /// <summary>
    /// Lectura PUBLICA (sin sesion ni tenant) de un archivo, SOLO si pertenece al <paramref name="module"/> dado.
    /// Para recursos hechos para verse fuera de la app (imagenes de la galeria de plantillas que van dentro de
    /// los correos, ADR-0177). Ningun otro modulo se expone por aqui. Null si no existe o es de otro modulo.
    /// </summary>
    Task<FileStorageContent?> ReadPublicAsync(Guid fileId, string module, CancellationToken ct = default)
        => Task.FromResult<FileStorageContent?>(null);

    /// <summary>
    /// Guarda un binario leyendo de un stream, sin cargarlo entero en memoria (videos, ADR-0202). La implementacion
    /// por defecto lo copia a memoria y usa <see cref="SaveAsync"/> (para dobles de prueba).
    /// </summary>
    async Task<StoredFileDto> SaveStreamAsync(FileStorageStreamSaveRequest request, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await request.Content.CopyToAsync(ms, ct);
        return await SaveAsync(new FileStorageSaveRequest(request.Module, request.Ref1, request.Ref2, request.FileName,
            request.ContentType, ms.ToArray()), ct);
    }

    /// <summary>
    /// Abre un archivo del tenant activo para leerlo por stream buscable (rangos HTTP), sin cargarlo en memoria. Null
    /// si no existe o no es del tenant. La implementacion por defecto usa <see cref="ReadAsync"/> (dobles de prueba).
    /// </summary>
    async Task<FileStorageStream?> OpenReadAsync(Guid fileId, CancellationToken ct = default)
    {
        var c = await ReadAsync(fileId, ct);
        return c is null ? null : new FileStorageStream(new MemoryStream(c.Content, writable: false), c.ContentType, c.FileName, c.Content.LongLength);
    }

    /// <summary>
    /// Lectura PUBLICA por stream buscable (rangos HTTP) de un archivo, SOLO si pertenece al <paramref name="module"/>
    /// dado. Para medios que descargan servicios externos sin sesion (videos de marketing que baja Evolution/Meta,
    /// ADR-0217). La implementacion por defecto usa <see cref="ReadPublicAsync"/> (dobles de prueba).
    /// </summary>
    async Task<FileStorageStream?> OpenReadPublicAsync(Guid fileId, string module, CancellationToken ct = default)
    {
        var c = await ReadPublicAsync(fileId, module, ct);
        return c is null ? null : new FileStorageStream(new MemoryStream(c.Content, writable: false), c.ContentType, c.FileName, c.Content.LongLength);
    }

    /// <summary>Elimina el archivo (binario + registro). Devuelve true si existia.</summary>
    Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>Busca un archivo ya registrado por su clave logica (module+ref1+ref2+fileName). Para idempotencia
    /// (no re-subir dos veces el mismo documento). Null si no existe.</summary>
    Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default);

    /// <summary>Devuelve el conjunto de Ref1 (p. ej. CUFEs) que tienen AL MENOS un archivo en el modulo, para el
    /// tenant activo. Para que la UI muestre el acceso a archivos solo en las filas que si tienen documentos.</summary>
    Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default);
}
