using Ecorex.Domain.Entities;

namespace Ecorex.Application.Historicos;

public static class HistoricoReglas
{
    /// <summary>Cuantos registros caben en un Historico. REGLA DE EJEMPLO (E9): falta que el usuario fije la definitiva.</summary>
    public const long TopePorDefecto = 12_000_000;
    /// <summary>Lineas por parte. Si una parte falla se repite solo esa.</summary>
    public const int LineasPorParte = 50_000;
}

/// <summary>Lo que paso al guardar una parte. Choques es un subconjunto de Corregidos.</summary>
public sealed record HistoricoParteResultado(int Nuevos, int Corregidos, int Repetidos, int Choques);

public sealed record HistoricoTotales(long Registros, DateOnly? Desde, DateOnly? Hasta);

/// <summary>
/// Acceso en bloque al Historico (ADR-0232). Es el UNICO que escribe en historico_registros; va por proveedor (COPY en
/// PostgreSQL, SqlBulkCopy en SQL Server) porque con millones de filas EF Core no alcanza. Trabaja siempre sobre el tenant
/// activo y cada llamada es una transaccion (o se suma a la que haya): una parte entra completa o no entra.
/// </summary>
public interface IHistoricoStore
{
    /// <param name="marcarTodas">Deja la marca de esta carga tambien en lo que no cambio (lo usa "corregir un periodo").</param>
    Task<HistoricoParteResultado> GuardarAsync(Guid containerId, Guid cargaId, IReadOnlyList<HistoricoFila> filas, bool marcarTodas, CancellationToken ct = default);

    /// <summary>Cuantas de estas filas ya estan guardadas (por su identificador).</summary>
    Task<int> ContarExistentesAsync(Guid containerId, IReadOnlyList<HistoricoFila> filas, CancellationToken ct = default);

    /// <summary>Borra lo guardado entre dos fechas que la carga indicada no trajo.</summary>
    Task<int> BorrarFaltantesAsync(Guid containerId, Guid cargaId, DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    Task<HistoricoTotales> TotalesAsync(Guid containerId, CancellationToken ct = default);

    /// <summary>Rehace los resumenes (por dia, por mes y por articulo) a partir de los registros.</summary>
    Task ResumirAsync(Guid containerId, CancellationToken ct = default);
}
public sealed record HistoricoDto(Guid ContainerId, Guid? ModelId, string Nombre, long Registros, long Tope, DateOnly? Desde, DateOnly? Hasta, string? Programacion, HistoricoCargaDto? CargaActiva,
    bool ResumenListo, int MesesEnCero);

public sealed record HistoricoCargaDto(
    Guid Id, Guid ContainerId, HistoricoCargaOrigen Origen, HistoricoCargaEstado Estado, string Nombre, DateOnly? Desde, DateOnly? Hasta,
    int PartesTotal, int PartesListas, long Leidos, long Nuevos, long Corregidos, long Repetidos, long Rechazados, long Fuera,
    long Eliminados, long Choques, string? Detalle, HistoricoRevision? Revision, DateTimeOffset CreadaAt, DateTimeOffset? TerminadaAt)
{
    public bool Activa => Estado is HistoricoCargaEstado.Revisando or HistoricoCargaEstado.EnCola or HistoricoCargaEstado.Cargando;
}

public sealed record HistoricoRechazo(long Linea, string Motivo);

/// <summary>Lo que se encontro al leer el archivo entero, antes de guardar nada.</summary>
public sealed class HistoricoRevision
{
    /// <summary>Registros buenos dentro del rango pedido.</summary>
    public long Buenos { get; set; }
    public long Rechazados { get; set; }
    public long Fuera { get; set; }
    public SortedDictionary<int, long> PorAnio { get; set; } = [];
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public List<HistoricoRechazo> Ejemplos { get; set; } = [];
    /// <summary>Buenos que ya estaban guardados. Solo se cuenta cuando, sin saberlo, pareceria que no caben.</summary>
    public long YaEstaban { get; set; }
    /// <summary>Al corregir un periodo: cuantos registros hay hoy en esas fechas. Los que el archivo no traiga se borran.</summary>
    public long EnPeriodo { get; set; }
    /// <summary>Lineas que repiten el identificador de otra con datos distintos (se miran las primeras 200.000).</summary>
    public long MismoDocumento { get; set; }

    public long Total => Buenos + Rechazados + Fuera;
    public long Entran(DateOnly? soloDesde) => soloDesde is { } d ? PorAnio.Where(x => x.Key >= d.Year).Sum(x => x.Value) : Buenos - YaEstaban - EnPeriodo;

    /// <summary>El anio mas antiguo desde el que todo cabria; null si ni el mas reciente cabe.</summary>
    public int? AnioQueCabe(long libres)
    {
        int? r = null; long suma = 0;
        foreach (var (anio, n) in PorAnio.Reverse()) { suma += n; if (suma > libres) { break; } r = anio; }
        return r;
    }
}

public sealed record HistoricoResultado(bool Ok, string? Mensaje = null, Guid? Id = null)
{
    public static HistoricoResultado Mal(string mensaje) => new(false, mensaje);
    public static HistoricoResultado Bien(Guid? id = null) => new(true, null, id);
}

public interface IHistoricoService
{
    Task<IReadOnlyList<HistoricoDto>> ListarAsync(CancellationToken ct = default);
    Task<HistoricoDto?> ObtenerAsync(Guid containerId, CancellationToken ct = default);
    Task<IReadOnlyList<HistoricoCargaDto>> CargasAsync(Guid containerId, int cuantas = 10, CancellationToken ct = default);
    Task<HistoricoCargaDto?> CargaAsync(Guid cargaId, CancellationToken ct = default);

    /// <summary>Crea el Contenedor (modelo + tabla) de tipo Historico con las columnas de ventas.</summary>
    Task<HistoricoResultado> CrearAsync(string nombre, Guid actor, CancellationToken ct = default);

    /// <summary>Registra un archivo ya subido y lo manda a revisar. Con rango de fechas = corregir un periodo.</summary>
    Task<HistoricoResultado> IniciarAsync(Guid containerId, string nombreArchivo, string ruta, HistoricoMapeo mapeo, DateOnly? desde, DateOnly? hasta, CancellationToken ct = default);
    /// <summary>Empieza a guardar una carga revisada. <paramref name="soloDesde"/> recorta a los anios mas recientes.</summary>
    Task<HistoricoResultado> ConfirmarAsync(Guid cargaId, DateOnly? soloDesde, CancellationToken ct = default);
    Task<HistoricoResultado> CancelarAsync(Guid cargaId, CancellationToken ct = default);
    /// <summary>Retoma una carga fallida en la parte donde se quedo.</summary>
    Task<HistoricoResultado> ReanudarAsync(Guid cargaId, CancellationToken ct = default);
}

/// <summary>Trabajo en segundo plano de las cargas (lo llama el worker, en el contexto del tenant).</summary>
public interface IHistoricoCargador
{
    /// <summary>Cargas pendientes de este equipo, de todos los tenants.</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid CargaId)>> PendientesAsync(CancellationToken ct = default);
    /// <summary>Retoma lo que este servidor dejo a medias (al arrancar) y cierra lo que quedo huerfano en otro que ya no existe.</summary>
    Task RecuperarAsync(bool arranque, CancellationToken ct = default);
    Task ProcesarAsync(Guid cargaId, CancellationToken ct = default);
}