using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Modulo de CONCILIACION BANCARIA (ADR-0263). Todas tenant-scoped (TenantId + filtro global), migracion dual.
// Convencion de signo: + entra dinero a la cuenta, - sale dinero. "Banco" = extracto; "Libros" = auxiliar.
// =====================================================================================================

public enum CbanTipoCuenta { Corriente = 1, Ahorros = 2, TarjetaCredito = 3, Dolares = 4, Fiducia = 5 }

public enum CbanLado { Banco = 1, Libros = 2 }

public enum CbanTipoClase
{
    /// <summary>El banco lo reflejara despues: pasa al mes siguiente.</summary>
    Esperar = 1,
    /// <summary>Falta en libros: sale en un comprobante.</summary>
    Ajuste = 2
}

public enum CbanEstado
{
    SinArchivos = 1, EnProceso = 2, Devuelta = 3, EnRevision = 4, PorAprobar = 5, Aprobada = 6, Cerrada = 7, Suspendida = 8, Anulada = 9
}

public enum CbanEstadoRenglon { SinCruzar = 1, ConDiferencia = 2, EnEsperaDelBanco = 3, EnAjuste = 4, Conciliado = 5 }

public enum CbanMetodo { Ninguno = 0, Regla = 1, ClasePorDescripcion = 2, BusquedaAvanzada = 3, Persona = 4, MesAnterior = 5, PartidaInicial = 6 }

public enum CbanEstadoComprobante { Propuesto = 1, Rechazado = 2, Aprobado = 3, Exportado = 4, Registrado = 5, DistintoEnErp = 6, Reversado = 7 }

/// <summary>Cuenta que se concilia (banco, tarjeta, dolares o fiducia) y las personas que la trabajan.</summary>
public sealed class CbanCuenta : TenantEntity, ISoftDeletable
{
    public string Banco { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public CbanTipoCuenta Tipo { get; set; } = CbanTipoCuenta.Corriente;
    /// <summary>Cuenta contable (PUC) de esta cuenta en libros.</summary>
    public string CuentaContable { get; set; } = string.Empty;
    public string? CentroCosto { get; set; }
    /// <summary>NIT del banco: tercero de los gastos en los comprobantes.</summary>
    public string? Nit { get; set; }
    public Guid? PlantillaId { get; set; }
    /// <summary>Quien la trabaja (auxiliar contable).</summary>
    public Guid? ResponsableTenantUserId { get; set; }
    /// <summary>Quien la revisa (contador). No puede revisar lo que el mismo trabajo.</summary>
    public Guid? RevisorTenantUserId { get; set; }
    /// <summary>Quien la aprueba (representante legal).</summary>
    public Guid? AprobadorTenantUserId { get; set; }
    public bool PideAprobacion { get; set; } = true;
    public bool Activa { get; set; } = true;

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Como viene el extracto de un banco: en que columna esta cada dato y el separador decimal.</summary>
public sealed class CbanPlantilla : TenantEntity
{
    public string Nombre { get; set; } = string.Empty;
    /// <summary>"," o ".".</summary>
    public string SeparadorDecimal { get; set; } = ",";
    /// <summary>JSON {"Fecha":"F. operacion","Valor":"Movimiento"...}. Lo que falte se busca por nombre.</summary>
    public string? ColumnasJson { get; set; }
    /// <summary>El archivo trae las salidas en positivo (algunas tarjetas de credito).</summary>
    public bool InvertirSigno { get; set; }
}

/// <summary>Clase de partida: dice si se espera al banco o se registra en libros, y con que cuenta.</summary>
public sealed class CbanClase : TenantEntity
{
    /// <summary>Clave estable que usa el motor (cheque_girado, gasto_bancario...). No cambia con el nombre.</summary>
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public CbanTipoClase Tipo { get; set; }
    public string? CuentaContable { get; set; }
    public string? NombreCuenta { get; set; }
    public int Orden { get; set; }
}

/// <summary>Regla de cruce o busqueda avanzada: calculo fijo del sistema que se prende, se apaga y se ajusta.</summary>
public sealed class CbanRegla : TenantEntity
{
    /// <summary>Clave estable: r-prev, r-exacto... para reglas; b-neto, b-digitos... para busquedas avanzadas.</summary>
    public string Codigo { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public int Dias { get; set; }
    public decimal Tolerancia { get; set; }
    /// <summary>Solo busquedas con limite ajustable (dias o porcentaje).</summary>
    public decimal? Limite { get; set; }
}

/// <summary>Ajustes generales del modulo (uno por tenant).</summary>
public sealed class CbanAjustes : TenantEntity
{
    public int DiasChequeVencido { get; set; } = 180;
    public int DiasConsignacionSinDueno { get; set; } = 90;
    /// <summary>El 4x1000 sale mitad deducible y mitad no deducible, en dos cuentas.</summary>
    public bool Gmf50 { get; set; }
    public string CuentaGmfNoDeducible { get; set; } = "531520";
    /// <summary>Cuentas de los asientos que no salen de una clase, por clave. Solo guarda las que la empresa cambio.</summary>
    public string? CuentasJson { get; set; }
    /// <summary>Concepto de las tareas que crea el modulo: define el tablero donde caen. Sin concepto no crea tareas.</summary>
    public Guid? SubcategoriaTareasId { get; set; }
    /// <summary>Agente de IA que lee los extractos en PDF. Sin agente, solo se cargan Excel y CSV.</summary>
    public Guid? AgentePdfId { get; set; }
    public int Consecutivo { get; set; }
    public int ConsecutivoComprobante { get; set; }
}

/// <summary>Campo dinamico de los renglones (columna de la grilla). Los valores viven en el renglon.</summary>
public sealed class CbanCampo : TenantEntity
{
    public string FieldKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    /// <summary>Text, Number, Date, Bool, Select.</summary>
    public string Type { get; set; } = "Text";
    public string? OptionsJson { get; set; }
    public int Orden { get; set; }
}

/// <summary>Conciliacion de una cuenta en un mes. Raiz del agregado; se anula, nunca se borra.</summary>
public sealed class CbanConciliacion : TenantEntity, IVersioned
{
    public string Codigo { get; set; } = string.Empty;
    public Guid CuentaId { get; set; }
    public CbanCuenta? Cuenta { get; set; }
    /// <summary>Primer dia del mes.</summary>
    public DateOnly Periodo { get; set; }
    public CbanEstado Estado { get; set; } = CbanEstado.SinArchivos;
    public CbanEstado? EstadoAntesDeSuspender { get; set; }

    public decimal? SaldoInicialBanco { get; set; }
    public decimal? SaldoInicialLibros { get; set; }
    public decimal? SaldoFinalBanco { get; set; }
    public decimal? SaldoFinalLibros { get; set; }
    /// <summary>Al cerrar: libros con los ajustes incluidos. Es con lo que abre el mes siguiente.</summary>
    public decimal? SaldoLibrosAjustado { get; set; }
    /// <summary>Cuenta en dolares: saldo del auxiliar en pesos y tasa del cierre.</summary>
    public decimal? SaldoLibrosPesos { get; set; }

    /// <summary>Primer mes de la cuenta: pide saldos iniciales antes de cargar archivos.</summary>
    public bool EsPrimerMes { get; set; }
    public bool TieneSaldosIniciales { get; set; }

    public Guid? ResponsableTenantUserId { get; set; }
    public Guid? RevisorTenantUserId { get; set; }
    public Guid? RevisadaPorTenantUserId { get; set; }
    public Guid? AprobadaPorTenantUserId { get; set; }
    /// <summary>Ids de quienes la trabajaron (JSON): ninguno de ellos puede revisarla.</summary>
    public string? ManosJson { get; set; }

    public DateOnly Vence { get; set; }
    public string? Motivo { get; set; }
    /// <summary>Codigo del mes anterior que se reabrio: no se puede enviar ni cerrar hasta que cierre.</summary>
    public string? EnPausaPor { get; set; }
    /// <summary>Version de NEGOCIO: sube cada vez que se reabre el mes.</summary>
    public int Revision { get; set; } = 1;
    public DateTimeOffset? CerradaEl { get; set; }
    public int ConsecutivoRenglon { get; set; }
    public long Version { get; set; }

    public ICollection<CbanMovimiento> Movimientos { get; set; } = new List<CbanMovimiento>();
    public ICollection<CbanRenglon> Renglones { get; set; } = new List<CbanRenglon>();
    public ICollection<CbanArchivo> Archivos { get; set; } = new List<CbanArchivo>();
    public ICollection<CbanComprobante> Comprobantes { get; set; } = new List<CbanComprobante>();
    public ICollection<CbanTasa> Tasas { get; set; } = new List<CbanTasa>();
    public ICollection<CbanBitacora> Bitacora { get; set; } = new List<CbanBitacora>();
}

/// <summary>Un movimiento tal como vino del extracto o del auxiliar. No se edita.</summary>
public sealed class CbanMovimiento : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public Guid RenglonId { get; set; }
    public CbanRenglon? Renglon { get; set; }
    public Guid? ArchivoId { get; set; }
    public CbanLado Lado { get; set; }
    public DateOnly Fecha { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    /// <summary>Referencia del banco, o tipo de comprobante en libros.</summary>
    public string? Referencia { get; set; }
    public string? TipoComprobante { get; set; }
    public string? Comprobante { get; set; }
    public string? Tercero { get; set; }
    public string? Nit { get; set; }
    public decimal Valor { get; set; }
    /// <summary>Orden en el archivo.</summary>
    public int Orden { get; set; }
    public bool DeMesAnterior { get; set; }
    /// <summary>Movimiento con que nacio la partida, para reconocerla si se reabre el mes anterior.</summary>
    public Guid? OrigenId { get; set; }
}

/// <summary>Renglon de la conciliacion: uno o varios movimientos de los dos lados, con su explicacion.</summary>
public sealed class CbanRenglon : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public CbanConciliacion? Conciliacion { get; set; }
    public int Numero { get; set; }
    public CbanEstadoRenglon Estado { get; set; } = CbanEstadoRenglon.SinCruzar;
    public CbanMetodo Metodo { get; set; }
    /// <summary>Nombre de la regla o busqueda que lo cruzo.</summary>
    public string? Regla { get; set; }
    public string? ClaseCodigo { get; set; }
    /// <summary>Tercero que se escribe al clasificar (por ejemplo, el cliente de un recaudo).</summary>
    public string? Tercero { get; set; }
    public string? Nit { get; set; }
    public Guid? ComprobanteId { get; set; }
    public string? Observacion { get; set; }
    /// <summary>Reparto de un cobro en varias cuentas (JSON {"int":709000}).</summary>
    public string? PartesJson { get; set; }
    public string? CamposJson { get; set; }
    public string? MarcaColor { get; set; }
    public bool DeMesAnterior { get; set; }
    /// <summary>Que se decidio sobre una consignacion sin dueno: cliente o ingreso.</summary>
    public string? Decision { get; set; }
    public DateOnly? EsperarHasta { get; set; }
    public ICollection<CbanMovimiento> Movimientos { get; set; } = new List<CbanMovimiento>();
}

public sealed class CbanArchivo : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public CbanLado Lado { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>SHA-256 del contenido: el mismo archivo no entra dos veces aunque cambie de nombre.</summary>
    public string Huella { get; set; } = string.Empty;
    public int Movimientos { get; set; }
    public Guid? TenantUserId { get; set; }
}

/// <summary>Comprobante propuesto para registrar en el programa contable lo que falta en libros.</summary>
public sealed class CbanComprobante : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Concepto { get; set; } = string.Empty;
    public DateOnly Fecha { get; set; }
    public CbanEstadoComprobante Estado { get; set; } = CbanEstadoComprobante.Propuesto;
    public string? Motivo { get; set; }
    /// <summary>Numero que le puso el programa contable, reconocido por fecha y valor.</summary>
    public string? NumeroErp { get; set; }
    public Guid? ReversaDeId { get; set; }
    /// <summary>Consignacion sin dueno que resuelve (renglon de otra conciliacion).</summary>
    public Guid? DecideRenglonId { get; set; }
    public ICollection<CbanComprobanteLinea> Lineas { get; set; } = new List<CbanComprobanteLinea>();
}

public sealed class CbanComprobanteLinea : TenantEntity
{
    public Guid ComprobanteId { get; set; }
    public int Orden { get; set; }
    public string CuentaContable { get; set; } = string.Empty;
    public string NombreCuenta { get; set; } = string.Empty;
    public string? Tercero { get; set; }
    public string? Nit { get; set; }
    public decimal Debito { get; set; }
    public decimal Credito { get; set; }
}

/// <summary>Tasa de cambio de un dia (cuentas en dolares).</summary>
public sealed class CbanTasa : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public DateOnly Fecha { get; set; }
    public decimal Valor { get; set; }
}

public enum CbanTipoTarea { Pregunta = 1, Revisar = 2, Aprobar = 3, Corregir = 4, Decidir = 5 }

/// <summary>Tarea del tablero que nacio de la conciliacion. El estado y los comentarios viven en la tarea, no aqui.</summary>
public sealed class CbanTarea : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public Guid? RenglonId { get; set; }
    public CbanTipoTarea Tipo { get; set; }
    /// <summary>A quien se le pidio.</summary>
    public Guid TenantUserId { get; set; }
    public Guid? TaskItemId { get; set; }
    public string? TaskNumber { get; set; }
    /// <summary>Ya no hace falta: la conciliacion paso a otro estado o la consignacion se decidio.</summary>
    public DateTimeOffset? CerradaEl { get; set; }
}

/// <summary>Bitacora inmutable: quien hizo que y por que.</summary>
public sealed class CbanBitacora : TenantEntity
{
    public Guid ConciliacionId { get; set; }
    public Guid? RenglonId { get; set; }
    public Guid? ComprobanteId { get; set; }
    public Guid? TenantUserId { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public string Texto { get; set; } = string.Empty;
    public string? Motivo { get; set; }
}
