using Ecorex.Domain.Entities;

namespace Ecorex.Application.ConciliacionBancaria;

public sealed record CbanOpcion(Guid Id, string Nombre);

public sealed record CbanFilaDto(Guid Id, string Codigo, Guid CuentaId, string Banco, string Numero, CbanTipoCuenta Tipo, DateOnly Periodo, CbanEstado Estado,
    int Renglones, int Abiertos, decimal? SaldoBanco, decimal? SaldoLibros, string? Responsable, string? Revisor, DateOnly Vence, int Revision, string? Motivo);

public sealed record CbanMovDto(CbanLado Lado, DateOnly Fecha, string Descripcion, string? Referencia, string? Documento, string? Tercero, string? Nit, decimal Valor, bool DeMesAnterior);

public sealed record CbanRenglonDto(Guid Id, int Numero, CbanEstadoRenglon Estado, CbanMetodo Metodo, string? Regla, string? ClaseCodigo, string? Clase,
    decimal? Banco, decimal? Libros, decimal Diferencia, string? Comprobante, string? Observacion, bool DeMesAnterior, string? MarcaColor, string? Tercero, string? Nit, bool Vencido,
    IReadOnlyList<CbanMovDto> Movimientos, IReadOnlyDictionary<string, string> Campos, IReadOnlyDictionary<string, decimal> Partes)
{
    public CbanMovDto? DelBanco => Movimientos.FirstOrDefault(m => m.Lado == CbanLado.Banco);
    public CbanMovDto? DeLibros => Movimientos.FirstOrDefault(m => m.Lado == CbanLado.Libros);
    public bool Abierto => Estado is CbanEstadoRenglon.SinCruzar or CbanEstadoRenglon.ConDiferencia;
}

public sealed record CbanLineaDto(string Cuenta, string Nombre, string? Tercero, string? Nit, decimal Debito, decimal Credito);

public sealed record CbanComprobanteDto(Guid Id, string Codigo, string Concepto, DateOnly Fecha, CbanEstadoComprobante Estado, string? Motivo, string? NumeroErp, decimal Valor,
    IReadOnlyList<CbanLineaDto> Lineas);

public sealed record CbanArchivoDto(CbanLado Lado, string Nombre, int Movimientos, DateTimeOffset Fecha, string? Quien);

public sealed record CbanBitacoraDto(DateTimeOffset Fecha, string Quien, string Texto, string? Motivo, Guid? RenglonId);

public sealed record CbanEstadoDto(decimal SaldoBanco, decimal SaldoLibros, decimal BancoConciliado, decimal LibrosConciliado, decimal PorExplicar, int Abiertos,
    decimal Centavos, decimal CentavosSinComprobante, int RenglonesConCentavos, IReadOnlyList<Guid> EnEspera, IReadOnlyList<Guid> EnAjuste, decimal DiferenciaEnCambio);

public sealed record CbanDetalleDto(Guid Id, long Version, string Codigo, CbanCuentaDto Cuenta, DateOnly Periodo, CbanEstado Estado, int Revision, string? Motivo, string? EnPausaPor,
    bool PideSaldosIniciales, bool Editable, bool PuedeDecidir, bool PuedeAprobar, string? Responsable, string? Revisor, DateOnly Vence,
    decimal? SaldoInicialBanco, decimal? SaldoInicialLibros, bool TieneBanco, bool TieneLibros,
    CbanEstadoDto Estados, IReadOnlyList<CbanRenglonDto> Renglones, IReadOnlyList<CbanComprobanteDto> Comprobantes, IReadOnlyList<CbanArchivoDto> Archivos,
    IReadOnlyDictionary<DateOnly, decimal?> Tasas, IReadOnlyList<CbanBitacoraDto> Bitacora, IReadOnlyList<CbanTareaDto> Tareas);

public sealed record CbanCuentaDto(Guid Id, string Banco, string Numero, CbanTipoCuenta Tipo, string CuentaContable, string? CentroCosto, string? Nit, Guid? PlantillaId,
    Guid? ResponsableId, Guid? RevisorId, Guid? AprobadorId, bool PideAprobacion, bool Activa);

public sealed record CbanPlantillaDto(Guid Id, string Nombre, string SeparadorDecimal, bool InvertirSigno, IReadOnlyDictionary<string, string> Columnas);

public sealed record CbanClaseDto(Guid Id, string Codigo, string Nombre, CbanTipoClase Tipo, string? CuentaContable, string? NombreCuenta);

public sealed record CbanReglaDto(string Codigo, string Nombre, string Descripcion, bool EsBusqueda, bool Activa, bool UsaDias, bool UsaTolerancia, int Dias, decimal Tolerancia, decimal? Limite, string? Unidad);

public sealed record CbanCampoDto(Guid Id, string Clave, string Nombre, string Tipo, IReadOnlyList<string> Opciones);

public sealed record CbanAjustesDto(int DiasChequeVencido, int DiasConsignacionSinDueno, bool Gmf50, string CuentaGmfNoDeducible, Guid? ConceptoTareasId = null, Guid? AgentePdfId = null);

/// <summary>Tarea del tablero ligada a la conciliacion, con el ultimo comentario que le escribieron.</summary>
public sealed record CbanTareaDto(Guid Id, Guid? RenglonId, CbanTipoTarea Tipo, string Numero, string Titulo, string Persona, Domain.Enums.TaskItemStatus Estado, bool Archivada, string? Comentario, string? ComentarioDe)
{
    public bool Terminada => Estado is Domain.Enums.TaskItemStatus.Done or Domain.Enums.TaskItemStatus.Closed;
}

/// <summary>Movimiento leido de un PDF, con el signo del extracto. Dudoso = hay que compararlo con el PDF.</summary>
public sealed record CbanFilaPdf(DateOnly Fecha, string Descripcion, string? Referencia, decimal Valor, decimal? Saldo, bool Dudoso = false, bool Corregida = false);

/// <summary>Lo que la IA leyo. No guarda nada: una persona lo revisa y confirma antes de cargar.</summary>
public sealed record CbanLecturaPdf(string? NumeroCuenta, decimal? SaldoInicial, decimal? SaldoFinal, bool InvertirSigno, IReadOnlyList<CbanFilaPdf> Filas);

/// <summary>Filas y saldos del PDF tal como los dejo la persona. Confirmada = los comparo con el PDF.</summary>
public sealed record CbanPdfConfirmado(string? NumeroCuenta, decimal? SaldoInicial, decimal? SaldoFinal, IReadOnlyList<CbanFilaPdf> Filas, bool Confirmada, int Quitadas = 0);

/// <summary>Cuenta de un asiento que no sale de una clase. Propia = la empresa cambio la de ejemplo.</summary>
public sealed record CbanCuentaAsientoDto(string Clave, string Concepto, string Cuenta, string NombreCuenta, bool Propia);

public sealed record CbanConfigDto(IReadOnlyList<CbanCuentaDto> Cuentas, IReadOnlyList<CbanPlantillaDto> Plantillas, IReadOnlyList<CbanClaseDto> Clases, IReadOnlyList<CbanReglaDto> Reglas,
    IReadOnlyList<CbanCampoDto> Campos, CbanAjustesDto Ajustes, IReadOnlyList<CbanCuentaAsientoDto> CuentasDeAsiento, IReadOnlyList<CbanOpcion> Personas,
    IReadOnlyList<CbanOpcion> Conceptos, IReadOnlyList<CbanOpcion> Agentes);

/// <summary>Lo que se le muestra a la persona antes de cargar un archivo.</summary>
public sealed record CbanRevisionDto(IReadOnlyList<string> Encabezado, IReadOnlyDictionary<string, string> Columnas, string Decimal, bool InvertirSigno, IReadOnlyList<CbanMensaje> Mensajes,
    bool HayError, int Movimientos, decimal? SaldoInicial, decimal? SaldoFinal, IReadOnlyList<CbanMovDto> Muestra);

public sealed record CbanSinDuenoDto(Guid RenglonId, Guid ConciliacionId, string Codigo, string Banco, DateOnly Fecha, string Descripcion, decimal Valor, int Dias, bool Vencida);

public sealed record CbanArchivoSalida(string Nombre, byte[] Contenido);
