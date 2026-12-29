using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>
/// Conciliacion bancaria (ADR-0263). Cada operacion carga el agregado, llama al motor y guarda en una transaccion. La
/// version que vio la persona viaja en cada llamada: si otra persona cambio la conciliacion, la operacion no se aplica.
/// </summary>
public interface IConciliacionBancariaService
{
    Task<IReadOnlyList<CbanFilaDto>> ListarAsync(CancellationToken ct = default);
    Task<CbanDetalleDto?> AbrirAsync(Guid id, CancellationToken ct = default);
    Task<CbanResult> CrearAsync(Guid cuentaId, DateOnly periodo, CancellationToken ct = default);

    Task<CbanResult> SaldosInicialesAsync(Guid id, long version, decimal banco, decimal libros, byte[]? archivo, string? nombre, string separador, bool guardar, CancellationToken ct = default);
    /// <summary>Lee y revisa un archivo sin guardar nada. Sin columnas, las propone.</summary>
    Task<(CbanRevisionDto? Revision, string? Error)> RevisarArchivoAsync(Guid id, CbanLado lado, byte[] contenido, string nombre, CbanLectura? lectura, CancellationToken ct = default);
    Task<CbanResult> CargarArchivoAsync(Guid id, long version, CbanLado lado, byte[] contenido, string nombre, CbanLectura lectura, decimal? saldoLibrosPesos, CancellationToken ct = default);

    Task<CbanResult> AplicarReglasAsync(Guid id, long version, bool desdeCero, CancellationToken ct = default);
    Task<IReadOnlyList<CbanPropuesta>> ProponerAsync(Guid id, CancellationToken ct = default);
    Task<CbanResult> ConfirmarAsync(Guid id, long version, IReadOnlyList<CbanPropuesta> marcadas, CancellationToken ct = default);
    Task<CbanResult> CruzarAsync(Guid id, long version, IReadOnlyList<Guid> renglones, string? clase, string? observacion, string? tercero = null, string? nit = null, CancellationToken ct = default);
    Task<CbanResult> DeshacerAsync(Guid id, long version, Guid renglon, string motivo, CancellationToken ct = default);
    Task<CbanResult> ClasificarAsync(Guid id, long version, IReadOnlyList<Guid> renglones, string? clase, string? observacion, string? tercero, string? nit, CancellationToken ct = default);
    Task<CbanResult> RepartirAsync(Guid id, long version, IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal?>> valores, CancellationToken ct = default);
    /// <summary>Campos dinamicos, observacion y color de un renglon: no cambian la conciliacion.</summary>
    Task<CbanResult> AnotarRenglonAsync(Guid id, long version, Guid renglon, string? observacion, string? color, IReadOnlyDictionary<string, string> campos, CancellationToken ct = default);

    Task<CbanResult> GuardarTasasAsync(Guid id, long version, IReadOnlyDictionary<DateOnly, decimal> tasas, CancellationToken ct = default);
    Task<CbanResult> ProponerAjustesAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> RechazarComprobanteAsync(Guid id, long version, Guid comprobante, string motivo, CancellationToken ct = default);
    Task<CbanResult> ReversarComprobanteAsync(Guid id, long version, Guid comprobante, string motivo, CancellationToken ct = default);
    Task<(CbanResult Resultado, CbanArchivoSalida? Archivo)> ExportarComprobantesAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> ComprobarErpAsync(Guid id, long version, byte[] contenido, string nombre, string separador, CancellationToken ct = default);

    Task<CbanResult> EnviarAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> AprobarAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> DevolverAsync(Guid id, long version, string motivo, CancellationToken ct = default);
    Task<CbanResult> CerrarAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> ReabrirAsync(Guid id, long version, string motivo, CancellationToken ct = default);
    Task<CbanResult> SuspenderAsync(Guid id, long version, string motivo, CancellationToken ct = default);
    Task<CbanResult> ReanudarAsync(Guid id, long version, CancellationToken ct = default);
    Task<CbanResult> AnularAsync(Guid id, long version, string motivo, CancellationToken ct = default);
    Task<CbanResult> ReasignarAsync(Guid id, long version, Guid persona, string motivo, CancellationToken ct = default);

    /// <summary>Consignaciones ya registradas en 280595 que todavia no tienen dueno.</summary>
    Task<IReadOnlyList<CbanSinDuenoDto>> SinDuenoAsync(CancellationToken ct = default);
    /// <summary>cliente, ingreso o esperar. Las dos primeras proponen un comprobante en el mes abierto de la cuenta.</summary>
    Task<CbanResult> DecidirSinDuenoAsync(Guid renglon, string decision, string? tercero, string? nit, string motivo, CancellationToken ct = default);
    /// <summary>Crea la tarea del contador por cada consignacion que cumplio su plazo. La llama el barrido. Devuelve cuantas creo.</summary>
    Task<int> AvisarVencidasAsync(CancellationToken ct = default);
}

public sealed class ConciliacionBancariaService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock, ICbanTareasService? tareas = null) : IConciliacionBancariaService
{
    private const string CambioOtro = "Otra persona cambi\u00f3 esta conciliaci\u00f3n mientras usted trabajaba. Se recarg\u00f3: revise y repita la acci\u00f3n.";

    // ------------------------------------------ Consulta ------------------------------------------

    public async Task<IReadOnlyList<CbanFilaDto>> ListarAsync(CancellationToken ct = default)
    {
        var gente = await NombresAsync(ct);
        string? N(Guid? id) => id is Guid g ? gente.GetValueOrDefault(g) : null;
        var filas = await db.CbanConciliaciones.AsNoTracking().OrderByDescending(c => c.Periodo).ThenBy(c => c.Codigo)
            .Select(c => new
            {
                c.Id,
                c.Codigo,
                c.CuentaId,
                c.Periodo,
                c.Estado,
                c.SaldoFinalBanco,
                c.SaldoFinalLibros,
                c.ResponsableTenantUserId,
                c.RevisorTenantUserId,
                c.Vence,
                c.Revision,
                c.Motivo,
                Total = c.Renglones.Count,
                Abiertos = c.Renglones.Count(r => r.Estado == CbanEstadoRenglon.SinCruzar || r.Estado == CbanEstadoRenglon.ConDiferencia)
            }).ToListAsync(ct);
        var cuentas = await db.CbanCuentas.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        return filas.Where(c => cuentas.ContainsKey(c.CuentaId)).Select(c =>
        {
            var k = cuentas[c.CuentaId];
            return new CbanFilaDto(c.Id, c.Codigo, k.Id, k.Banco, k.Numero, k.Tipo, c.Periodo, c.Estado, c.Total, c.Abiertos, c.SaldoFinalBanco, c.SaldoFinalLibros, N(c.ResponsableTenantUserId), N(c.RevisorTenantUserId), c.Vence, c.Revision, c.Motivo);
        }).ToList();
    }

    public async Task<CbanDetalleDto?> AbrirAsync(Guid id, CancellationToken ct = default)
    {
        var a = await CargarAsync(id, ct);
        if (a is null) { return null; }
        var (c, cuenta, clases, ajustes, motor, yo) = a;
        var gente = await NombresAsync(ct);
        string? N(Guid? u) => u is Guid g ? gente.GetValueOrDefault(g) : null;
        var nombres = clases.ToDictionary(k => k.Codigo, k => k.Nombre);
        var comps = c.Comprobantes.ToDictionary(z => z.Id, z => z.Codigo);
        var e = motor.EstadoCuenta();
        var bit = await db.CbanBitacoras.AsNoTracking().Where(b => b.ConciliacionId == id).OrderByDescending(b => b.Fecha).ThenByDescending(b => b.Id).Take(500).ToListAsync(ct);
        var renglones = c.Renglones.OrderBy(r => r.Numero).Select(r =>
        {
            var ms = r.Movimientos.OrderBy(m => m.Lado).ThenBy(m => m.Fecha).ThenBy(m => m.Orden).ToList();
            var tieneB = ms.Any(m => m.Lado == CbanLado.Banco); var tieneL = ms.Any(m => m.Lado == CbanLado.Libros);
            return new CbanRenglonDto(r.Id, r.Numero, r.Estado, r.Metodo, r.Regla, r.ClaseCodigo, r.ClaseCodigo is null ? null : nombres.GetValueOrDefault(r.ClaseCodigo),
                tieneB ? CbanMotor.Banco(r) : null, tieneL ? CbanMotor.Libros(r) : null, CbanMotor.Dif(r), r.ComprobanteId is Guid k ? comps.GetValueOrDefault(k) : null, r.Observacion, r.DeMesAnterior,
                r.MarcaColor, r.Tercero, r.Nit,
                r.Estado == CbanEstadoRenglon.EnEsperaDelBanco && r.ClaseCodigo == CbanClases.ChequeGirado && motor.FinDeMes.DayNumber - ms[0].Fecha.DayNumber >= ajustes.DiasChequeVencido,
                ms.Select(m => new CbanMovDto(m.Lado, m.Fecha, m.Descripcion, m.Referencia, m.Lado == CbanLado.Libros ? $"{m.TipoComprobante} {m.Comprobante}".Trim() : m.Referencia, m.Tercero, m.Nit, m.Valor, m.DeMesAnterior)).ToList(),
                CbanConfigService.Mapa(r.CamposJson), CbanMotor.Partes(r));
        }).ToList();
        var decide = yo is not null && (yo == c.RevisorTenantUserId || yo == cuenta.RevisorTenantUserId || yo == cuenta.AprobadorTenantUserId);
        return new(c.Id, c.Version, c.Codigo, CbanConfigService.Dto(cuenta), c.Periodo, c.Estado, c.Revision, c.Motivo, c.EnPausaPor, c.EsPrimerMes && !c.TieneSaldosIniciales, motor.EsEditable, decide,
            (c.Estado == CbanEstado.EnRevision && yo == c.RevisorTenantUserId) || (c.Estado == CbanEstado.PorAprobar && yo == cuenta.AprobadorTenantUserId),
            N(c.ResponsableTenantUserId), N(c.RevisorTenantUserId), c.Vence, c.SaldoInicialBanco, c.SaldoInicialLibros, c.Archivos.Any(z => z.Lado == CbanLado.Banco), c.Archivos.Any(z => z.Lado == CbanLado.Libros),
            new(e.SaldoBanco, e.SaldoLibros, e.BancoConciliado, e.LibrosConciliado, e.PorExplicar, e.Abiertos, e.Centavos, e.CentavosSinComprobante, e.RenglonesConCentavos,
                e.EnEspera.Select(r => r.Id).ToList(), e.EnAjuste.Select(r => r.Id).ToList(), motor.Cambio()),
            renglones,
            c.Comprobantes.OrderBy(z => z.Codigo).Select(z => new CbanComprobanteDto(z.Id, z.Codigo, z.Concepto, z.Fecha, z.Estado, z.Motivo, z.NumeroErp, CbanMotor.Valor(z),
                z.Lineas.OrderBy(l => l.Orden).Select(l => new CbanLineaDto(l.CuentaContable, l.NombreCuenta, l.Tercero, l.Nit, l.Debito, l.Credito)).ToList())).ToList(),
            c.Archivos.OrderBy(z => z.CreatedAt).Select(z => new CbanArchivoDto(z.Lado, z.Nombre, z.Movimientos, z.CreatedAt, N(z.TenantUserId))).ToList(),
            cuenta.Tipo == CbanTipoCuenta.Dolares ? motor.FechasDeTasa().ToDictionary(f => f, f => c.Tasas.FirstOrDefault(t => t.Fecha == f)?.Valor) : new Dictionary<DateOnly, decimal?>(),
            bit.Select(b => new CbanBitacoraDto(b.Fecha, N(b.TenantUserId) ?? "Sistema", b.Texto, b.Motivo, b.RenglonId)).ToList(),
            tareas is null ? [] : await tareas.DeAsync(id, ct));
    }

    // ------------------------------------------ Nacimiento ------------------------------------------

    public async Task<CbanResult> CrearAsync(Guid cuentaId, DateOnly periodo, CancellationToken ct = default)
    {
        periodo = new(periodo.Year, periodo.Month, 1);
        await CbanConfigService.SembrarAsync(db, tenant, ct);
        var cuenta = await db.CbanCuentas.FirstOrDefaultAsync(c => c.Id == cuentaId, ct);
        if (cuenta is null || !cuenta.Activa) { return CbanResult.Mal("Elija una cuenta activa."); }
        if (periodo > await HoyAsync(ct)) { return CbanResult.Mal("Ese mes todav\u00eda no ha empezado."); }
        var otras = await db.CbanConciliaciones.AsNoTracking().Where(c => c.CuentaId == cuentaId && c.Estado != CbanEstado.Anulada).Select(c => new { c.Id, c.Codigo, c.Periodo, c.Estado }).ToListAsync(ct);
        if (otras.FirstOrDefault(c => c.Periodo == periodo) is { } ya) { return CbanResult.Mal($"Ya existe la conciliaci\u00f3n {ya.Codigo} de {cuenta.Banco} para {Mes(periodo)}. \u00c1brala en la lista."); }
        CbanConciliacion? ant = null;
        if (otras.MaxBy(c => c.Periodo) is { } ult)
        {
            // Los meses van seguidos: el saldo con el que abre uno es el cierre del anterior.
            if (periodo != ult.Periodo.AddMonths(1)) { return CbanResult.Mal($"El mes que sigue en esta cuenta es {Mes(ult.Periodo.AddMonths(1))}."); }
            if (ult.Estado != CbanEstado.Cerrada) { return CbanResult.Mal($"Primero cierre {ult.Codigo}, de {Mes(ult.Periodo)}: este mes empieza con sus saldos."); }
            ant = await AgregadoAsync(ult.Id, ct);
        }
        await using var tx = await db.BeginTransactionAsync(ct);
        var c = await NacerAsync(cuenta, periodo, ant, ct);
        return await GuardarAsync(tx, CbanResult.Bien($"{c.Codigo} creada.", c.Id), ct);
    }

    private async Task<CbanConciliacion> NacerAsync(CbanCuenta cuenta, DateOnly periodo, CbanConciliacion? ant, CancellationToken ct)
    {
        var aj = await db.CbanAjustes.FirstAsync(ct);
        var c = CbanMotor.Crear(cuenta, periodo, $"CB-{++aj.Consecutivo:0000}", ant, ant is null);
        c.Bitacora.Add(new() { TenantId = c.TenantId, ConciliacionId = c.Id, TenantUserId = await CbanConfigService.YoAsync(db, tenant, ct), Fecha = clock.GetUtcNow(), Texto = "Conciliaci\u00f3n creada" });
        db.CbanConciliaciones.Add(c);
        return c;
    }

    // ------------------------------------------ Archivos ------------------------------------------

    public Task<CbanResult> SaldosInicialesAsync(Guid id, long version, decimal banco, decimal libros, byte[]? archivo, string? nombre, string separador, bool guardar, CancellationToken ct = default)
        => OperarAsync(id, version, true, a =>
        {
            IReadOnlyList<CbanMovimiento> partidas = [];
            if (archivo is not null)
            {
                var (t, e) = CbanLector.Leer(archivo, nombre ?? "partidas.xlsx", CbanLado.Libros);
                if (t is null) { return CbanResult.Mal(e!); }
                (partidas, e) = CbanLector.Partidas(t, separador, a.Conc.Periodo);
                if (e is not null) { return CbanResult.Mal(e); }
            }
            return a.Motor.SaldosIniciales(banco, libros, partidas, nombre, guardar);
        }, ct, guardar);

    public async Task<(CbanRevisionDto? Revision, string? Error)> RevisarArchivoAsync(Guid id, CbanLado lado, byte[] contenido, string nombre, CbanLectura? lectura, CancellationToken ct = default)
    {
        var a = await CargarAsync(id, ct);
        if (a is null) { return (null, "La conciliaci\u00f3n ya no existe."); }
        var (t, lec, e) = Leer(contenido, nombre, lado, lectura);
        if (t is null) { return (null, e); }
        lectura = lec;
        if (lectura is null)
        {
            var pl = lado == CbanLado.Banco && a.Cuenta.PlantillaId is Guid p ? await db.CbanPlantillas.AsNoTracking().FirstOrDefaultAsync(z => z.Id == p, ct) : null;
            lectura = new(CbanLector.Columnas(t, lado, pl), pl?.SeparadorDecimal ?? ",", pl?.InvertirSigno ?? false, null, null);
        }
        var r = CbanLector.Revisar(a.Conc, a.Cuenta, await db.CbanCuentas.AsNoTracking().ToListAsync(ct), t, lado, lectura);
        return (new(t.Encabezado, lectura.Columnas, lectura.Decimal, lectura.InvertirSigno, r.Mensajes, r.HayError, r.Movimientos.Count, r.SaldoInicial, r.SaldoFinal,
            r.Movimientos.Take(5).Select(m => new CbanMovDto(m.Lado, m.Fecha, m.Descripcion, m.Referencia, $"{m.TipoComprobante} {m.Comprobante}".Trim(), m.Tercero, m.Nit, m.Valor, false)).ToList()), null);
    }

    private static (CbanTabla? Tabla, CbanLectura? Lectura, string? Error) Leer(byte[] contenido, string nombre, CbanLado lado, CbanLectura? lectura)
    {
        if (CbanLector.EsPdf(nombre)) { return CbanLector.DesdePdf(contenido, nombre, lado, lectura); }
        var (t, e) = CbanLector.Leer(contenido, nombre, lado);
        return (t, lectura, e);
    }

    public async Task<CbanResult> CargarArchivoAsync(Guid id, long version, CbanLado lado, byte[] contenido, string nombre, CbanLectura lectura, decimal? saldoLibrosPesos, CancellationToken ct = default)
    {
        var otras = await db.CbanCuentas.AsNoTracking().ToListAsync(ct);
        return await OperarAsync(id, version, true, a =>
        {
            var (t, lec, e) = Leer(contenido, nombre, lado, lectura);
            if (t is null) { return CbanResult.Mal(e!); }
            var pdf = CbanLector.EsPdf(nombre) ? lec!.Pdf : null;
            if (pdf is { Confirmada: false }) { return CbanResult.Mal("Compare los saldos con el PDF y m\u00e1rquelo antes de cargar."); }
            // El archivo se revisa otra vez aqui: lo que se guarda no depende de lo que mostro la pantalla.
            var r = CbanLector.Revisar(a.Conc, a.Cuenta, otras, t, lado, lec!);
            if (r.HayError) { return CbanResult.Mal(r.PrimerError!); }
            if (r.Movimientos.Count == 0) { return CbanResult.Mal("Todos los movimientos de ese archivo ya estaban cargados."); }
            if (lado == CbanLado.Libros && a.Cuenta.Tipo == CbanTipoCuenta.Dolares)
            {
                if (saldoLibrosPesos is null) { return CbanResult.Mal("Escriba el saldo final del auxiliar en pesos: sirve para calcular la diferencia en cambio."); }
                a.Conc.SaldoLibrosPesos = saldoLibrosPesos;
            }
            if (lado == CbanLado.Banco) { a.Conc.SaldoInicialBanco ??= r.SaldoInicial; } else { a.Conc.SaldoInicialLibros ??= r.SaldoInicial; }
            a.Motor.Cargar(new() { TenantId = a.Conc.TenantId, ConciliacionId = a.Conc.Id, Lado = lado, Nombre = nombre.Length > 260 ? nombre[^260..] : nombre, Huella = t.Huella, TenantUserId = a.Yo }, r.Movimientos);
            if (pdf is not null)
            {
                var n = pdf.Filas.Count(f => f.Corregida) + pdf.Quitadas;
                a.Motor.Anotar("La IA ley\u00f3 el PDF. Esta persona compar\u00f3 los saldos con el PDF y confirm\u00f3 la lectura" + (n == 0 ? "" : n == 1 ? ", con 1 rengl\u00f3n corregido a mano" : $", con {n} renglones corregidos a mano"));
            }
            return CbanResult.Bien($"{CbanCatalogo.Cuantos(r.Movimientos.Count, "movimiento cargado", "movimientos cargados")}.");
        }, ct);
    }

    // ------------------------------------------ Trabajo ------------------------------------------

    public Task<CbanResult> AplicarReglasAsync(Guid id, long version, bool desdeCero, CancellationToken ct = default) => OperarAsync(id, version, true, a =>
    {
        if (a.Conc.Movimientos.Count == 0) { return CbanResult.Mal("Cargue primero el extracto y el auxiliar."); }
        var r = desdeCero ? a.Motor.Reaplicar() : a.Motor.AplicarReglas();
        return CbanResult.Bien($"{CbanCatalogo.Cuantos(r.Cruces, "cruce", "cruces")} y {CbanCatalogo.Cuantos(r.Clasificados, "rengl\u00f3n clasificado", "renglones clasificados")}." + (r.Dudas > 0 ? $" {CbanCatalogo.Cuantos(r.Dudas, "tiene", "tienen")} varias parejas posibles: decida usted." : ""));
    }, ct);

    public async Task<IReadOnlyList<CbanPropuesta>> ProponerAsync(Guid id, CancellationToken ct = default) => (await CargarAsync(id, ct))?.Motor.Proponer() ?? [];

    public Task<CbanResult> ConfirmarAsync(Guid id, long version, IReadOnlyList<CbanPropuesta> marcadas, CancellationToken ct = default) => OperarAsync(id, version, true, a =>
    {
        // Se aplican las propuestas que el motor vuelve a calcular ahora, no las que mande la pantalla.
        static string K(CbanPropuesta p) => p.Regla + ":" + string.Join(",", p.Renglones);
        var pedidas = marcadas.Select(K).ToHashSet(StringComparer.Ordinal);
        var ps = a.Motor.Proponer().Where(p => pedidas.Contains(K(p))).ToList();
        return ps.Count == 0 ? CbanResult.Mal("Esas propuestas ya no aplican. Busque de nuevo.") : a.Motor.Confirmar(ps);
    }, ct);

    public Task<CbanResult> CruzarAsync(Guid id, long version, IReadOnlyList<Guid> renglones, string? clase, string? observacion, string? tercero = null, string? nit = null, CancellationToken ct = default)
        => OperarAsync(id, version, true, a => a.Motor.Cruzar(renglones, clase, observacion, tercero: tercero, nit: nit), ct);

    public Task<CbanResult> DeshacerAsync(Guid id, long version, Guid renglon, string motivo, CancellationToken ct = default)
        => OperarAsync(id, version, true, a => a.Motor.Deshacer(renglon, motivo), ct);

    public Task<CbanResult> ClasificarAsync(Guid id, long version, IReadOnlyList<Guid> renglones, string? clase, string? observacion, string? tercero, string? nit, CancellationToken ct = default)
        => OperarAsync(id, version, true, a =>
        {
            if (renglones.Count == 0) { return CbanResult.Mal("Marque por lo menos un rengl\u00f3n."); }
            // Todos o ninguno: si uno no se puede, no se guarda nada.
            foreach (var r in renglones) { var z = a.Motor.Clasificar(r, clase, observacion, tercero, nit); if (!z.Ok) { return z; } }
            return CbanResult.Bien(renglones.Count == 1 ? "Rengl\u00f3n clasificado." : $"{renglones.Count} renglones clasificados.");
        }, ct);

    public Task<CbanResult> RepartirAsync(Guid id, long version, IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal?>> valores, CancellationToken ct = default)
        => OperarAsync(id, version, true, a => a.Motor.Repartir(valores), ct);

    public async Task<CbanResult> AnotarRenglonAsync(Guid id, long version, Guid renglon, string? observacion, string? color, IReadOnlyDictionary<string, string> campos, CancellationToken ct = default)
    {
        var claves = await db.CbanCampos.AsNoTracking().Select(c => c.FieldKey).ToListAsync(ct);
        return await OperarAsync(id, version, true, a =>
        {
            var r = a.Conc.Renglones.FirstOrDefault(z => z.Id == renglon);
            if (r is null) { return CbanResult.Mal("Ese rengl\u00f3n ya no existe. Recargue la conciliaci\u00f3n."); }
            r.Observacion = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim() is var o && o.Length > 1000 ? o[..1000] : o;
            r.MarcaColor = color is "amarillo" or "verde" or "rojo" or "azul" ? color : null;
            var m = campos.Where(k => claves.Contains(k.Key) && !string.IsNullOrWhiteSpace(k.Value)).ToDictionary(k => k.Key, k => k.Value.Trim());
            r.CamposJson = m.Count == 0 ? null : JsonSerializer.Serialize(m);
            a.Motor.Anotar($"Cambi\u00f3 los datos del rengl\u00f3n {r.Numero}", null, r.Id);
            return CbanResult.Bien("Rengl\u00f3n guardado.");
        }, ct);
    }

    // ------------------------------------------ Comprobantes ------------------------------------------

    public Task<CbanResult> GuardarTasasAsync(Guid id, long version, IReadOnlyDictionary<DateOnly, decimal> tasas, CancellationToken ct = default)
        => OperarAsync(id, version, true, a => a.Motor.GuardarTasas(tasas), ct);

    public Task<CbanResult> ProponerAjustesAsync(Guid id, long version, CancellationToken ct = default)
        => OperarAsync(id, version, true, a => a.Motor.ProponerAjustes(a.Codigo), ct);

    public Task<CbanResult> RechazarComprobanteAsync(Guid id, long version, Guid comprobante, string motivo, CancellationToken ct = default)
        => OperarAsync(id, version, false, a => a.Motor.Rechazar(comprobante, motivo), ct); // el motor valida quien y en que estado

    public Task<CbanResult> ReversarComprobanteAsync(Guid id, long version, Guid comprobante, string motivo, CancellationToken ct = default)
        => ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Reversar(comprobante, motivo, a.Codigo), ct), ct);

    public async Task<(CbanResult Resultado, CbanArchivoSalida? Archivo)> ExportarComprobantesAsync(Guid id, long version, CancellationToken ct = default)
    {
        CbanArchivoSalida? salida = null;
        var r = await OperarAsync(id, version, false, a =>
        {
            var xs = a.Conc.Comprobantes.Where(z => z.Estado == CbanEstadoComprobante.Aprobado).OrderBy(z => z.Codigo).ToList();
            if (xs.Count == 0) { return CbanResult.Mal("No hay comprobantes aprobados por exportar."); }
            var z = a.Motor.MarcarExportados(xs.Select(q => q.Id).ToList());
            if (z.Ok) { salida = new($"Comprobantes_{a.Conc.Codigo}_{clock.GetUtcNow():yyyyMMddHHmm}.xlsx", Libro(a, xs)); }
            return z.Ok ? CbanResult.Bien(xs.Count == 1 ? "1 comprobante exportado." : $"{xs.Count} comprobantes exportados.") : z;
        }, ct);
        return (r, r.Ok ? salida : null);
    }

    private static byte[] Libro(Abierta a, IReadOnlyList<CbanComprobante> xs)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Comprobantes");
        string[] h = ["Comprobante", "Fecha", "Cuenta", "Nombre de la cuenta", "NIT", "Tercero", "Centro de costo", "Detalle", "D\u00e9bito", "Cr\u00e9dito"];
        for (var i = 0; i < h.Length; i++) { ws.Cell(1, i + 1).Value = h[i]; }
        ws.Row(1).Style.Font.Bold = true;
        var f = 1;
        foreach (var x in xs)
        {
            foreach (var l in x.Lineas.OrderBy(l => l.Orden))
            {
                f++;
                ws.Cell(f, 1).Value = x.Codigo;
                ws.Cell(f, 2).Value = x.Fecha.ToDateTime(TimeOnly.MinValue); ws.Cell(f, 2).Style.DateFormat.Format = "dd/mm/yyyy";
                ws.Cell(f, 3).SetValue(l.CuentaContable); ws.Cell(f, 4).SetValue(l.NombreCuenta);
                ws.Cell(f, 5).SetValue(l.Nit ?? ""); ws.Cell(f, 6).SetValue(l.Tercero ?? "");
                // El centro de costo aplica a cuentas de resultado (4, 5, 6 y 7).
                ws.Cell(f, 7).SetValue(l.CuentaContable[0] is '4' or '5' or '6' or '7' ? a.Cuenta.CentroCosto ?? "" : "");
                ws.Cell(f, 8).SetValue(x.Concepto);
                ws.Cell(f, 9).Value = l.Debito; ws.Cell(f, 10).Value = l.Credito;
            }
        }
        ws.Range(2, 9, Math.Max(2, f), 10).Style.NumberFormat.Format = "#,##0.00";
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(f, 200));
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public Task<CbanResult> ComprobarErpAsync(Guid id, long version, byte[] contenido, string nombre, string separador, CancellationToken ct = default) => OperarAsync(id, version, false, a =>
    {
        var (t, e) = CbanLector.Leer(contenido, nombre, CbanLado.Libros);
        if (t is null) { return CbanResult.Mal(e!); }
        (var filas, e) = CbanLector.FilasErp(t, separador);
        if (e is not null) { return CbanResult.Mal(e); }
        var (r, d) = a.Motor.Comprobar(nombre, filas);
        return !r.Ok ? r : CbanResult.Bien($"{d!.Iguales} iguales, {d.Distintos} con otro valor y {d.Faltan} que no est\u00e1n." + (d.NoAplican > 0 ? $" {d.NoAplican} no mueven esta cuenta." : ""));
    }, ct);

    // ------------------------------------------ Transiciones ------------------------------------------

    public Task<CbanResult> EnviarAsync(Guid id, long version, CancellationToken ct = default) => ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Enviar(), ct), ct);
    public Task<CbanResult> AprobarAsync(Guid id, long version, CancellationToken ct = default) => ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Aprobar(), ct), ct);
    public Task<CbanResult> DevolverAsync(Guid id, long version, string motivo, CancellationToken ct = default) => ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Devolver(motivo), ct), ct);
    public Task<CbanResult> SuspenderAsync(Guid id, long version, string motivo, CancellationToken ct = default) => OperarAsync(id, version, false, a => a.Motor.Suspender(motivo), ct);
    public Task<CbanResult> ReanudarAsync(Guid id, long version, CancellationToken ct = default) => OperarAsync(id, version, false, a => a.Motor.Reanudar(), ct);
    public Task<CbanResult> AnularAsync(Guid id, long version, string motivo, CancellationToken ct = default) => ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Anular(motivo), ct), ct);

    public async Task<CbanResult> ReasignarAsync(Guid id, long version, Guid persona, string motivo, CancellationToken ct = default)
    {
        var p = (await CbanConfigService.PersonasAsync(db, ct)).FirstOrDefault(u => u.Id == persona);
        return p is null ? CbanResult.Mal("Elija una persona activa.") : await ConTareaAsync(id, OperarAsync(id, version, false, a => a.Motor.Reasignar(persona, p.Nombre, motivo), ct), ct);
    }

    public Task<CbanResult> CerrarAsync(Guid id, long version, CancellationToken ct = default) => OperarAsync(id, version, false, async a =>
    {
        var r = a.Motor.Cerrar();
        if (!r.Ok) { return r; }
        // El mes siguiente nace o se actualiza en la misma transaccion.
        var sig = await SiguienteAsync(a, ct);
        if (sig is null)
        {
            var n = await NacerAsync(a.Cuenta, a.Conc.Periodo.AddMonths(1), a.Conc, ct);
            return CbanResult.Bien($"{r.Mensaje} Se cre\u00f3 {n.Codigo}.", n.Id);
        }
        var s = sig.Motor.Sincronizar(a.Conc);
        sig.Conc.UpdatedAt = clock.GetUtcNow();
        return s.Ok ? CbanResult.Bien($"{r.Mensaje} {sig.Conc.Codigo} se actualiz\u00f3.", sig.Conc.Id) : s;
    }, ct);

    public Task<CbanResult> ReabrirAsync(Guid id, long version, string motivo, CancellationToken ct = default) => ConTareaAsync(id, OperarAsync(id, version, false, async a =>
    {
        var sig = await SiguienteAsync(a, ct);
        if (sig is not null) { sig.Conc.UpdatedAt = clock.GetUtcNow(); }
        return a.Motor.Reabrir(motivo, sig?.Motor);
    }, ct), ct);

    /// <summary>Con el cambio ya guardado, el tablero refleja el estado nuevo. Va aparte porque la tarea tiene su propia transaccion.</summary>
    private async Task<CbanResult> ConTareaAsync(Guid id, Task<CbanResult> op, CancellationToken ct)
    {
        var r = await op;
        return r.Ok && tareas is not null && await tareas.SincronizarAsync(id, ct) is string aviso ? r with { Mensaje = $"{r.Mensaje} {aviso}".Trim() } : r;
    }

    private async Task<Abierta?> SiguienteAsync(Abierta a, CancellationToken ct)
    {
        var per = a.Conc.Periodo.AddMonths(1);
        var id = await db.CbanConciliaciones.Where(c => c.CuentaId == a.Cuenta.Id && c.Periodo == per && c.Estado != CbanEstado.Anulada).Select(c => (Guid?)c.Id).FirstOrDefaultAsync(ct);
        return id is Guid g ? await CargarAsync(g, ct) : null;
    }

    // ------------------------------------------ Consignaciones sin dueno ------------------------------------------

    private IQueryable<CbanRenglon> SinDuenoQ() => db.CbanRenglones.Where(r => r.ClaseCodigo == CbanClases.SinIdentificar && r.Decision == null && r.Estado == CbanEstadoRenglon.EnAjuste
        && db.CbanComprobantes.Any(k => k.Id == r.ComprobanteId && (k.Estado == CbanEstadoComprobante.Exportado || k.Estado == CbanEstadoComprobante.Registrado)));

    public async Task<IReadOnlyList<CbanSinDuenoDto>> SinDuenoAsync(CancellationToken ct = default)
    {
        await CbanConfigService.SembrarAsync(db, tenant, ct);
        var plazo = (await db.CbanAjustes.AsNoTracking().FirstAsync(ct)).DiasConsignacionSinDueno;
        var hoy = await HoyAsync(ct);
        var rs = await SinDuenoQ().AsNoTracking().Include(r => r.Movimientos).Include(r => r.Conciliacion!).ThenInclude(c => c.Cuenta).ToListAsync(ct);
        return rs.Select(r =>
        {
            var m = r.Movimientos.First(z => z.Lado == CbanLado.Banco); var dias = hoy.DayNumber - m.Fecha.DayNumber;
            return new CbanSinDuenoDto(r.Id, r.ConciliacionId, r.Conciliacion!.Codigo, r.Conciliacion.Cuenta?.Banco ?? "", m.Fecha, m.Descripcion, CbanMotor.Dif(r), dias, r.EsperarHasta is DateOnly h ? hoy >= h : dias >= plazo);
        }).OrderByDescending(r => r.Dias).ToList();
    }

    public async Task<int> AvisarVencidasAsync(CancellationToken ct = default)
    {
        if (tareas is null) { return 0; }
        var n = 0;
        foreach (var r in (await SinDuenoAsync(ct)).Where(r => r.Vencida)) { if (await tareas.PedirDecisionAsync(r, ct)) { n++; } }
        return n;
    }

    public async Task<CbanResult> DecidirSinDuenoAsync(Guid renglon, string decision, string? tercero, string? nit, string motivo, CancellationToken ct = default)
    {
        var r = await DecidirAsync(renglon, decision, tercero, nit, motivo, ct);
        if (r.Ok && tareas is not null) { await tareas.CerrarDecisionAsync(renglon, motivo, ct); }
        return r;
    }

    private async Task<CbanResult> DecidirAsync(Guid renglon, string decision, string? tercero, string? nit, string motivo, CancellationToken ct)
    {
        if (decision is not ("cliente" or "ingreso" or "esperar")) { return CbanResult.Mal("Elija qu\u00e9 se hace."); }
        if (string.IsNullOrWhiteSpace(motivo)) { return CbanResult.Mal("Escriba el motivo."); }
        if (decision == "cliente" && string.IsNullOrWhiteSpace(tercero)) { return CbanResult.Mal("Escriba el cliente que hizo la consignaci\u00f3n."); }
        await using var tx = await db.BeginTransactionAsync(ct);
        var r = await SinDuenoQ().Include(z => z.Movimientos).FirstOrDefaultAsync(z => z.Id == renglon, ct);
        if (r is null) { return CbanResult.Mal("Esa consignaci\u00f3n ya se decidi\u00f3."); }
        var origen = await db.CbanConciliaciones.Include(c => c.Cuenta).FirstAsync(c => c.Id == r.ConciliacionId, ct);
        var yo = await CbanConfigService.YoAsync(db, tenant, ct);
        var cuenta = origen.Cuenta!;
        if (yo is null || (yo != cuenta.RevisorTenantUserId && yo != cuenta.AprobadorTenantUserId)) { return CbanResult.Mal("Lo decide el contador o el representante de la cuenta."); }
        var ahora = clock.GetUtcNow();
        void Anota(CbanConciliacion c, string texto) => db.CbanBitacoras.Add(new() { TenantId = c.TenantId, ConciliacionId = c.Id, RenglonId = c.Id == r.ConciliacionId ? r.Id : null, TenantUserId = yo, Fecha = ahora, Texto = texto, Motivo = motivo.Trim() });
        if (decision == "esperar")
        {
            r.EsperarHasta = (await HoyAsync(ct)).AddDays(30);
            Anota(origen, $"Decidi\u00f3 esperar 30 d\u00edas m\u00e1s por el rengl\u00f3n {r.Numero}");
            return await GuardarAsync(tx, CbanResult.Bien("Se vuelve a avisar en 30 d\u00edas."), ct);
        }
        var abierta = await db.CbanConciliaciones.Where(c => c.CuentaId == cuenta.Id && (c.Estado == CbanEstado.SinArchivos || c.Estado == CbanEstado.EnProceso || c.Estado == CbanEstado.Devuelta)).OrderByDescending(c => c.Periodo).FirstOrDefaultAsync(ct);
        if (abierta is null) { return CbanResult.Mal("No hay un mes abierto en esta cuenta para el comprobante. Cree primero la conciliaci\u00f3n del mes."); }
        // La consignacion pudo registrarse en pesos con la tasa de su dia: se cancela por lo que quedo en 280595.
        var original = await db.CbanComprobantes.Include(k => k.Lineas).FirstAsync(k => k.Id == r.ComprobanteId, ct);
        var clase = await db.CbanClases.FirstAsync(k => k.Codigo == CbanClases.SinIdentificar, ct);
        var v = CbanMotor.Dif(r);
        if (cuenta.Tipo == CbanTipoCuenta.Dolares)
        {
            var f = r.Movimientos.First(m => m.Lado == CbanLado.Banco).Fecha;
            v = Math.Round(v * await db.CbanTasas.Where(t => t.ConciliacionId == r.ConciliacionId && t.Fecha == f).Select(t => t.Valor).FirstAsync(ct), 2, MidpointRounding.AwayFromZero);
        }
        var linea = original.Lineas.FirstOrDefault(l => l.CuentaContable == clase.CuentaContable) ?? original.Lineas.First(l => l.CuentaContable != cuenta.CuentaContable);
        var aj = await db.CbanAjustes.FirstAsync(ct);
        var (cta, nombre) = CbanCatalogo.CuentaDe(aj, decision == "cliente" ? CbanCatalogo.IdentificadaCliente : CbanCatalogo.IdentificadaIngreso);
        var a = new CbanComprobante { TenantId = origen.TenantId, ConciliacionId = abierta.Id, Codigo = $"AJ-{++aj.ConsecutivoComprobante:0000}", Concepto = "Consignaci\u00f3n identificada", Fecha = abierta.Periodo.AddMonths(1).AddDays(-1), Motivo = motivo.Trim(), DecideRenglonId = r.Id };
        CbanComprobanteLinea L(int o, string c, string n, string? t, string? ni, decimal d, decimal k) => new() { TenantId = origen.TenantId, ComprobanteId = a.Id, Orden = o, CuentaContable = c, NombreCuenta = n, Tercero = t, Nit = ni, Debito = d, Credito = k };
        a.Lineas.Add(L(1, linea.CuentaContable, linea.NombreCuenta, linea.Tercero, linea.Nit, v, 0));
        a.Lineas.Add(L(2, cta, nombre, decision == "cliente" ? tercero!.Trim() : cuenta.Banco, decision == "cliente" ? nit?.Trim() : cuenta.Nit, 0, v));
        db.CbanComprobantes.Add(a);
        r.Decision = decision;
        abierta.UpdatedAt = ahora;
        Anota(origen, $"Decidi\u00f3 sobre el rengl\u00f3n {r.Numero}: {(decision == "cliente" ? "ya se sabe de qui\u00e9n es" : "va a otros ingresos")}");
        Anota(abierta, $"Propuso {a.Codigo} por la consignaci\u00f3n {r.Numero} de {origen.Codigo}");
        return await GuardarAsync(tx, CbanResult.Bien($"{a.Codigo} propuesto en {abierta.Codigo}."), ct);
    }

    // ------------------------------------------ Base ------------------------------------------

    private sealed record Abierta(CbanConciliacion Conc, CbanCuenta Cuenta, IReadOnlyList<CbanClase> Clases, CbanAjustes Ajustes, CbanMotor Motor, Guid? Yo)
    {
        public string Codigo() => $"AJ-{++Ajustes.ConsecutivoComprobante:0000}";
    }

    /// <summary>
    /// Carga el agregado por partes, una consulta por tabla: con Include en una sola, los renglones se multiplicarian por
    /// los comprobantes. EF une las colecciones de lo que sigue. Quien solo consulta no guarda.
    /// </summary>
    private async Task<CbanConciliacion?> AgregadoAsync(Guid id, CancellationToken ct)
    {
        var c = await db.CbanConciliaciones.Include(z => z.Cuenta).FirstOrDefaultAsync(z => z.Id == id, ct);
        if (c is null) { return null; }
        await db.CbanRenglones.Where(z => z.ConciliacionId == id).LoadAsync(ct);
        await db.CbanMovimientos.Where(z => z.ConciliacionId == id).LoadAsync(ct);
        await db.CbanArchivos.Where(z => z.ConciliacionId == id).LoadAsync(ct);
        await db.CbanComprobantes.Where(z => z.ConciliacionId == id).LoadAsync(ct);
        await db.CbanComprobanteLineas.Where(l => db.CbanComprobantes.Any(k => k.Id == l.ComprobanteId && k.ConciliacionId == id)).LoadAsync(ct);
        await db.CbanTasas.Where(z => z.ConciliacionId == id).LoadAsync(ct);
        return c;
    }

    private async Task<Abierta?> CargarAsync(Guid id, CancellationToken ct)
    {
        await CbanConfigService.SembrarAsync(db, tenant, ct);
        var c = await AgregadoAsync(id, ct);
        if (c?.Cuenta is null) { return null; }
        var clases = await db.CbanClases.AsNoTracking().ToListAsync(ct);
        var ajustes = await db.CbanAjustes.FirstAsync(ct);
        var yo = await CbanConfigService.YoAsync(db, tenant, ct);
        return new(c, c.Cuenta, clases, ajustes, new CbanMotor(new(c, c.Cuenta, clases, await db.CbanReglas.AsNoTracking().ToListAsync(ct), ajustes, yo, clock.GetUtcNow())), yo);
    }

    private Task<CbanResult> OperarAsync(Guid id, long version, bool trabajo, Func<Abierta, CbanResult> op, CancellationToken ct, bool guardar = true)
        => OperarAsync(id, version, trabajo, a => Task.FromResult(op(a)), ct, guardar);

    /// <summary><paramref name="trabajo"/>: solo mientras se pueda editar, y quien la toca queda anotado (no podra revisarla).</summary>
    private async Task<CbanResult> OperarAsync(Guid id, long version, bool trabajo, Func<Abierta, Task<CbanResult>> op, CancellationToken ct, bool guardar = true)
    {
        await using var tx = await db.BeginTransactionAsync(ct);
        var a = await CargarAsync(id, ct);
        if (a is null) { return CbanResult.Mal("La conciliaci\u00f3n ya no existe."); }
        if (a.Conc.Version != version) { return CbanResult.Mal(CambioOtro); }
        if (trabajo)
        {
            if (!a.Motor.EsEditable) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(a.Conc.Estado)} y no se puede cambiar."); }
            a.Motor.RegistrarMano(a.Yo);
        }
        var r = await op(a);
        if (!r.Ok || !guardar) { return r; }
        // El interceptor sube la Version solo si cambia la fila de la raiz: se toca siempre.
        a.Conc.UpdatedAt = clock.GetUtcNow();
        return await GuardarAsync(tx, r, ct);
    }

    private async Task<CbanResult> GuardarAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, CbanResult r, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return r; }
        catch (DbUpdateConcurrencyException) { return CbanResult.Mal(CambioOtro); }
    }

    private async Task<Dictionary<Guid, string>> NombresAsync(CancellationToken ct)
        => (await db.TenantUsers.AsNoTracking().Join(db.PlatformUsers, u => u.PlatformUserId, p => p.Id, (u, p) => new { u.Id, p.DisplayName, p.Email }).ToListAsync(ct))
            .ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.DisplayName) ? u.Email : u.DisplayName);

    private async Task<DateOnly> HoyAsync(CancellationToken ct)
    {
        var id = await db.Tenants.AsNoTracking().Where(t => t.Id == tenant.TenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(id) ? "America/Bogota" : id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { tz = TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT"); }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), tz).DateTime);
    }
}
