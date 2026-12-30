using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Precios de Transferencia, grupo y despues de presentar (ADR-0269): informe pais por pais, encargos de
// correccion y de atencion de un requerimiento.
// =====================================================================================================

/// <summary>Por que se abrio un encargo a partir de otro ya presentado.</summary>
public enum PtDerivado
{
    /// <summary>Corrige una obligacion presentada (RN-PT-107).</summary>
    Correccion = 1,
    /// <summary>Atiende un requerimiento de la DIAN.</summary>
    Requerimiento = 2
}

/// <summary>Momento en que se corrige: decide la tarifa de la sancion.</summary>
public enum PtSituacion
{
    Voluntaria = 1,
    /// <summary>Despues de un requerimiento o de un pliego de cargos.</summary>
    TrasRequerimiento = 2,
    /// <summary>Despues de la liquidacion oficial o de la resolucion sancion: ya no se corrige.</summary>
    TrasLiquidacion = 3
}

/// <summary>Fila de la tabla 1 del informe pais por pais: una jurisdiccion, en la moneda del informe.</summary>
public sealed class PtCbcJurisdiccion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public string Pais { get; set; } = string.Empty;
    /// <summary>Null: sin diligenciar. Cero es un dato valido.</summary>
    public decimal? IngresosNoVinculados { get; set; }
    public decimal? IngresosVinculados { get; set; }
    public decimal? UtilidadAntesImpuestos { get; set; }
    public decimal? ImpuestoPagado { get; set; }
    public decimal? ImpuestoCausado { get; set; }
    public decimal? Capital { get; set; }
    public decimal? UtilidadesAcumuladas { get; set; }
    public int? Empleados { get; set; }
    public decimal? ActivosTangibles { get; set; }
}

/// <summary>Entidad del grupo en una jurisdiccion: tabla 2 del informe pais por pais.</summary>
public sealed class PtCbcEntidad : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public string Pais { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? TaxId { get; set; }
    /// <summary>Codigos de actividad separados por coma.</summary>
    public string Actividades { get; set; } = string.Empty;
}
