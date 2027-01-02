using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// PRECIOS DE TRANSFERENCIA, modulo de la firma (ADR-0266): clientes, encargos (un cliente y un ano gravable),
// vinculados, operaciones, obligaciones calculadas, programaciones y bitacora. Todas tenant-scoped.
// =====================================================================================================

/// <summary>Obligacion del regimen. El valor es el orden en que se muestran.</summary>
public enum PtObligacion
{
    /// <summary>Declaracion informativa (Formulario 120).</summary>
    DI = 1,
    /// <summary>Informe local.</summary>
    IL = 2,
    /// <summary>Informe maestro.</summary>
    IM = 3,
    /// <summary>Informe pais por pais: se presenta o solo se notifica.</summary>
    CBC = 4
}

/// <summary>Papel de la entidad frente al informe pais por pais.</summary>
public enum PtRolCbc
{
    /// <summary>Otra entidad del grupo presenta; esta solo notifica quien.</summary>
    Notifica = 1,
    MatrizResidente = 2,
    SustitutaDesignada = 3,
    FallaSistemica = 4
}

public enum PtEncargoEstado
{
    Borrador = 1,
    Activo = 2,
    EnRecoleccion = 3,
    EnValidacion = 4,
    ArranqueAprobado = 5,
    EnElaboracion = 6,
    EnRevisionCalidad = 7,
    EmisionAprobada = 8,
    Entregado = 9,
    Cerrado = 10,
    Archivado = 11,
    Suspendido = 12,
    Cancelado = 13
}

public enum PtObligacionEstado
{
    NoAplica = 1,
    Pendiente = 2,
    Presentada = 3,
    Notificada = 4,
    /// <summary>Se presento de nuevo despues de la primera vez.</summary>
    Corregida = 5
}

/// <summary>Cliente de la firma: extiende al tercero del Directorio con lo propio de PT.</summary>
public sealed class PtCliente : TenantEntity
{
    public Guid TerceroId { get; set; }
    public Tercero? Tercero { get; set; }
    /// <summary>NIT sin puntos ni digito de verificacion (el DV se calcula, RN-PT-30).</summary>
    public string Nit { get; set; } = string.Empty;
    public string? Actividad { get; set; }
    /// <summary>Quien recibira la invitacion al portal del cliente.</summary>
    public string? AdminNombre { get; set; }
    public string? AdminCorreo { get; set; }
}

/// <summary>Encargo: el trabajo de PT de un cliente para un ano gravable.</summary>
public sealed class PtEncargo : TenantEntity, IVersioned
{
    public string Codigo { get; set; } = string.Empty;
    public Guid ClienteId { get; set; }
    public PtCliente? Cliente { get; set; }
    public int AnioGravable { get; set; }
    /// <summary>0 = encargo original. Permite varias correcciones del mismo cliente y ano.</summary>
    public int NumeroCorreccion { get; set; }
    public PtEncargoEstado Estado { get; set; } = PtEncargoEstado.Borrador;

    /// <summary>Cifras en pesos: patrimonio bruto a 31 de diciembre e ingresos brutos del ano.</summary>
    public decimal Patrimonio { get; set; }
    public decimal Ingresos { get; set; }
    public bool GrupoMultinacional { get; set; }
    public PtRolCbc RolCbc { get; set; } = PtRolCbc.Notifica;
    /// <summary>Ingresos consolidados del grupo en el ano anterior al gravable, en pesos.</summary>
    public decimal IngresosConsolidados { get; set; }
    public string? Matriz { get; set; }
    /// <summary>Matriz directa: la que tiene la participacion en el cliente. Puede ser la misma controlante.</summary>
    public string? MatrizDirecta { get; set; }
    /// <summary>Archivo del expediente que soporta las dos matrices (RN-PT-33).</summary>
    public Guid? MatrizSoporteId { get; set; }

    /// <summary>Quien presenta el informe pais por pais por el grupo (casillas 37 a 44 del Formulario 120).</summary>
    public string? CbcEntidad { get; set; }
    public string? CbcPais { get; set; }
    public string? CbcTaxId { get; set; }
    /// <summary>Moneda en que se diligencia el informe pais por pais.</summary>
    public string? CbcMoneda { get; set; }

    /// <summary>Encargo presentado del que sale este, y por que. Null: encargo original.</summary>
    public Guid? OrigenId { get; set; }
    public PtDerivado? Derivado { get; set; }
    /// <summary>La unica obligacion que trabaja un encargo derivado.</summary>
    public PtObligacion? SoloObligacion { get; set; }
    public PtSituacion? Situacion { get; set; }
    /// <summary>Solo requerimientos: cuando lo notifico la DIAN.</summary>
    public DateOnly? Notificado { get; set; }
    /// <summary>Ultimo dia para corregir o para responder. Reemplaza el vencimiento de la obligacion.</summary>
    public DateOnly? Plazo { get; set; }

    /// <summary>Tipos de operacion que se documentan segun el ultimo calculo ("30,42"): permite avisar si cambian.</summary>
    public string TiposDocumentados { get; set; } = string.Empty;
    public DateTimeOffset? CalculadoEn { get; set; }

    /// <summary>Opciones de sujecion con que se activo. En borrador se usan las del ano; null equivale a la opcion inicial.</summary>
    public bool? JncSoloTopeJnc { get; set; }
    public bool? NoReflejadasJncObligan { get; set; }
    /// <summary>Opciones del art. 118-1 con que se activo; null equivale a la opcion inicial.</summary>
    public bool? Cert118Siempre { get; set; }
    public decimal? Relacion118 { get; set; }
    /// <summary>Opcion del pais por pais con que se activo; null equivale a la opcion inicial.</summary>
    public bool? CbcSoloSobreTope { get; set; }
    /// <summary>UVT con que se miden los ingresos consolidados; null equivale a la opcion inicial.</summary>
    public bool? CbcUvtAnterior { get; set; }

    /// <summary>Casilla 87 del formato 1125: reestructuracion empresarial en el ano. Null: sin responder.</summary>
    public bool? Reestructuracion { get; set; }
    /// <summary>Casilla 88: acuerdo de costos compartidos. Null: sin responder.</summary>
    public bool? CostosCompartidos { get; set; }
    public DateTimeOffset? MatrizConfirmadaEn { get; set; }
    public string? MatrizConfirmadaPor { get; set; }

    /// <summary>Version de la biblioteca metodologica con que se activo (RN-PT-04). Null: la inicial.</summary>
    public int? BibliotecaVersion { get; set; }
    /// <summary>Con que texto y datos se verifico el informe local; si cambian, deja de ser Candidato.</summary>
    public string? DocumentoHuella { get; set; }
    public string? DocumentoVerificadoPor { get; set; }
    public DateTimeOffset? DocumentoVerificadoEn { get; set; }
    /// <summary>Lo mismo para el informe maestro.</summary>
    public string? MaestroHuella { get; set; }
    public string? MaestroVerificadoPor { get; set; }
    public DateTimeOffset? MaestroVerificadoEn { get; set; }

    /// <summary>Con que contenido se aprobo la emision (C-EMI). Null: sin aprobar. Si algo cambia, la aprobacion se pierde (RN-PT-105).</summary>
    public string? EmisionHuellaJson { get; set; }
    /// <summary>Que contenido y que ronda de calidad habia cuando el socio devolvio la emision. Null: no esta devuelta.</summary>
    public string? DevueltaHuellaJson { get; set; }
    /// <summary>Por que se abrio la version que se esta preparando. Null en la primera.</summary>
    public string? MotivoVersion { get; set; }
    public DateTimeOffset? CerradoEn { get; set; }
    public string? CerradoPor { get; set; }

    /// <summary>Solo suspendido o cancelado: el estado al que vuelve si se reanuda o se deshace.</summary>
    public PtEncargoEstado? EstadoPrevio { get; set; }
    public DateTimeOffset? LateralEn { get; set; }
    public string? LateralPor { get; set; }
    public string? LateralMotivo { get; set; }

    /// <summary>La DIAN rechazo el XML 1125 publicado y aun no hay uno nuevo. Null: no hay rechazo vigente.</summary>
    public DateTimeOffset? XmlRechazadoEn { get; set; }

    /// <summary>El informe maestro va en ingles. Null: en espanol.</summary>
    public bool? MaestroIngles { get; set; }
    /// <summary>Fecha en que la DIAN pidio la traduccion oficial, y su vencimiento.</summary>
    public DateOnly? TraduccionPedida { get; set; }
    public DateOnly? TraduccionVence { get; set; }

    /// <summary>Hasta cuando puede entregar el cliente su informacion. Se fija al activar.</summary>
    public DateOnly? LimiteInsumos { get; set; }
    public DateTimeOffset? ActivadoEn { get; set; }
    public string? ActivadoPor { get; set; }

    public Guid? GerenteId { get; set; }
    public TenantUser? Gerente { get; set; }
    public Guid? SocioId { get; set; }
    public TenantUser? Socio { get; set; }
    public Guid? DocumentadorId { get; set; }
    public TenantUser? Documentador { get; set; }
    public Guid? CalidadId { get; set; }
    public TenantUser? Calidad { get; set; }

    /// <summary>Concurrencia optimista (ADR-0013): sube con cada cambio del encargo o de su detalle.</summary>
    public long Version { get; set; }

    public ICollection<PtEncargoObligacion> Obligaciones { get; set; } = new List<PtEncargoObligacion>();
    public ICollection<PtEncargoVinculado> Vinculados { get; set; } = new List<PtEncargoVinculado>();
    public ICollection<PtEncargoOperacion> Operaciones { get; set; } = new List<PtEncargoOperacion>();
    public ICollection<PtEncargoProgramacion> Programaciones { get; set; } = new List<PtEncargoProgramacion>();
}

/// <summary>Obligacion del encargo con la regla y la cifra que la activo (RN-PT-16).</summary>
public sealed class PtEncargoObligacion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtObligacion Obligacion { get; set; }
    /// <summary>La exige la ley segun el calculo de sujecion.</summary>
    public bool Exigida { get; set; }
    /// <summary>El cliente la contrato aunque la ley no la exija (RN-PT-17).</summary>
    public bool Contratada { get; set; }
    /// <summary>Solo pais por pais: presenta el informe; si no, notifica.</summary>
    public bool Presenta { get; set; }
    public PtObligacionEstado Estado { get; set; } = PtObligacionEstado.NoAplica;
    public string Regla { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string Cifra { get; set; } = string.Empty;
    public string Fuente { get; set; } = string.Empty;
    public DateOnly? Vence { get; set; }

    /// <summary>Pedido de pasarla a No aplica con soporte (RN-PT-108). Null: nadie lo ha pedido.</summary>
    public string? NaMotivo { get; set; }
    public Guid? NaArchivoId { get; set; }
    public string? NaPedidaPor { get; set; }
    public DateTimeOffset? NaPedidaEn { get; set; }
    /// <summary>Decision del socio del encargo. Con fecha, la obligacion no aplica aunque el calculo la exija.</summary>
    public string? NaAprobadaPor { get; set; }
    public DateTimeOffset? NaAprobadaEn { get; set; }

    public bool Aplica => Exigida || Contratada;
}

/// <summary>Vinculado economico del encargo. Al unir duplicados el registro sobrante se conserva borrado.</summary>
public sealed class PtEncargoVinculado : TenantEntity, ISoftDeletable
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public int Orden { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Pais { get; set; } = string.Empty;
    /// <summary>Tipo de vinculacion del formato 1125 (casilla 60), 1 a 8.</summary>
    public int TipoVinculacion { get; set; }
    public string? TaxId { get; set; }
    public string? Ciudad { get; set; }
    /// <summary>Si se unio a otro por tener el mismo Tax ID, el que quedo.</summary>
    public Guid? UnidoAId { get; set; }

    /// <summary>Por que no tiene identificacion fiscal. Con motivo sale en el 1125 con documento 43 y el numero de la serie 444444001.</summary>
    public string? SinIdMotivo { get; set; }
    public string? SinIdPor { get; set; }
    public DateTimeOffset? SinIdEn { get; set; }
    public int? SinIdNumero { get; set; }

    /// <summary>Tipo de persona. Null: juridica; en el XML sale con su razon social (casilla 59).</summary>
    public PtPersona? Persona { get; set; }
    /// <summary>Casillas 56 a 58, solo persona natural.</summary>
    public string? PrimerApellido { get; set; }
    public string? SegundoApellido { get; set; }
    public string? PrimerNombre { get; set; }
    public string? OtrosNombres { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }

    public ICollection<PtVinculadoDireccion> Direcciones { get; set; } = new List<PtVinculadoDireccion>();
}

/// <summary>Direccion de un vinculado segun otra fuente (contrato, matriz...), RN-PT-32.</summary>
public sealed class PtVinculadoDireccion : TenantEntity
{
    public Guid VinculadoId { get; set; }
    public PtEncargoVinculado? Vinculado { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string Fuente { get; set; } = string.Empty;
}

/// <summary>Fila de la matriz de operaciones: fuente del formato 1125.</summary>
public sealed class PtEncargoOperacion : TenantEntity, ISoftDeletable
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public Guid VinculadoId { get; set; }
    public PtEncargoVinculado? Vinculado { get; set; }
    public int Orden { get; set; }
    /// <summary>Tipo de operacion del formato 1125 (casilla 61), "01" a "63".</summary>
    public string Tipo { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    /// <summary>Solo prestamos (13 y 42): con el se mide el tope (RN-PT-12).</summary>
    public decimal? Principal { get; set; }
    public decimal? Tasa { get; set; }
    public string? Metodo { get; set; }
    public string? Pli { get; set; }
    /// <summary>Casilla 66, solo egresos: se pide como costo o deduccion.</summary>
    public bool? Deducible { get; set; }
    /// <summary>Casilla 68, solo prestamos: saldo del principal a 31 de diciembre.</summary>
    public decimal? Saldo { get; set; }
    /// <summary>Casilla 64, solo tipos 61 a 63: 1 credito, 2 debito.</summary>
    public int? Naturaleza { get; set; }
    /// <summary>De donde salio la fila. Null: anterior a este dato.</summary>
    public PtOrigen? Origen { get; set; }
    /// <summary>Fila del archivo del cliente de donde salio.</summary>
    public int? FilaOrigen { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Cuando se dispara el flujo de una obligacion y quien responde. La fecha sale del vencimiento.</summary>
public sealed class PtEncargoProgramacion : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtObligacion Obligacion { get; set; }
    public int DiasAntes { get; set; }
    public Guid? ResponsableId { get; set; }
    public TenantUser? Responsable { get; set; }
    public bool Activa { get; set; } = true;

    /// <summary>Marca de quien esta creando la tarea: impide que dos procesos disparen lo mismo.</summary>
    public DateTimeOffset? ReservadaEn { get; set; }
    public DateTimeOffset? DisparadaEn { get; set; }
    /// <summary>Solo si salio tarde: la fecha en que le tocaba.</summary>
    public DateOnly? LeTocaba { get; set; }
    public Guid? TaskItemId { get; set; }
    public string? TaskNumber { get; set; }
    /// <summary>Quedo atrasada y el encargo ya paso su primera etapa: una persona decide si la omite o la dispara.</summary>
    public DateTimeOffset? PorRevisarEn { get; set; }
    public DateTimeOffset? OmitidaEn { get; set; }
    public string? OmitidaPor { get; set; }
    public string? MotivoOmision { get; set; }
}

public enum PtAvisoTipo
{
    /// <summary>Dias antes del vencimiento (RN-PT-24).</summary>
    Recordatorio = 1,
    /// <summary>Verificar RUT e IFE del representante, tres dias habiles antes de vencer (RN-PT-23).</summary>
    RutIfe = 2,
    /// <summary>Vencio la fecha limite de insumos del cliente.</summary>
    LimiteInsumos = 3,
    /// <summary>Recordatorio que envia una persona. Los dias son el numero de orden en la fecha.</summary>
    Manual = 4
}

/// <summary>Aviso ya enviado. El indice unico (encargo, tipo, fecha de referencia, dias) impide repetirlo.</summary>
public sealed class PtEncargoAviso : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public PtAvisoTipo Tipo { get; set; }
    /// <summary>Vencimiento o fecha limite a la que se refiere: si cambia, el aviso vuelve a salir.</summary>
    public DateOnly Referencia { get; set; }
    public int Dias { get; set; }
    public DateTimeOffset EnviadoEn { get; set; }
    public Guid? TaskItemId { get; set; }
    public string? TaskNumber { get; set; }
}

/// <summary>Cambio de la fecha limite de insumos. Solo se agrega.</summary>
public sealed class PtEncargoLimite : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public DateOnly? Anterior { get; set; }
    public DateOnly Nueva { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string UserNombre { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
}

/// <summary>
/// Un socio delega por fechas su aprobacion de la emision (C-EMI) en otro socio. Vence sola; no se borra, se revoca.
/// </summary>
public sealed class PtSuplencia : TenantEntity, IVersioned
{
    public Guid DeId { get; set; }
    public TenantUser? De { get; set; }
    public Guid SuplenteId { get; set; }
    public TenantUser? Suplente { get; set; }
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string RegistradaPor { get; set; } = string.Empty;
    public DateTimeOffset RegistradaEn { get; set; }
    public string? RevocadaPor { get; set; }
    public DateTimeOffset? RevocadaEn { get; set; }
    public long Version { get; set; }
}

/// <summary>Concepto de actividad que usa cada obligacion (DI, IL, IM, CBC) y la verificacion de RUT e IFE (RUT).</summary>
public sealed class PtConcepto : TenantEntity
{
    public string Clave { get; set; } = string.Empty;
    public Guid SubcategoriaId { get; set; }
    public ActividadSubcategoria? Subcategoria { get; set; }
}

/// <summary>Cargo del organigrama que atiende los pasos de cada rol de PT.</summary>
public sealed class PtCargo : TenantEntity
{
    public PtRol Rol { get; set; }
    public Guid OrgUnitId { get; set; }
    public OrgUnit? OrgUnit { get; set; }
}

/// <summary>Bitacora del encargo. Solo se agrega: no se edita ni se borra.</summary>
public sealed class PtEncargoBitacora : TenantEntity
{
    public Guid EncargoId { get; set; }
    public PtEncargo? Encargo { get; set; }
    public Guid UserId { get; set; }
    public string UserNombre { get; set; } = string.Empty;
    public PtRol? Rol { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public string Texto { get; set; } = string.Empty;
}
