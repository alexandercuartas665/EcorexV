using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>De donde sale el precio de un bien basico (RN-PT-63).</summary>
public enum PtFuentePrecio
{
    BolsaOIndicePublico = 1,
    AvaluoTecnico = 2,
    PrecioInternoDelGrupo = 3
}

/// <summary>
/// Analisis economico de un tipo de operacion que se documenta. Los prestamos (13 y 42) llevan uno por operacion, sobre la tasa.
/// El rango, el indicador calculado y el ajuste propuesto no se guardan: se calculan con lo que hay aqui y en la hoja de datos.
/// </summary>
public sealed class PtAnalisis : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public string Tipo { get; set; } = string.Empty;
    /// <summary>Prestamo analizado. Sin FK: la fila de la matriz puede quitarse y volver con otra carga.</summary>
    public Guid? OperacionId { get; set; }

    // ---- F-C3: metodo, justificacion y descarte (RN-PT-60 y 61)
    public string? Metodo { get; set; }
    public string? Pli { get; set; }
    /// <summary>Casilla 85: 1 Colombia, 2 exterior.</summary>
    public int Parte { get; set; } = 1;
    public string? CriterioHechos { get; set; }
    public string? CriterioInformacion { get; set; }
    public string? CriterioComparabilidad { get; set; }
    public string? CriterioAjustes { get; set; }
    /// <summary>Metodo descartado y su motivo.</summary>
    public string DescartesJson { get; set; } = "{}";
    public string? MetodoPor { get; set; }
    public DateTimeOffset? MetodoEn { get; set; }
    /// <summary>Segunda opinion de la IA sobre la eleccion (RN-PT-60). Solo consulta: no entra en ningun calculo ni huella.</summary>
    public string? RevisionIa { get; set; }
    /// <summary>La eleccion que reviso: metodo e indicador.</summary>
    public string? RevisionIaSobre { get; set; }
    public string? RevisionIaPor { get; set; }
    public DateTimeOffset? RevisionIaEn { get; set; }

    // ---- Parte analizada. Una cifra vacia toma la de la hoja de datos cuando la parte es la compania y no hay segmentacion.
    public decimal? Ingresos { get; set; }
    public decimal? Costos { get; set; }
    public decimal? CostoVentas { get; set; }
    public decimal? Activos { get; set; }
    public string? FuenteCifras { get; set; }
    /// <summary>Indicador o precio escrito por una persona. Vacio: vale el calculado.</summary>
    public decimal? Indicador { get; set; }
    public string? IndicadorSoporte { get; set; }

    // ---- Ajustes de comparabilidad (casillas 73, 74 y 77)
    public decimal? IndicadorAjustado { get; set; }
    /// <summary>Codigos 0 a 9 de la tabla "Tipo de ajuste", separados por coma.</summary>
    public string? TiposAjuste { get; set; }
    public string? AjustesSoporte { get; set; }
    public string? PlurianualMotivo { get; set; }

    // ---- Segmentacion (RN-PT-71)
    public bool Segmentado { get; set; }
    public Guid? SegCertificacionId { get; set; }
    public Guid? SegEstadosId { get; set; }
    public Guid? SegHojasId { get; set; }

    // ---- Bienes basicos (RN-PT-62 a 64)
    public bool BienBasico { get; set; }
    public string? PoliticaPrecio { get; set; }
    public string? FormulaPrecio { get; set; }
    public DateOnly? FechaFijacion { get; set; }
    public PtFuentePrecio? FuentePrecio { get; set; }
    public string? MotivoSinPc { get; set; }

    // ---- Prestamo: factores del art. 260-4 num. 1 lit. a que no estan en la matriz
    public int? PlazoMeses { get; set; }
    public string? Garantia { get; set; }
    public string? Calificacion { get; set; }
    public string? Solvencia { get; set; }

    // ---- Decision de una persona: el ajuste (casilla 86) o, en un prestamo, el resultado
    public decimal? AjusteMonto { get; set; }
    public string? ConfirmadoSoporte { get; set; }
    /// <summary>Con que cifras se confirmo: si cambian, la confirmacion deja de valer.</summary>
    public string? ConfirmadoHuella { get; set; }
    public string? ConfirmadoPor { get; set; }
    public DateTimeOffset? ConfirmadoEn { get; set; }

    public ICollection<PtComparable> Comparables { get; set; } = new List<PtComparable>();
}

public enum PtComparableEstado
{
    Aceptado = 1,
    Rechazado = 2
}

/// <summary>Comparable de un analisis. No se borra: se rechaza con motivo y se puede restaurar (RN-PT-109).</summary>
public sealed class PtComparable : TenantEntity
{
    public Guid AnalisisId { get; set; }
    public PtAnalisis? Analisis { get; set; }
    public int Orden { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Indicador en %, precio o tasa; con varios anos, su promedio.</summary>
    public decimal Valor { get; set; }
    /// <summary>"2023=4.1;2024=4.3". Vacio: un solo valor.</summary>
    public string? Anios { get; set; }
    public string? Fuente { get; set; }
    public DateOnly? FechaConsulta { get; set; }
    public PtComparableEstado Estado { get; set; } = PtComparableEstado.Aceptado;
    /// <summary>Archivo del expediente de donde se cargo.</summary>
    public Guid? ArchivoId { get; set; }
    public ICollection<PtComparableCambio> Cambios { get; set; } = new List<PtComparableCambio>();
}

/// <summary>Historial de un comparable: no se edita.</summary>
public sealed class PtComparableCambio : TenantEntity
{
    public Guid ComparableId { get; set; }
    public PtComparable? Comparable { get; set; }
    public PtComparableEstado Estado { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

public enum PtConsultaEstado
{
    Pedida = 1,
    Aprobada = 2,
    Rechazada = 3
}

/// <summary>C-EXT: autorizacion para consultar una fuente externa.</summary>
public sealed class PtConsultaExterna : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public int Numero { get; set; }
    public string Fuente { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public PtConsultaEstado Estado { get; set; } = PtConsultaEstado.Pedida;
    public Guid PedidaPorUserId { get; set; }
    public string PedidaPor { get; set; } = string.Empty;
    public DateTimeOffset PedidaEn { get; set; }
    public string? DecididaPor { get; set; }
    public DateTimeOffset? DecididaEn { get; set; }
    public string? MotivoDecision { get; set; }
}

/// <summary>Soporte de los egresos con un vinculado en jurisdiccion no cooperante (RN-PT-74).</summary>
public sealed class PtSoporteJnc : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    /// <summary>Sin FK: unir o quitar vinculados no depende de este soporte.</summary>
    public Guid VinculadoId { get; set; }
    public string? Funciones { get; set; }
    public string? Activos { get; set; }
    public string? Riesgos { get; set; }
    public string? Costos { get; set; }
    public Guid? ArchivoId { get; set; }
}
