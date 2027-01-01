using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

public enum PtBibliotecaEstado
{
    EnAprobacion = 1,
    Aprobada = 2,
    Devuelta = 3
}

/// <summary>
/// Version de la biblioteca metodologica: la foto completa de sus secciones. La prepara metodologia y la aprueba el socio; aprobada
/// no se cambia. La version 1 es la inicial del sistema y no tiene fila.
/// </summary>
public sealed class PtBibliotecaVersion : TenantEntity
{
    public int Numero { get; set; }
    public PtBibliotecaEstado Estado { get; set; } = PtBibliotecaEstado.EnAprobacion;
    /// <summary>Que cambia frente a la anterior.</summary>
    public string Cambio { get; set; } = string.Empty;
    public string SeccionesJson { get; set; } = "[]";
    public Guid PreparadaPorUserId { get; set; }
    public string PreparadaPor { get; set; } = string.Empty;
    public DateTimeOffset PreparadaEn { get; set; }
    public string? DecididaPor { get; set; }
    public DateTimeOffset? DecididaEn { get; set; }
    public string? Nota { get; set; }
}

/// <summary>El valor guardado. "Desactualizada" no se guarda: se calcula comparando los datos con que se escribio y los de hoy (RN-PT-81).</summary>
public enum PtSeccionEstado
{
    Pendiente = 1,
    /// <summary>Texto automatico que nadie ha aceptado (RN-PT-84).</summary>
    Borrador = 2,
    EnRevision = 3,
    Aprobada = 4
}

/// <summary>Seccion del informe local de un encargo. Sin fila esta pendiente.</summary>
public sealed class PtDocumentoSeccion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public PtSeccionEstado Estado { get; set; } = PtSeccionEstado.Pendiente;
    public string Texto { get; set; } = string.Empty;
    /// <summary>Los datos del encargo con que se escribio: clave y texto.</summary>
    public string DatosJson { get; set; } = "{}";
    /// <summary>Quien escribio o acepto el texto por ultima vez.</summary>
    public Guid EscritaPorUserId { get; set; }
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset En { get; set; }
    /// <summary>El borrador lo escribio la IA. Solo importa mientras siga en borrador.</summary>
    public bool? DeIa { get; set; }
    /// <summary>Sube con cada texto o decision; es tambien el testigo de concurrencia.</summary>
    public int Numero { get; set; }
}

/// <summary>Cada texto que tuvo una seccion. No se borra ni se cambia.</summary>
public sealed class PtDocumentoTexto : TenantEntity
{
    public Guid SeccionId { get; set; }
    public PtDocumentoSeccion? Seccion { get; set; }
    public int Numero { get; set; }
    public PtSeccionEstado Estado { get; set; }
    public string Texto { get; set; } = string.Empty;
    /// <summary>Que se hizo: redactado, editado, dato validado...</summary>
    public string Accion { get; set; } = string.Empty;
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}
