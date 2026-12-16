using Ecorex.Domain.Entities;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Contenido del enlace de una carga masiva (ADR-0247). Vale para UNA carga de UNA empresa.</summary>
/// <param name="SubeHasta">Hasta cuando recibe el archivo; consultar el resultado vale un dia mas.</param>
public sealed record ContactBulkTicket(Guid CargaId, Guid TenantId, Guid PlatformUserId, DateTimeOffset SubeHasta)
{
    public DateTimeOffset LeeHasta => SubeHasta.AddHours(24);
}

/// <summary>Cifra y descifra el enlace, con proposito propio: no sirve para ningun otro token del sistema.</summary>
public interface IContactBulkTicketProtector
{
    string Protect(ContactBulkTicket ticket);
    ContactBulkTicket? Unprotect(string token);
}

/// <summary>Lo que se pide al preparar una carga.</summary>
/// <param name="Columnas">Encabezado del archivo -> campo, para lo que no se reconoce solo. "ignorar" la salta.</param>
/// <param name="Fijos">Campo -> valor para las filas que no lo traen.</param>
public sealed record ContactBulkPedido(bool Reemplazar = false, bool Crear = true, bool Actualizar = true,
    IReadOnlyDictionary<string, string>? Columnas = null, IReadOnlyDictionary<string, string>? Fijos = null, int Minutos = 60);

public sealed record ContactBulkEmitida(Guid Id, string Url, string ApiUrl, DateTimeOffset VenceUtc, IReadOnlyList<string> Campos);

/// <summary>Cuentas de una carga. Las de "guardado" y "deshecho" solo existen despues de esas etapas.</summary>
public sealed class ContactBulkResumen
{
    public Dictionary<string, string> Columnas { get; set; } = new();
    public List<ContactBulkIgnorada> Ignoradas { get; set; } = [];
    public Dictionary<string, int> Filas { get; set; } = new();
    public int ConAviso { get; set; }
    /// <summary>Datos del archivo que no entran porque el contacto ya tiene otro valor.</summary>
    public int Conservados { get; set; }
    public int NuevasEmpresas { get; set; }
    public int NuevasPersonas { get; set; }
    /// <summary>Filtros de contactos con el motor de acciones encendido: un contacto nuevo que los cumpla puede recibir mensajes.</summary>
    public List<string> MotoresEncendidos { get; set; } = [];
    public Dictionary<string, int>? Guardado { get; set; }
    public Dictionary<string, int>? Deshecho { get; set; }
}

/// <param name="Huella">Identifica la simulacion vigente; cambia con cada archivo. Solo mientras espera confirmacion.</param>
public sealed record ContactBulkVista(Guid Id, ContactBulkEstado Estado, bool Reemplazar, bool Crear, bool Actualizar, string? Archivo,
    int Total, int Procesadas, ContactBulkResumen Resumen, string? Detalle, DateTimeOffset CreadaAt, DateTimeOffset? TerminadaAt, bool SePuedeDeshacer,
    string? Huella);

public sealed record ContactBulkFilaVista(int Fila, ContactBulkAccion Accion, string? Nombre, Guid? ContactoId, string? Mensaje, string? Aviso,
    IReadOnlyDictionary<string, string?> Antes, IReadOnlyDictionary<string, string?> Despues);

/// <summary>
/// Carga masiva de contactos del Directorio (ADR-0247). Preparar emite un enlace; el archivo entra por el, se simula y queda
/// esperando confirmacion. Guardar y deshacer corren en segundo plano por partes y se retoman si el servidor se cae.
/// Los permisos los revisa quien llama.
/// </summary>
public interface IContactBulkImportService
{
    Task<(ContactBulkEmitida? Emitida, string? Error)> PrepararAsync(ContactBulkPedido pedido, Guid platformUserId, CancellationToken ct = default);

    /// <summary>Unica lectura sin empresa: descifra el enlace. Con <paramref name="paraSubir"/> exige que aun reciba archivos.</summary>
    (ContactBulkTicket? Ticket, string? Motivo) LeerEnlace(string? token, bool paraSubir);

    /// <summary>Lee el archivo y simula. Se puede repetir (corregir y volver a subir) mientras no se haya confirmado.</summary>
    Task<(ContactBulkVista? Vista, string? Error)> SubirAsync(ContactBulkTicket ticket, Stream contenido, string? nombre, CancellationToken ct = default);

    Task<ContactBulkVista?> VerAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ContactBulkVista>> UltimasAsync(int cuantas, CancellationToken ct = default);

    /// <summary>Filas de la carga. Sin acciones = todas; <paramref name="conAviso"/> = solo las que traen aviso.</summary>
    Task<(int Total, IReadOnlyList<ContactBulkFilaVista> Filas)> FilasAsync(Guid id, IReadOnlyCollection<ContactBulkAccion>? acciones,
        bool conAviso, int desde, int cuantas, CancellationToken ct = default);

    /// <summary>CSV con las filas que no se guardan y su motivo, listo para corregir y volver a subir.</summary>
    Task<byte[]?> ReporteAsync(Guid id, CancellationToken ct = default);

    /// <summary>Enlace de descarga del reporte (un dia). Null si no hay direccion publica.</summary>
    string? EnlaceReporte(Guid id, Guid platformUserId);

    /// <summary>Guarda SOLO la simulacion de esa huella: si mientras tanto subieron otro archivo, no se confirma.</summary>
    Task<string?> ConfirmarAsync(Guid id, string huella, CancellationToken ct = default);
    Task<string?> DeshacerAsync(Guid id, CancellationToken ct = default);

    /// <summary>Cargas por guardar o deshacer, de todas las empresas (para el trabajo en segundo plano).</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid CargaId, Guid UserId)>> PendientesAsync(CancellationToken ct = default);
    Task ProcesarAsync(Guid id, CancellationToken ct = default);

    /// <summary>Borra el contenido de las cargas sin confirmar de mas de 7 dias y el detalle de las de mas de 30.</summary>
    Task LimpiarAsync(CancellationToken ct = default);
}
