using Ecorex.Domain.Common;
using Ecorex.Domain.Enums;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// HISTORICO de gran volumen (ADR-0232, Pronosticos ola 1). Es un DataContainer con Tipo = Historico: se crea y se
// alimenta como cualquier tabla del Contenedor, pero sus registros NO se guardan celda por celda (EAV) sino en
// historico_registros: un registro por venta, con fechas y numeros de verdad. Asi caben millones.
// =====================================================================================================

/// <summary>Configuracion y totales de un Historico (1:1 con su <see cref="DataContainer"/>).</summary>
public sealed class HistoricoContenedor : TenantEntity
{
    public Guid ContainerId { get; set; }
    public DataContainer? Container { get; set; }

    /// <summary>Que columna de la tabla cumple cada papel (JSON papel -> Id de columna). Ver <c>HistoricoPapel</c>.</summary>
    public string ColumnasJson { get; set; } = "{}";

    /// <summary>Cuantos registros caben. Regla de ejemplo (E9): el valor definitivo lo decide el usuario.</summary>
    public long Tope { get; set; }

    /// <summary>Registros guardados; se recalcula al terminar cada carga.</summary>
    public long Registros { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }

    /// <summary>Ultima vez que cambiaron los registros.</summary>
    public DateTimeOffset? CambioAt { get; set; }
    /// <summary>El <see cref="CambioAt"/> hasta el que llegan los resumenes. Si es distinto, hay que rehacerlos.</summary>
    public DateTimeOffset? ResumidoAt { get; set; }
}

/// <summary>Resumen de un dia de todo el Historico. Las semanas salen de aqui. Se rehace entero despues de cada carga.</summary>
public sealed class HistoricoDia : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ContainerId { get; set; }
    public DateOnly Fecha { get; set; }
    public long Registros { get; set; }
    public decimal Cantidad { get; set; }
    /// <summary>Suma de cantidad por precio; los registros sin precio no suman.</summary>
    public decimal Valor { get; set; }
}

/// <summary>Resumen de un mes de un articulo en una bodega.</summary>
public sealed class HistoricoMes : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ContainerId { get; set; }
    public string Articulo { get; set; } = null!;
    /// <summary>Vacia si el registro no la trae.</summary>
    public string Bodega { get; set; } = "";
    /// <summary>Primer dia del mes.</summary>
    public DateOnly Mes { get; set; }
    public long Registros { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Valor { get; set; }
}

/// <summary>Un articulo del Historico con sus totales.</summary>
public sealed class HistoricoArticulo : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ContainerId { get; set; }
    public string Articulo { get; set; } = null!;
    public long Registros { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Valor { get; set; }
    /// <summary>Primer y ultimo mes con registros.</summary>
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
}

/// <summary>Que se decidio sobre un mes en cero.</summary>
public enum HistoricoCeroEstado
{
    PorRevisar = 1,
    /// <summary>De verdad nadie compro: el cero se queda.</summary>
    SinVentas = 2,
    /// <summary>No habia que vender: el mes no cuenta como falta de ventas.</summary>
    Agotado = 3
}

/// <summary>Un mes en cero que no parece normal y lo que una persona dijo de el. La decision sobrevive a las recargas.</summary>
public sealed class HistoricoMesCero : TenantEntity
{
    public Guid ContainerId { get; set; }
    public DataContainer? Container { get; set; }
    public string Articulo { get; set; } = null!;
    public DateOnly Mes { get; set; }
    /// <summary>Con cuanto se rellena si estaba agotado: el promedio del mes anterior y el siguiente.</summary>
    public decimal Sugerido { get; set; }
    public HistoricoCeroEstado Estado { get; set; } = HistoricoCeroEstado.PorRevisar;
    public Guid? DecididoPor { get; set; }
    public DateTimeOffset? DecididoAt { get; set; }
}

/// <summary>
/// Contenedor de existencias y compras en camino (1:1 con un <see cref="DataContainer"/> Normal). Guarda que columna es
/// cada cosa y desde cuantos dias un dato se considera viejo.
/// </summary>
public sealed class ExistenciaContenedor : TenantEntity
{
    public Guid ContainerId { get; set; }
    public DataContainer? Container { get; set; }
    /// <summary>JSON papel -> Id de columna. Ver <c>ExistenciaPapeles</c>.</summary>
    public string ColumnasJson { get; set; } = "{}";
    public int DiasAviso { get; set; }
}

/// <summary>
/// Un registro de un Historico (una venta). No hereda de BaseEntity a proposito: con millones de filas, el Guid y la
/// auditoria por fila cuestan mas que el dato. Se escribe SOLO en bloque (<c>IHistoricoStore</c>). Unico por
/// (contenedor, clave): cargar dos veces lo mismo no duplica.
/// </summary>
public sealed class HistoricoRegistro : ITenantScoped
{
    public long Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ContainerId { get; set; }

    /// <summary>Huella de 16 bytes del identificador (factura y linea). Es lo que evita duplicados.</summary>
    public byte[] Clave { get; set; } = null!;
    /// <summary>El identificador tal como llego, para que una persona lo reconozca.</summary>
    public string Documento { get; set; } = null!;

    public DateOnly Fecha { get; set; }
    public string Articulo { get; set; } = null!;
    public decimal Cantidad { get; set; }
    public string? Bodega { get; set; }
    public decimal? Precio { get; set; }
    public decimal? Costo { get; set; }
    public string? Cliente { get; set; }
    public string? Proveedor { get; set; }
    public int? DiasEntrega { get; set; }

    /// <summary>Campos propios de cada empresa (JSON Id de columna -> texto). Null si no hay.</summary>
    public string? ExtrasJson { get; set; }

    /// <summary>Ultima carga que trajo este registro (para saber, al corregir un periodo, cual ya no viene).</summary>
    public Guid CargaId { get; set; }
}

/// <summary>De donde vino una carga.</summary>
public enum HistoricoCargaOrigen
{
    Archivo = 1,
    /// <summary>Un conector del Contenedor (a mano o por su programacion).</summary>
    Conexion = 2,
    /// <summary>Archivo que reemplaza un rango de fechas.</summary>
    Periodo = 3
}

/// <summary>En que va una carga.</summary>
public enum HistoricoCargaEstado
{
    /// <summary>Leyendo el archivo para contar y revisar; todavia no se guarda nada.</summary>
    Revisando = 1,
    /// <summary>Revisada: espera que una persona la empiece.</summary>
    Revisada = 2,
    EnCola = 3,
    Cargando = 4,
    Lista = 5,
    Fallida = 6,
    Cancelada = 7
}

/// <summary>Una carga de datos a un Historico: su avance por partes y el cuadre final.</summary>
public sealed class HistoricoCarga : TenantEntity
{
    public Guid ContainerId { get; set; }
    public DataContainer? Container { get; set; }

    public HistoricoCargaOrigen Origen { get; set; }
    public HistoricoCargaEstado Estado { get; set; }

    /// <summary>Nombre del archivo o del conector, para mostrar.</summary>
    public string Nombre { get; set; } = null!;
    /// <summary>Archivo temporal en el servidor; se borra al terminar.</summary>
    public string? Ruta { get; set; }
    /// <summary>Servidor donde esta el archivo: solo el lo puede procesar.</summary>
    public string? Equipo { get; set; }
    /// <summary>Como se lee el archivo (JSON <c>HistoricoMapeo</c>).</summary>
    public string? MapeoJson { get; set; }
    /// <summary>Resultado de la revision (JSON <c>HistoricoRevision</c>): por anio y ejemplos de lo rechazado.</summary>
    public string? RevisionJson { get; set; }

    /// <summary>Rango de fechas a corregir (origen Periodo), o recorte "solo desde" de una carga normal.</summary>
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }

    public int PartesTotal { get; set; }
    public int PartesListas { get; set; }

    /// <summary>Registros del archivo. Leidos = Nuevos + Corregidos + Repetidos + Rechazados + Fuera.</summary>
    public long Leidos { get; set; }
    public long Nuevos { get; set; }
    public long Corregidos { get; set; }
    public long Repetidos { get; set; }
    public long Rechazados { get; set; }
    /// <summary>Fuera del rango de fechas pedido.</summary>
    public long Fuera { get; set; }
    /// <summary>Corregir un periodo: estaban guardados y el archivo ya no los trae.</summary>
    public long Eliminados { get; set; }
    /// <summary>De los Corregidos, los que repiten un identificador DENTRO de la misma carga con otros datos: senal de que
    /// el identificador elegido esta incompleto (por ejemplo, solo la factura sin la linea).</summary>
    public long Choques { get; set; }

    public string? Detalle { get; set; }
    /// <summary>Ultima senal de vida: si se queda quieta, el servidor que tenia el archivo ya no existe.</summary>
    public DateTimeOffset? LatidoAt { get; set; }
    public DateTimeOffset? TerminadaAt { get; set; }
}