using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>En que va una carga masiva de contactos (ADR-0247).</summary>
public enum ContactBulkEstado
{
    /// <summary>Enlace emitido; todavia no llega el archivo.</summary>
    EsperandoArchivo = 1,
    /// <summary>Leyendo el archivo y simulando.</summary>
    Revisando = 2,
    /// <summary>Simulada: no se ha guardado nada, espera confirmacion.</summary>
    Revisada = 3,
    Guardando = 4,
    Terminada = 5,
    Fallida = 6,
    Deshaciendo = 7,
    Deshecha = 8,
    /// <summary>Nunca se confirmo: se borro su contenido.</summary>
    Vencida = 9
}

/// <summary>Lo que pasa (o paso) con una fila del archivo.</summary>
public enum ContactBulkAccion
{
    Crear = 1,
    Actualizar = 2,
    SinCambios = 3,
    /// <summary>El mismo contacto ya venia en otra fila del archivo.</summary>
    Repetida = 4,
    /// <summary>No es seguro de quien es (varios posibles o datos que se contradicen): no se guarda.</summary>
    Revisar = 5,
    Error = 6,
    /// <summary>La carga se pidio solo para crear (y ya existe) o solo para actualizar (y no existe).</summary>
    Omitida = 7
}

/// <summary>
/// Carga masiva de contactos del Directorio (ADR-0247): un archivo con muchas filas que crea y actualiza terceros. Se
/// simula, se confirma, se guarda por partes en segundo plano y se puede deshacer. El archivo NO se conserva: sus filas
/// viven en <see cref="ContactBulkImportRow"/> y se borran solas cuando la carga envejece. TENANT-SCOPED.
/// </summary>
public sealed class ContactBulkImport : TenantEntity
{
    public ContactBulkEstado Estado { get; set; } = ContactBulkEstado.EsperandoArchivo;

    /// <summary>True = un dato del archivo reemplaza al que ya existe; false = solo llena lo que esta en blanco.</summary>
    public bool Reemplazar { get; set; }
    public bool PermiteCrear { get; set; } = true;
    public bool PermiteActualizar { get; set; } = true;

    /// <summary>Encabezado del archivo -> campo, pedido al preparar (JSON).</summary>
    public string? ColumnasJson { get; set; }
    /// <summary>Valores para las filas que no traen ese dato (JSON campo -> valor).</summary>
    public string? FijosJson { get; set; }

    public string? Archivo { get; set; }
    public int Total { get; set; }
    /// <summary>Filas ya guardadas (o deshechas) en la etapa actual.</summary>
    public int Procesadas { get; set; }
    /// <summary>Columnas leidas, cuentas de la simulacion y del resultado (JSON <c>ContactBulkResumen</c>).</summary>
    public string? ResumenJson { get; set; }
    public string? Detalle { get; set; }

    /// <summary>Usuario que la pidio: sus permisos son los que valen.</summary>
    public Guid PlatformUserId { get; set; }
    public DateTimeOffset? SubidaAt { get; set; }
    public DateTimeOffset? ConfirmadaAt { get; set; }
    public DateTimeOffset? TerminadaAt { get; set; }

    /// <summary>Quien la esta trabajando la tiene apartada hasta esta hora; si se cae, otro la retoma.</summary>
    public DateTimeOffset? ApartadaHasta { get; set; }
    public int Intentos { get; set; }
    /// <summary>Se borro el detalle por fila (por antiguedad): ya no se puede deshacer.</summary>
    public bool SinDetalle { get; set; }
}

/// <summary>Una fila del archivo de una <see cref="ContactBulkImport"/>.</summary>
public sealed class ContactBulkImportRow : TenantEntity
{
    public Guid CargaId { get; set; }
    public ContactBulkImport? Carga { get; set; }

    /// <summary>Numero de fila en el archivo del usuario.</summary>
    public int Fila { get; set; }
    /// <summary>Datos de la fila: campo -> texto (JSON).</summary>
    public string DatosJson { get; set; } = "{}";
    public string? Nombre { get; set; }
    public ContactBulkAccion Accion { get; set; }
    /// <summary>Contacto creado o actualizado (sin FK: solo es rastro).</summary>
    public Guid? TerceroId { get; set; }
    /// <summary>Motivo de un error o de una revision.</summary>
    public string? Mensaje { get; set; }
    /// <summary>Se guarda, pero conviene mirarlo.</summary>
    public string? Aviso { get; set; }
    /// <summary>Campos que cambiaron: valor anterior (JSON campo -> valor). Con esto se deshace.</summary>
    public string? AntesJson { get; set; }
    public string? DespuesJson { get; set; }
    public bool Aplicada { get; set; }
    public bool Deshecha { get; set; }
}
