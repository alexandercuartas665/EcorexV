using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>A impide emitir; B deja el semaforo en amarillo; C y D no lo mueven (RN-PT-92).</summary>
public enum PtSeveridad { A = 1, B = 2, C = 3, D = 4 }

public enum PtHallazgoTipo { CotejoDeclaracion = 1, Rango = 2, Cifra = 3, Residuo = 4, Formato = 5, Insumo = 6 }

public enum PtHallazgoEstado { Abierto = 1, Parcial = 2, Cerrado = 3, Aceptado = 4 }

/// <summary>Hallazgo de la revision de calidad. Nunca se borra: se cierra, se marca parcial o el socio lo acepta con motivo.</summary>
public sealed class PtHallazgo : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    /// <summary>Capa de revision, 1 a 6. Null: lo abrio el sistema y calidad no la ha asignado.</summary>
    public int? Capa { get; set; }
    /// <summary>Consecutivo dentro de la capa: "C3-2".</summary>
    public int? Numero { get; set; }
    public PtSeveridad Severidad { get; set; }
    public PtHallazgoTipo Tipo { get; set; }
    /// <summary>Soporte del expediente (RN-PT-91). Null solo en los que abre el sistema.</summary>
    public Guid? ArchivoId { get; set; }
    public PtArchivo? Archivo { get; set; }
    public string Ubicacion { get; set; } = string.Empty;
    public string Dice { get; set; } = string.Empty;
    public string? Evidencia { get; set; }
    public string? Efecto { get; set; }
    public string? Correccion { get; set; }
    public PtHallazgoEstado Estado { get; set; } = PtHallazgoEstado.Abierto;
    /// <summary>Evidencia del cierre, lo corregido si es parcial, o el motivo con que el socio lo acepta.</summary>
    public string? Resolucion { get; set; }
    /// <summary>Solo parcial: lo que falta.</summary>
    public string? Falta { get; set; }
    public bool DelSistema { get; set; }
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string? ResueltoPor { get; set; }
    public DateTimeOffset? ResueltoEn { get; set; }
}

/// <summary>Ronda de la revision de calidad. Pierde efecto si cambian el documento, la declaracion o un hallazgo.</summary>
public sealed class PtRevisionCalidad : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public int Ronda { get; set; }
    /// <summary>Version publicada para la que se hizo: 1 la primera emision.</summary>
    public int ParaVersion { get; set; }
    public string Huella { get; set; } = string.Empty;
    /// <summary>Estado de cada hallazgo al emitirla: es el control de cierre de la siguiente.</summary>
    public string HallazgosJson { get; set; } = "[]";
    public string Conclusion { get; set; } = string.Empty;
    public Guid InformeId { get; set; }
    public Guid MatrizId { get; set; }
    public Guid PorUserId { get; set; }
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

/// <summary>Version entregada al cliente. No se cambia: una correccion publica otra y esta queda reemplazada (RN-PT-106).</summary>
public sealed class PtPublicacion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public int Numero { get; set; }
    /// <summary>Por que se publico otra. Null en la primera.</summary>
    public string? Motivo { get; set; }
    public string HuellaJson { get; set; } = "{}";
    public string AprobadaPor { get; set; } = string.Empty;
    public DateTimeOffset AprobadaEn { get; set; }
    public Guid PublicadaPorUserId { get; set; }
    public string PublicadaPor { get; set; } = string.Empty;
    public DateTimeOffset PublicadaEn { get; set; }
    public DateTimeOffset? ReemplazadaEn { get; set; }
    /// <summary>Suma de los ajustes a la mediana que concluye el estudio.</summary>
    public decimal Ajuste { get; set; }
    public string? AjusteVistoPor { get; set; }
    public DateTimeOffset? AjusteVistoEn { get; set; }
    public ICollection<PtEntregable> Entregables { get; set; } = new List<PtEntregable>();
}

public enum PtEntregableTipo { InformeWord = 1, InformePdf = 2, Matriz = 3, Paquete1125 = 4, MaestroWord = 5, MaestroPdf = 6, PaisPorPais = 7 }

public sealed class PtEntregable : TenantEntity
{
    public Guid PublicacionId { get; set; }
    public PtPublicacion? Publicacion { get; set; }
    public PtEntregableTipo Tipo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public Guid StoredFileId { get; set; }
}

/// <summary>Enlace de descarga de una persona: vence a los 15 minutos y guarda quien, cuando y desde donde lo uso (RN-PT-97).</summary>
public sealed class PtDescarga : TenantEntity
{
    public Guid EntregableId { get; set; }
    public PtEntregable? Entregable { get; set; }
    public Guid UserId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset VenceEn { get; set; }
    public int Usos { get; set; }
    public DateTimeOffset? UltimoUso { get; set; }
    public string? Ip { get; set; }
}

/// <summary>Respuesta de la DIAN a un envio del XML 1125. La carga el cliente, que es quien lo envia; la firma corrige con ella.</summary>
public sealed class PtRespuestaDian : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    /// <summary>Intento, desde 1.</summary>
    public int Orden { get; set; }
    public int VersionPublicada { get; set; }
    /// <summary>Paquete al que responde: con el se compara la matriz para saber que se corrigio.</summary>
    public Guid PaqueteId { get; set; }
    public string NombreXml { get; set; } = string.Empty;
    public bool Aceptada { get; set; }
    /// <summary>Errores copiados a mano: registro, casilla, texto, lo que decia y como se atendio.</summary>
    public string ErroresJson { get; set; } = "[]";
    public Guid ArchivoId { get; set; }
    public PtArchivo? Archivo { get; set; }
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

/// <summary>Soporte de que el cliente presento o notifico una obligacion. Lo carga el cliente; otro posterior es una correccion.</summary>
public sealed class PtAcuse : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtObligacion Obligacion { get; set; }
    /// <summary>1 el primero de esa obligacion.</summary>
    public int Orden { get; set; }
    /// <summary>Version publicada que presento.</summary>
    public int VersionPublicada { get; set; }
    /// <summary>120, 1729, 5231, CBC o CORREO.</summary>
    public string Formulario { get; set; } = string.Empty;
    public string? Numero { get; set; }
    public DateOnly Presentada { get; set; }
    public bool Extemporanea { get; set; }
    public Guid ArchivoId { get; set; }
    public PtArchivo? Archivo { get; set; }
    /// <summary>Lo cargo la firma en nombre del cliente. Null: lo cargo el cliente.</summary>
    public bool? DeLaFirma { get; set; }
    public Guid PorUserId { get; set; }
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

public enum PtPropuestaEstado { Propuesta = 1, EnAprobacion = 2, Aceptada = 3, Devuelta = 4 }

/// <summary>Mejora continua (RN-PT-94): cambio de protocolo que nace de un hallazgo repetido en varios encargos.</summary>
public sealed class PtPropuestaMejora : TenantEntity
{
    public PtHallazgoTipo Tipo { get; set; }
    /// <summary>Codigo de la seccion de la biblioteca.</summary>
    public string Seccion { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    /// <summary>En cuantos encargos se repetia al proponerla.</summary>
    public int Encargos { get; set; }
    public PtPropuestaEstado Estado { get; set; } = PtPropuestaEstado.Propuesta;
    /// <summary>Version de la biblioteca que la recoge.</summary>
    public int? VersionBiblioteca { get; set; }
    public string PropuestaPor { get; set; } = string.Empty;
    public DateTimeOffset PropuestaEn { get; set; }
}

/// <summary>Enlace personal para decidir la emision. Solo sirve a su destinatario, con su propio ingreso, hasta que vence o decide.</summary>
public sealed class PtEnlaceAprobacion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public Guid ParaTenantUserId { get; set; }
    public string Para { get; set; } = string.Empty;
    public string CreadoPor { get; set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset VenceEn { get; set; }
    public DateTimeOffset? CerradoEn { get; set; }
    /// <summary>Aprobada, Devuelta, Vencido o Reemplazado.</summary>
    public string? Resultado { get; set; }
}
