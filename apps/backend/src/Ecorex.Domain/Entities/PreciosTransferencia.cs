using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Modulo de PRECIOS DE TRANSFERENCIA (ADR-0264, ola 0): parametros del regimen por ano gravable, con su fuente,
// aprobacion con segregacion y reapertura. Todas tenant-scoped (TenantId + filtro global), migracion dual.
// Ninguna cifra legal vive en el codigo de calculo: se lee de aqui (reglas RN-PT-01, 02 y 111).
// =====================================================================================================

/// <summary>Rol de una persona dentro de la firma de PT. No reemplaza los permisos por modulo: los complementa.</summary>
public enum PtRol
{
    /// <summary>T-MET: propone los parametros del ano y mantiene la metodologia.</summary>
    Metodologia = 1,
    /// <summary>T-GER: gerente del encargo.</summary>
    Gerente = 2,
    /// <summary>T-SOC: socio; aprueba parametros y emision.</summary>
    Socio = 3,
    /// <summary>T-DOC: documentador.</summary>
    Documentador = 4,
    /// <summary>T-QA: calidad.</summary>
    Calidad = 5
}

/// <summary>Estado de los parametros de un ano gravable. Solo un ano Aprobado permite calcular obligaciones.</summary>
public enum PtParametroEstado
{
    Borrador = 1,
    Aprobado = 2
}

/// <summary>Bloque de parametros que comparte fuente normativa y fecha de consulta (RN-PT-02).</summary>
public enum PtBloque
{
    Uvt = 1,
    Topes = 2,
    Plazos = 3,
    Jnc = 4,
    Formato1125 = 5,
    Festivos = 6,
    Tarifas = 7
}

/// <summary>Estado de una reapertura (RN-PT-111).</summary>
public enum PtReaperturaEstado
{
    Solicitada = 1,
    Abierta = 2,
    Cerrada = 3
}

/// <summary>Persona de la firma con su rol de PT. Una persona tiene un solo rol por empresa.</summary>
public sealed class PtMiembro : TenantEntity
{
    public Guid TenantUserId { get; set; }
    public TenantUser? TenantUser { get; set; }
    public PtRol Rol { get; set; }
}

/// <summary>Parametros del regimen para UN ano gravable. Un ano aprobado no se edita: se reabre.</summary>
public sealed class PtParametroAnio : TenantEntity, IVersioned
{
    public int AnioGravable { get; set; }
    public PtParametroEstado Estado { get; set; } = PtParametroEstado.Borrador;

    public decimal Uvt { get; set; }
    /// <summary>UVT con la que se liquidan las sanciones (puede ser la de otro ano).</summary>
    public decimal UvtSancion { get; set; }

    /// <summary>Topes en UVT.</summary>
    public decimal TopePatrimonio { get; set; }
    public decimal TopeIngresos { get; set; }
    public decimal TopeTipoOperacion { get; set; }
    public decimal TopeJnc { get; set; }
    /// <summary>Umbral del informe pais por pais, en UVT de ingresos consolidados.</summary>
    public decimal TopeCbc { get; set; }
    public decimal SancionMinima { get; set; }

    /// <summary>Dia habil en que vence el digito 1 (los demas digitos siguen en orden; el 0 es el ultimo).</summary>
    public int DiaHabilInicial { get; set; }
    /// <summary>Mes de vencimiento de DI, informe local y maestro, en el ano siguiente al gravable.</summary>
    public int MesVencimiento { get; set; }
    /// <summary>Dia habil de diciembre en que vence el pais por pais.</summary>
    public int DiaHabilCbc { get; set; }

    public string Version1125 { get; set; } = string.Empty;

    /// <summary>Dias antes del vencimiento en que se avisa, de mayor a menor: "7,3,1" (RN-PT-24).</summary>
    public string Recordatorios { get; set; } = "7,3,1";

    /// <summary>Dias habiles que tiene el cliente para entregar sus insumos.</summary>
    public int PlazoInsumos { get; set; }
    public int PlazoCorreccion { get; set; }
    /// <summary>Dias calendario que la firma se reserva para elaborar antes del vencimiento. Null: los 40 de siempre.</summary>
    public int? DiasElaboracion { get; set; }
    /// <summary>Quien declara solo por operaciones con JNC se mide unicamente con el tope JNC. Null: con los dos topes.</summary>
    public bool? JncSoloTopeJnc { get; set; }
    /// <summary>Los tipos 61 a 63 con JNC obligan por si solos a declarar. Null: no obligan.</summary>
    public bool? NoReflejadasJncObligan { get; set; }
    /// <summary>La certificacion del art. 118-1 se pide siempre que haya prestamos con vinculados. Null: solo si se supera la relacion.</summary>
    public bool? Cert118Siempre { get; set; }
    /// <summary>El integrante de un grupo que no llega al umbral del pais por pais tampoco notifica. Null: no, notifica igual.</summary>
    public bool? CbcSoloSobreTope { get; set; }
    /// <summary>Los ingresos consolidados se miden con la UVT del ano en que se obtuvieron, el anterior. Null: con la del ano gravable.</summary>
    public bool? CbcUvtAnterior { get; set; }
    /// <summary>UVT del ano anterior. Solo se escribe aqui si ese ano no tiene parametros propios.</summary>
    public decimal? UvtAnterior { get; set; }
    /// <summary>Relacion entre deuda con vinculados y patrimonio liquido del art. 118-1. Null: 2.</summary>
    public decimal? Relacion118 { get; set; }
    /// <summary>Un archivo solo se mueve entre encargos del mismo cliente. Null: tambien entre los de la misma matriz controlante.</summary>
    public bool? MoverSoloMismoCliente { get; set; }
    /// <summary>Extensiones que el cliente puede cargar, separadas por coma. Null: la lista inicial.</summary>
    public string? TiposArchivo { get; set; }
    /// <summary>Valor total del encabezado del XML 1125: true, la suma de la casilla "pais" que describe el anexo. Null: la suma de los montos.</summary>
    public bool? Total1125PorPais { get; set; }
    /// <summary>Comparables aceptados que exige un analisis economico. Null: 2.</summary>
    public int? MinimoComparables { get; set; }
    /// <summary>Cargar el archivo de una busqueda externa exige antes la autorizacion C-EXT. Null: si.</summary>
    public bool? ConsultaAntesDeCargar { get; set; }
    /// <summary>La casilla 86 se reparte entre las filas del tipo segun su monto. Null: va toda en la de mayor monto.</summary>
    public bool? AjusteRepartido { get; set; }
    /// <summary>Los prestamos analizados llevan en el XML su rango de tasas. Null: no.</summary>
    public bool? RangoPrestamos1125 { get; set; }
    /// <summary>Las operaciones de un tipo bajo el tope llevan en el XML metodo e indicador (casillas 69 y 70). Null: si.</summary>
    public bool? MetodoBajoTope1125 { get; set; }
    /// <summary>Quien escribio una seccion del informe local puede aprobarla. Null: si.</summary>
    public bool? ApruebaQuienEscribe { get; set; }
    /// <summary>La IA puede redactar secciones del informe local y del maestro. Null: no.</summary>
    public bool? IaRedactar { get; set; }
    /// <summary>La IA puede opinar sobre la eleccion del metodo. Null: no.</summary>
    public bool? IaMetodo { get; set; }
    /// <summary>La IA puede leer los estados financieros del expediente. Null: no.</summary>
    public bool? IaEeff { get; set; }
    /// <summary>Los nombres e identificaciones salen hacia la IA. Null: no, salen cambiados por marcadores.</summary>
    public bool? IaConNombres { get; set; }
    /// <summary>Agente de IA de la empresa que usa el modulo. Sin FK: si se borra, se avisa. Null: el primero activo.</summary>
    public Guid? IaAgenteId { get; set; }
    /// <summary>El gerente tambien puede suspender y reanudar un encargo. Null: solo el socio o su suplente.</summary>
    public bool? GerenteSuspende { get; set; }
    /// <summary>Dias para deshacer la cancelacion de un encargo. Null: 30.</summary>
    public int? DiasDeshacer { get; set; }
    /// <summary>Dias entre dos recordatorios manuales al cliente. Null: sin espera.</summary>
    public int? DiasRecordatorio { get; set; }
    /// <summary>Dias habiles para entregar la traduccion oficial del informe maestro. Null: 20.</summary>
    public int? DiasTraduccion { get; set; }
    /// <summary>Ofrecer el XML ilustrativo del pais por pais. Null: no.</summary>
    public bool? XmlCbc { get; set; }
    /// <summary>Encargos con el mismo hallazgo que encienden la alerta de mejora continua. Null: 3.</summary>
    public int? EncargosAlerta { get; set; }
    /// <summary>Horas que vale el enlace personal para decidir la emision. Null: 24.</summary>
    public int? HorasEnlace { get; set; }
    /// <summary>Dias entre el cierre del encargo y su archivo automatico. Null: 30.</summary>
    public int? DiasParaArchivar { get; set; }
    /// <summary>Anos que se conserva el expediente despues del cierre. Null: 10.</summary>
    public int? AniosConservacion { get; set; }
    /// <summary>El encargo solo se cierra si cada acuse es de la ultima version publicada. Null: no, basta uno por obligacion.</summary>
    public bool? CierreExigeUltima { get; set; }
    /// <summary>Despues de devolver la emision, el socio solo aprueba si algo cambio o hay una ronda nueva de calidad. Null: no lo exige.</summary>
    public bool? DevolverExigeCambio { get; set; }
    /// <summary>El gerente y el socio pueden cargar el acuse en nombre del cliente. Null: no, solo el cliente.</summary>
    public bool? FirmaCargaAcuse { get; set; }
    /// <summary>Formularios que no se pueden marcar No aplica, separados por coma; null = los iniciales, vacio = ninguno.</summary>
    public string? FormulariosFijos { get; set; }
    /// <summary>Anos que hay para corregir lo presentado, desde su vencimiento. Null: 3.</summary>
    public int? AniosCorreccion { get; set; }
    /// <summary>Meses para responder un requerimiento, desde su notificacion. Null: 3.</summary>
    public int? MesesRequerimiento { get; set; }
    /// <summary>Reduccion de la sancion al subsanar a tiempo, en %. Null: 50.</summary>
    public decimal? ReduccionSancion { get; set; }
    /// <summary>Operaciones, en UVT, bajo las que rige el tope menor de la sancion por omision. Null: 80.000.</summary>
    public decimal? UmbralTopeMenor { get; set; }
    /// <summary>Codigos de pais del 1125 que cambian o completan los iniciales: "Panama=591; Qatar=634".</summary>
    public string? CodigosPais { get; set; }
    /// <summary>Diferencia en % que la V2 acepta entre la matriz y los estados financieros. Null: 1.</summary>
    public decimal? ToleranciaEeff { get; set; }
    /// <summary>RN-PT-46: si las participaciones que no suman 100 % impiden enviar y aceptar. Null: solo avisa.</summary>
    public bool? SumaExigida { get; set; }
    /// <summary>Puntos porcentuales que se aceptan por redondeo en esa suma. Null: 0.</summary>
    public decimal? ToleranciaSuma { get; set; }
    /// <summary>Tasa en % desde la que se avisa un posible error de escala. Null: 100.</summary>
    public decimal? TasaAlerta { get; set; }
    /// <summary>Dias habiles antes del vencimiento en que sale la tarea de RUT e IFE; la norma pide al menos 3. Null: 3.</summary>
    public int? DiasRutIfe { get; set; }
    /// <summary>Dias de atraso de un pendiente del cliente que ponen el semaforo en rojo.</summary>
    public int AtrasoRojo { get; set; }
    /// <summary>Holgura minima en dias; por debajo, semaforo amarillo.</summary>
    public int HolguraAmarilla { get; set; }

    /// <summary>Cambio una tarifa y aun no se escribe la norma que la respalda: bloquea la aprobacion.</summary>
    public bool TarifasSinFuente { get; set; }

    /// <summary>Vuelta de edicion: sube al reabrir. La segregacion mira solo a quien edito en la vuelta actual.</summary>
    public int Ciclo { get; set; } = 1;

    public Guid? AprobadoPorUserId { get; set; }
    public string? AprobadoPor { get; set; }
    public DateTimeOffset? AprobadoEn { get; set; }

    /// <summary>Concurrencia optimista (ADR-0013): la sube el interceptor en cada UPDATE de esta fila.</summary>
    public long Version { get; set; }

    public ICollection<PtParametroFuente> Fuentes { get; set; } = new List<PtParametroFuente>();
    public ICollection<PtParametroFestivo> Festivos { get; set; } = new List<PtParametroFestivo>();
    public ICollection<PtParametroJnc> Jurisdicciones { get; set; } = new List<PtParametroJnc>();
    public ICollection<PtParametroTarifa> Tarifas { get; set; } = new List<PtParametroTarifa>();
}

/// <summary>Fuente normativa y fecha de consulta de un bloque de parametros.</summary>
public sealed class PtParametroFuente : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public PtBloque Bloque { get; set; }
    public string Fuente { get; set; } = string.Empty;
    public DateOnly? ConsultadaEl { get; set; }
}

/// <summary>Festivo del ano en que vencen las obligaciones (ano gravable + 1).</summary>
public sealed class PtParametroFestivo : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public DateOnly Fecha { get; set; }
}

/// <summary>Jurisdiccion no cooperante, de baja o nula imposicion, vigente para el ano gravable.</summary>
public sealed class PtParametroJnc : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Tarifa (en %) o tope (en UVT) de una conducta sancionable; la clave es estable (ver PtTarifas).</summary>
public sealed class PtParametroTarifa : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public string Clave { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

/// <summary>Bitacora de los parametros. Solo se agrega: no se edita ni se borra.</summary>
public sealed class PtParametroCambio : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public int Ciclo { get; set; }
    /// <summary>True si cambio un parametro (cuenta para la segregacion); false si es un paso del proceso.</summary>
    public bool EsEdicion { get; set; }
    public Guid UserId { get; set; }
    public string UserNombre { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string Texto { get; set; } = string.Empty;
}

/// <summary>Reapertura de un ano aprobado: la pide metodologia y la autoriza el socio.</summary>
public sealed class PtParametroReapertura : TenantEntity
{
    public Guid ParametroAnioId { get; set; }
    public PtParametroAnio? ParametroAnio { get; set; }
    public PtReaperturaEstado Estado { get; set; } = PtReaperturaEstado.Solicitada;
    public string Motivo { get; set; } = string.Empty;
    public string? FuenteCambio { get; set; }
    public Guid PedidaPorUserId { get; set; }
    public string PedidaPor { get; set; } = string.Empty;
    public DateTimeOffset PedidaEn { get; set; }
    public string? AutorizadaPor { get; set; }
    public DateTimeOffset? AutorizadaEn { get; set; }
    /// <summary>Cuando se vio el impacto. Se limpia si despues cambia un parametro: hay que verlo de nuevo.</summary>
    public DateTimeOffset? ImpactoVistoEn { get; set; }
    public DateTimeOffset? CerradaEn { get; set; }
}
