using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

public enum PtOrigen
{
    Cliente = 1,
    Firma = 2
}

public enum PtPersona
{
    Juridica = 1,
    Natural = 2
}

/// <summary>Cifras de la hoja de datos consolidada: la unica fuente de la sujecion, la matriz y el informe (RN-PT-80).</summary>
public enum PtCifra
{
    Ingresos = 1,
    Costos = 2,
    Patrimonio = 3,
    EgresosVinculados = 4
}

public enum PtCifraEstado
{
    /// <summary>Lectura con confianza baja: nadie la usa hasta que una persona la valide (RN-PT-45).</summary>
    PorValidar = 1,
    Validada = 2
}

/// <summary>Una cifra del encargo con su fuente.</summary>
public sealed class PtEncargoCifra : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtCifra Clave { get; set; }
    /// <summary>Valor en uso, en pesos. Null: aun no hay uno validado.</summary>
    public decimal? Valor { get; set; }
    public string Fuente { get; set; } = string.Empty;
    /// <summary>Archivo del expediente de donde sale (pt_archivos).</summary>
    public Guid? ArchivoId { get; set; }
    public PtCifraEstado Estado { get; set; } = PtCifraEstado.Validada;
    /// <summary>Confianza de la lectura automatica, 0 a 100. Null: la escribio una persona.</summary>
    public int? Confianza { get; set; }
    /// <summary>Lo que leyo la extraccion y espera validacion.</summary>
    public decimal? ValorLeido { get; set; }
    /// <summary>De donde salio la lectura que espera. Pasa a ser la fuente cuando una persona la valida.</summary>
    public string? FuenteLeida { get; set; }
    public string? ValidadaPor { get; set; }
    public DateTimeOffset? ValidadaEn { get; set; }
}

public enum PtPaqueteEstado
{
    Generado = 1,
    /// <summary>La matriz cambio despues de generarlo (RN-PT-81).</summary>
    Desactualizado = 2
}

/// <summary>Paquete de soporte de la declaracion informativa: foto de la hoja 2 del formato 1125 y su XML. No se edita.</summary>
public sealed class PtPaquete1125 : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    /// <summary>Consecutivo dentro del encargo.</summary>
    public int Numero { get; set; }
    /// <summary>1 inicial, 2 reemplazo.</summary>
    public int Concepto { get; set; } = 1;
    public PtPaqueteEstado Estado { get; set; } = PtPaqueteEstado.Generado;
    /// <summary>Huella de los datos con que se genero: dice si la matriz sigue siendo la misma.</summary>
    public string Huella { get; set; } = string.Empty;

    /// <summary>Casillas 27 a 33 de la hoja principal.</summary>
    public int Registros { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalEgresos { get; set; }
    public decimal TotalOtras { get; set; }
    public decimal TotalInformacion { get; set; }
    public decimal SaldoRecibidos { get; set; }
    public decimal SaldoOtorgados { get; set; }

    /// <summary>Un registro por operacion, casilla por casilla.</summary>
    public string TablaJson { get; set; } = "[]";
    public string NombreXml { get; set; } = string.Empty;
    public Guid? StoredFileId { get; set; }

    public string GeneradoPor { get; set; } = string.Empty;
    public DateTimeOffset GeneradoEn { get; set; }
    public DateTimeOffset? DesactualizadoEn { get; set; }
    public string? MotivoDesactualizado { get; set; }
}
