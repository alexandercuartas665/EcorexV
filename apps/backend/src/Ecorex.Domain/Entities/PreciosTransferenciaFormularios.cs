using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Precios de Transferencia, captura del cliente (ADR-0269): accesos, formularios F1 a F6 y MAT con sus
// versiones, observaciones por campo, brechas y archivos, y las compuertas del encargo.
// =====================================================================================================

/// <summary>Formularios de captura. El valor es el orden en que se muestran.</summary>
public enum PtForm
{
    F1 = 1,
    F2 = 2,
    F3 = 3,
    F4 = 4,
    F5 = 5,
    F6 = 6,
    /// <summary>Matriz de operaciones.</summary>
    MAT = 7
}

public enum PtFormEstado
{
    Pendiente = 1,
    EnDiligenciamiento = 2,
    Enviado = 3,
    Devuelto = 4,
    Aceptado = 5,
    NoAplica = 6
}

public enum PtAccesoRol
{
    Administrador = 1,
    Colaborador = 2,
    Lector = 3,
    /// <summary>Invitado de fuera de la empresa: siempre con vencimiento.</summary>
    Externo = 4
}

/// <summary>Persona del cliente que entra al portal. Solo ve los encargos de ese cliente.</summary>
public sealed class PtAcceso : TenantEntity
{
    public Guid ClienteId { get; set; }
    public PtCliente? Cliente { get; set; }
    public Guid TenantUserId { get; set; }
    public TenantUser? TenantUser { get; set; }
    public PtAccesoRol Rol { get; set; }
    public bool Activo { get; set; } = true;
    public DateOnly? VenceEl { get; set; }
    public ICollection<PtAccesoFormulario> Formularios { get; set; } = new List<PtAccesoFormulario>();
}

/// <summary>Formulario de un encargo asignado a un colaborador o a un externo. El administrador los tiene todos.</summary>
public sealed class PtAccesoFormulario : TenantEntity
{
    public Guid AccesoId { get; set; }
    public PtAcceso? Acceso { get; set; }
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtForm Formulario { get; set; }
}

/// <summary>
/// Persona que el administrador del cliente invito y que aun no tiene cuenta. Al completar su ingreso se convierte en un
/// <see cref="PtAcceso"/> con lo que dice aqui; mientras tanto no da acceso a nada.
/// </summary>
public sealed class PtInvitacion : TenantEntity
{
    public Guid ClienteId { get; set; }
    public PtCliente? Cliente { get; set; }
    /// <summary>El acceso es a un solo encargo.</summary>
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>En minusculas.</summary>
    public string Correo { get; set; } = string.Empty;
    public PtAccesoRol Rol { get; set; }
    /// <summary>Claves de <see cref="PtForm"/> separadas por coma.</summary>
    public string Formularios { get; set; } = string.Empty;
    public DateOnly? VenceEl { get; set; }
    public Guid InvitadaPorTenantUserId { get; set; }
    public string InvitadaPor { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    /// <summary>Cuando el administrador del cliente la anulo; null si sigue en pie. Una anulada no se convierte en acceso.</summary>
    public DateTimeOffset? AnuladaEn { get; set; }
    /// <summary>El acceso que resulto; null mientras no entre.</summary>
    public Guid? AccesoId { get; set; }
}

public enum PtCorreoEstado
{
    Pendiente = 1,
    /// <summary>Un proceso lo tomo. Si se corto, no se reintenta: mejor un correo perdido que uno repetido.</summary>
    Enviando = 2,
    Enviado = 3,
    Fallido = 4
}

/// <summary>Correo para una persona del cliente. Se escribe con el cambio que lo causa y sale despues (RN-PT-96: sin cifras ni vinculados).</summary>
public sealed class PtCorreo : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public Guid TenantUserId { get; set; }
    public string Para { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    /// <summary>Ruta del portal que abre el enlace.</summary>
    public string Ruta { get; set; } = string.Empty;
    public PtCorreoEstado Estado { get; set; } = PtCorreoEstado.Pendiente;
    public DateTimeOffset Fecha { get; set; }
    public DateTimeOffset? EnviadoEn { get; set; }
    public string? Error { get; set; }
}

/// <summary>Un formulario de un encargo con sus respuestas.</summary>
public sealed class PtFormulario : TenantEntity, IVersioned
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtForm Clave { get; set; }
    public PtFormEstado Estado { get; set; } = PtFormEstado.Pendiente;

    public string? MotivoNoAplica { get; set; }
    /// <summary>La firma decidio si aplica: el sistema ya no lo cambia solo.</summary>
    public bool AplicaManual { get; set; }

    /// <summary>Respuestas por codigo de campo. Un adjunto guarda el Id de su <see cref="PtArchivo"/>.</summary>
    public string DatosJson { get; set; } = "{}";
    public DateTimeOffset? GuardadoEn { get; set; }

    public DateTimeOffset? EnviadoEn { get; set; }
    /// <summary>Quien declaro la veracidad al enviar.</summary>
    public string? EnviadoPor { get; set; }
    public DateTimeOffset? AceptadoEn { get; set; }
    public string? AceptadoPor { get; set; }

    /// <summary>Desde cuando corre el plazo de correccion: ultima devolucion o reactivacion.</summary>
    public DateOnly? CorreccionDesde { get; set; }
    public string? UltimaDevolucion { get; set; }
    /// <summary>Codigos de campo que el cliente puede cambiar tras una devolucion, separados por coma; null = todos.</summary>
    public string? CamposAbiertos { get; set; }
    /// <summary>Codigos de campo que cambiaron en el ultimo reenvio; vacio = ninguno, null = no hubo devolucion.</summary>
    public string? CamposCambiados { get; set; }

    /// <summary>El administrador del cliente pidio reabrir el formulario aceptado (RN-PT-104). Se limpia al reabrirlo.</summary>
    public DateTimeOffset? PedidoEn { get; set; }
    public string? PedidoPor { get; set; }
    public string? PedidoMotivo { get; set; }
    /// <summary>Por que el gerente no lo reabrio; null = sin responder.</summary>
    public string? PedidoRespuesta { get; set; }

    /// <summary>Token de concurrencia.</summary>
    public long Version { get; set; }
}

public enum PtVersionMotivo
{
    Enviada = 1,
    /// <summary>La version aceptada, antes de reabrir el formulario.</summary>
    Reabierta = 2
}

/// <summary>Copia de las respuestas en un momento que importa. No se modifica.</summary>
public sealed class PtFormularioVersion : TenantEntity
{
    public Guid FormularioId { get; set; }
    public PtFormulario? Formulario { get; set; }
    public int Numero { get; set; }
    public PtVersionMotivo Motivo { get; set; }
    public string DatosJson { get; set; } = "{}";
    /// <summary>Brechas de ese momento: campo y motivo.</summary>
    public string BrechasJson { get; set; } = "{}";
    public string? Nota { get; set; }
    public string UserNombre { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

public enum PtObservacionEstado
{
    Abierta = 1,
    Respondida = 2,
    Cerrada = 3
}

/// <summary>Observacion de la firma sobre un campo.</summary>
public sealed class PtFormularioObservacion : TenantEntity
{
    public Guid FormularioId { get; set; }
    public PtFormulario? Formulario { get; set; }
    public string Campo { get; set; } = string.Empty;
    public PtObservacionEstado Estado { get; set; } = PtObservacionEstado.Abierta;
    public string Texto { get; set; } = string.Empty;
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    /// <summary>SHA-256 del valor observado: dice si el dato cambio con la respuesta.</summary>
    public string HuellaValor { get; set; } = string.Empty;
    public string? Respuesta { get; set; }
    public string? RespondidaPor { get; set; }
    public DateTimeOffset? RespondidaEn { get; set; }
    public bool SinCambio { get; set; }
    public string? CerradaPor { get; set; }
    public DateTimeOffset? CerradaEn { get; set; }
}

public enum PtBrechaEstado
{
    Propuesta = 1,
    Admitida = 2,
    Rechazada = 3
}

/// <summary>Documento que el cliente declara que no existe. La firma decide si lo admite.</summary>
public sealed class PtBrecha : TenantEntity, ISoftDeletable
{
    public Guid FormularioId { get; set; }
    public PtFormulario? Formulario { get; set; }
    public string Campo { get; set; } = string.Empty;
    public PtBrechaEstado Estado { get; set; } = PtBrechaEstado.Propuesta;
    public string Motivo { get; set; } = string.Empty;
    public string Por { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string? DecididaPor { get; set; }
    public DateTimeOffset? DecididaEn { get; set; }
    public string? MotivoDecision { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Archivo del expediente (RN-PT-42): cada carga es una version nueva con su huella; nunca se sobrescribe.</summary>
public sealed class PtArchivo : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    /// <summary>Consecutivo en el encargo: RI-01, RI-02...</summary>
    public int Numero { get; set; }
    public int VersionArchivo { get; set; } = 1;
    public PtForm? Formulario { get; set; }
    public string? Campo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    /// <summary>Archivo en el almacenamiento comun. Sin FK, como la tarea en las programaciones.</summary>
    public Guid StoredFileId { get; set; }
    public string PorNombre { get; set; } = string.Empty;
    public Guid PorUserId { get; set; }
    public bool DelCliente { get; set; }
    public DateTimeOffset Fecha { get; set; }
    /// <summary>Hallazgos de la revision del Excel (RN-PT-44), uno por linea. Puede nombrar a otro cliente: solo lo ve la firma.</summary>
    public string? Alertas { get; set; }
    /// <summary>El mismo aviso sin nombres, para el cliente.</summary>
    public string? AvisoCliente { get; set; }
    /// <summary>Copia que quedo en el otro encargo al moverlo. Este registro se conserva.</summary>
    public Guid? MovidoAArchivoId { get; set; }
    public Guid? MovidoDeArchivoId { get; set; }
}

public enum PtCompuerta
{
    /// <summary>Insumos del cliente completos y aceptados.</summary>
    ARR = 1,
    /// <summary>Insumos del grupo para el informe maestro.</summary>
    AM = 2,
    /// <summary>Consultas a fuentes externas.</summary>
    EXT = 3,
    /// <summary>Emision.</summary>
    EMI = 4
}

public enum PtCompuertaAccion
{
    Aprobada = 1,
    Revertida = 2,
    /// <summary>Cambio un insumo despues de aprobada.</summary>
    RequiereReaprobacion = 3,
    Rechazada = 4
}

/// <summary>Decision sobre una compuerta. El estado es el del ultimo evento; ninguno se borra.</summary>
public sealed class PtCompuertaEvento : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtCompuerta Compuerta { get; set; }
    public int Orden { get; set; }
    public PtCompuertaAccion Accion { get; set; }
    public string? Nota { get; set; }
    public Guid UserId { get; set; }
    public string UserNombre { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}
