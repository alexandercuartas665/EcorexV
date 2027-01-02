using System.Globalization;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Una cifra de la hoja de datos. <paramref name="Leido"/>: lectura automatica que espera a una persona.</summary>
public sealed record PtCifraHojaDto(PtCifra Clave, string Nombre, decimal? Valor, string Fuente, string? Por, DateTimeOffset? En, decimal? Leido, int? Confianza)
{
    /// <summary>De donde salio la lectura que espera.</summary>
    public string? FuenteLeida { get; init; }
}

public sealed record PtPaqueteDto(Guid Id, int Numero, int Concepto, bool Vigente, string? Motivo, string Archivo, string Por, DateTimeOffset En, Pt1125Totales Totales);

/// <summary>Todo lo que alimenta la declaracion informativa de un encargo.</summary>
public sealed record PtDeclaracionDto(IReadOnlyList<PtCifraHojaDto> Cifras, bool? Casilla87, bool Casilla87DelCliente, bool? Casilla88, DateTimeOffset? ConfirmadaEn, string? ConfirmadaPor,
    IReadOnlyList<PtChequeoDto> Reglas, IReadOnlyList<Pt1125Registro> Registros, Pt1125Totales Totales, IReadOnlyList<string> SinAnalisis, IReadOnlyList<PtPaqueteDto> Paquetes, int SiguienteEnvio = 1)
{
    public int Incumplen => Reglas.Count(r => r.Estado == PtChequeoEstado.Incumple);
}

public partial interface IPtEncargosService
{
    Task<PtDeclaracionDto?> DeclaracionAsync(Guid id, CancellationToken ct = default);
    /// <summary>Corrige una cifra de la hoja de datos. Exige decir de donde sale (RN-PT-80).</summary>
    Task<PtResult> GuardarCifraHojaAsync(Guid id, long version, PtCifra cifra, string? valor, string? fuente, CancellationToken ct = default);
    /// <summary>Una persona valida o descarta una lectura con confianza baja (RN-PT-45).</summary>
    Task<PtResult> ResolverLecturaAsync(Guid id, long version, PtCifra cifra, bool validar, CancellationToken ct = default);
    /// <summary>Casillas 87 (reestructuracion) y 88 (costos compartidos). Null: sin responder.</summary>
    Task<PtResult> ResponderCasillaAsync(Guid id, long version, int casilla, bool? respuesta, CancellationToken ct = default);
    /// <summary>El vinculado no tiene identificacion fiscal: documento 43. Sin motivo no se acepta.</summary>
    Task<PtResult> DeclararSinIdAsync(Guid id, long version, Guid vinculadoId, string? motivo, CancellationToken ct = default);
    /// <summary>La firma da por buena la matriz. Con avisos abiertos exige explicarlos.</summary>
    Task<PtResult> ConfirmarMatrizAsync(Guid id, long version, string? explicacion, CancellationToken ct = default);
    /// <param name="concepto">1 inicial, 2 reemplazo.</param>
    /// <param name="numeroEnvio">Consecutivo del ano entre todos los formatos que envia el declarante.</param>
    Task<PtResult> GenerarPaqueteAsync(Guid id, long version, int concepto, int numeroEnvio, CancellationToken ct = default);
    /// <summary>Revisa un XML del formato 1125 contra el anexo y la matriz vigente. No lo guarda.</summary>
    Task<IReadOnlyList<PtChequeoDto>> RevisarXmlAsync(Guid id, string nombre, byte[] archivo, CancellationToken ct = default);
    /// <summary>XML de un paquete; null si no existe o si quien lo pide no tiene un rol de la firma.</summary>
    Task<FileStorageStream?> PaqueteArchivoAsync(Guid paqueteId, CancellationToken ct = default);
}

public sealed partial class PtEncargosService
{
    private const string FuenteFirma = "Estimado de la firma";

    public static readonly IReadOnlyDictionary<PtCifra, string> Cifras = new Dictionary<PtCifra, string>
    {
        [PtCifra.Ingresos] = "Ingresos brutos",
        [PtCifra.Costos] = "Costos y gastos operacionales",
        [PtCifra.Patrimonio] = "Patrimonio bruto a 31 de diciembre",
        [PtCifra.EgresosVinculados] = "Egresos con vinculados seg\u00fan los estados financieros",
    };

    // ============================================== Lectura ==============================================

    public async Task<PtDeclaracionDto?> DeclaracionAsync(Guid id, CancellationToken ct = default)
    {
        if (await FotoAsync(id, ct) is not { } f) { return null; }
        var (e, reglas, cas87, delCliente, hoja, alertas) = f;
        var rs = f.Registros();
        var huella = Pt1125.Huella(rs);
        var paquetes = await db.PtPaquetes1125.AsNoTracking().Where(p => p.EncargoId == id).OrderByDescending(p => p.Numero).ToListAsync(ct);
        return new PtDeclaracionDto(
            Cifras.Select(c =>
            {
                var x = hoja.FirstOrDefault(h => h.Clave == c.Key);
                // El patrimonio y los ingresos viven en el encargo, que es con lo que se calcula la sujecion.
                var valor = c.Key switch { PtCifra.Patrimonio => e.Patrimonio, PtCifra.Ingresos => e.Ingresos, _ => x?.Valor };
                // El cuadre (V2) usa la del cliente mientras la firma no haya aceptado su matriz o corregido la cifra: se muestra esa misma.
                if (c.Key == PtCifra.EgresosVinculados && f.EgresosEeff is decimal suya && suya != valor)
                {
                    return new PtCifraHojaDto(c.Key, c.Value, suya, $"{f.FuenteEeff}, sin validar por la firma", null, null, x?.Estado == PtCifraEstado.PorValidar ? x.ValorLeido : null, x?.Confianza) { FuenteLeida = x?.FuenteLeida };
                }
                return new PtCifraHojaDto(c.Key, c.Value, valor, x is { Fuente.Length: > 0 } ? x.Fuente : valor is null ? "Sin dato" : FuenteFirma, x?.ValidadaPor, x?.ValidadaEn,
                    x?.Estado == PtCifraEstado.PorValidar ? x.ValorLeido : null, x?.Confianza)
                { FuenteLeida = x?.FuenteLeida };
            }).ToList(),
            cas87, delCliente, e.CostosCompartidos, e.MatrizConfirmadaEn, e.MatrizConfirmadaPor,
            Reglas(f, rs), rs, Pt1125.Totales(rs), Pt1125.SinAnalisis(f.Analisis),
            paquetes.Select(p => new PtPaqueteDto(p.Id, p.Numero, p.Concepto, p.Estado == PtPaqueteEstado.Generado && p.Huella == huella,
                p.Estado == PtPaqueteEstado.Generado && p.Huella == huella ? null : Motivo(p, p.Numero == paquetes[0].Numero ? rs : null), p.NombreXml, p.GeneradoPor, p.GeneradoEn,
                new Pt1125Totales(p.Registros, p.TotalIngresos, p.TotalEgresos, p.TotalOtras, p.TotalInformacion, p.SaldoRecibidos, p.SaldoOtorgados))).ToList(),
            (await EnviosUsadosAsync(e.ClienteId, ct)).DefaultIfEmpty().Max() + 1);
    }

    /// <summary>Por que un paquete dejo de valer y cuando; en el ultimo, tambien que dice el y que dice hoy la matriz.</summary>
    private static string Motivo(PtPaquete1125 p, IReadOnlyList<Pt1125Registro>? hoy)
    {
        var m = $"{(p.DesactualizadoEn is DateTimeOffset d ? $"Dej\u00f3 de valer el {PtZona.LocalConHora(d):dd/MM/yyyy HH:mm}: " : "")}{p.MotivoDesactualizado ?? "Cambi\u00f3 un dato que usa el paquete"}";
        if (hoy is null) { return m; }
        var ds = Pt1125.Diferencias(p.TablaJson, hoy);
        return ds.Count == 0 ? $"{m}. Los datos de hoy son otra vez los de este paquete; genere uno nuevo para presentarlo"
            : $"{m}. Frente a la matriz de hoy: {string.Join("; ", ds.Take(3))}{(ds.Count > 3 ? $"; y {ds.Count - 3} diferencia(s) m\u00e1s" : "")}";
    }

    /// <summary>Numeros de envio que el cliente ya uso este ano en sus paquetes, en cualquiera de sus encargos. El ano y el numero son el final del nombre del XML.</summary>
    private async Task<IReadOnlyList<int>> EnviosUsadosAsync(Guid clienteId, CancellationToken ct)
    {
        var ano = reloj.Hoy().Year.ToString(CultureInfo.InvariantCulture);
        var nombres = await db.PtPaquetes1125.AsNoTracking().Where(p => db.PtEncargos.Any(e => e.Id == p.EncargoId && e.ClienteId == clienteId)).Select(p => p.NombreXml).ToListAsync(ct);
        return nombres.Where(n => n.Length >= 16 && n[^16..^12] == ano).Select(n => int.Parse(n[^12..^4], CultureInfo.InvariantCulture)).ToList();
    }

    private static List<PtChequeoDto> Reglas(Foto f, IReadOnlyList<Pt1125Registro> rs)
    {
        var (e, reglas) = (f.E, f.Reglas);
        var r = Pt1125.Chequear(e, rs, f.Alertas, reglas.CodigosPais, f.Analisis).ToList();
        if (f.Rechazo is { } x && Rechazo(x, rs).Errores.Where(z => z.Pendiente).ToList() is { Count: > 0 } faltan)
        {
            r.Insert(0, new PtChequeoDto("DIAN", "Errores del XML que rechaz\u00f3 la DIAN", PtChequeoEstado.Incumple, $"{faltan.Count} por corregir: {string.Join("; ", faltan.Take(3).Select(z => $"{z.Celda}: {z.Texto}"))}"));
        }
        if (!reglas.Version1125.Split([' ', '.', ',', '(', ')', 'v', 'V'], StringSplitOptions.RemoveEmptyEntries).Contains("13"))
        {
            r.Insert(0, new PtChequeoDto("Versi\u00f3n", "Versi\u00f3n del formato 1125 del a\u00f1o", PtChequeoEstado.Incumple, $"Los par\u00e1metros del AG {e.AnioGravable} dicen \"{reglas.Version1125}\" y el sistema arma la versi\u00f3n {Pt1125.Version}"));
        }
        return r;
    }

    private sealed record Foto(PtEncargo E, PtReglas Reglas, bool? Casilla87, bool DelCliente, IReadOnlyList<PtEncargoCifra> Hoja, IReadOnlyList<PtMatAlerta> Alertas)
    {
        public IReadOnlyList<PtAnalizado> Analisis { get; init; } = [];
        /// <summary>Egresos con vinculados con que se hizo el cuadre.</summary>
        public decimal? EgresosEeff { get; init; }
        public string FuenteEeff { get; init; } = "";
        /// <summary>Respuesta con que la DIAN rechazo el XML, mientras no se publique otro.</summary>
        public PtRespuestaDian? Rechazo { get; init; }
        public IReadOnlyList<Pt1125Registro> Registros() => Pt1125.Registros(E, Casilla87, Reglas.CodigosPais, Analisis, Reglas.Analisis);
    }

    /// <summary>El encargo con su matriz, sin rastreo, y lo que dicen el cliente y la hoja de datos.</summary>
    private async Task<Foto?> FotoAsync(Guid id, CancellationToken ct)
    {
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return null; }
        e.Vinculados = await db.PtEncargoVinculados.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        e.Operaciones = await db.PtEncargoOperaciones.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        var hoja = await db.PtEncargoCifras.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        var formularios = await db.PtFormularios.AsNoTracking().Where(x => x.EncargoId == id && (x.Clave == PtForm.F1 || x.Clave == PtForm.MAT)).ToListAsync(ct);
        var suya = PtPaquetes.Casilla87(formularios);
        var cruce = PtMatrizReglas.Cruce(formularios, hoja);
        return new Foto(e, reglas, suya ?? e.Reestructuracion, suya is not null, hoja,
            PtMatrizReglas.Validar(PtMatrizReglas.Filas(e), cruce, delCliente: false, reglas.Control(e)))
        {
            EgresosEeff = cruce.EgresosEeff,
            FuenteEeff = PtMatrizReglas.Fuente(formularios.FirstOrDefault(x => x.Clave == PtForm.MAT) is { } mat ? PtFormReglas.Leer(mat.DatosJson)[PtMatrizReglas.CifrasArchivo] as System.Text.Json.Nodes.JsonObject : null,
                "egresosVinc", cruce.EgresosEeff ?? 0).Fuente,
            Analisis = PtAnalisisReglas.Todos(e, await db.PtAnalisisEconomicos.AsNoTracking().Include(a => a.Comparables).ThenInclude(c => c.Cambios).Where(a => a.EncargoId == id).ToListAsync(ct), hoja, reglas.Analisis.Minimo),
            Rechazo = await UltimoRechazoAsync(e, ct),
        };
    }

    // ============================================== Hoja de datos ==============================================

    public async Task<PtResult> GuardarCifraHojaAsync(Guid id, long version, PtCifra cifra, string? valor, string? fuente, CancellationToken ct = default)
    {
        if (!Cifras.TryGetValue(cifra, out var nombre)) { return PtResult.Mal("Cifra desconocida."); }
        if (!TryPesos(valor, out var n) || n == 0) { return PtResult.Mal("Escriba un valor en pesos mayor que cero, sin decimales"); }
        if (Clip(fuente, 300) is not string f) { return PtResult.Mal("Escriba de d\u00f3nde sale la cifra (RN-PT-80)"); }
        var fila = await db.PtEncargoCifras.FirstOrDefaultAsync(x => x.EncargoId == id && x.Clave == cifra, ct);
        return await CapturaAsync(id, version, (e, _) => PonerCifra(e, ref fila, cifra, n, f) is string antes
            ? Cambio.Con($"Hoja de datos, {nombre}: {antes} -> {Pesos(n)}. Fuente: {f}") : Cambio.Nada, ct, alGuardar: (_, yo) => Firmar(fila!, yo));
    }

    public async Task<PtResult> ResolverLecturaAsync(Guid id, long version, PtCifra cifra, bool validar, CancellationToken ct = default)
    {
        var fila = await db.PtEncargoCifras.FirstOrDefaultAsync(x => x.EncargoId == id && x.Clave == cifra, ct);
        if (fila is not { Estado: PtCifraEstado.PorValidar, ValorLeido: decimal leido }) { return PtResult.Mal("Esa cifra no tiene una lectura por validar"); }
        var nombre = Cifras[cifra];
        return await CapturaAsync(id, version, (e, _) =>
        {
            if (validar) { PonerCifra(e, ref fila, cifra, leido, fila!.FuenteLeida ?? fila.Fuente); }
            (fila!.Estado, fila.ValorLeido, fila.FuenteLeida) = (PtCifraEstado.Validada, null, null);
            return Cambio.Con(validar ? $"Hoja de datos, {nombre}: lectura de {Pesos(leido)} validada por una persona (RN-PT-45)"
                : $"Hoja de datos, {nombre}: lectura de {Pesos(leido)} descartada; sigue el valor que ten\u00eda (RN-PT-45)");
        }, ct, alGuardar: (_, yo) => { if (validar) { Firmar(fila!, yo); } });
    }

    private void Firmar(PtEncargoCifra fila, PtYoDto yo) => (fila.ValidadaPor, fila.ValidadaEn) = (yo.Nombre, reloj.Ahora());

    /// <summary>Devuelve el valor anterior en texto; null si no cambio nada.</summary>
    private string? PonerCifra(PtEncargo e, ref PtEncargoCifra? fila, PtCifra cifra, decimal n, string fuente)
    {
        var antes = cifra switch { PtCifra.Patrimonio => e.Patrimonio, PtCifra.Ingresos => e.Ingresos, _ => fila?.Valor };
        if (antes == n && fila?.Fuente == fuente && fila.Estado == PtCifraEstado.Validada) { return null; }
        fila = PtPaquetes.PonerCifra(db, e, fila, cifra, n, fuente, null);
        if (cifra == PtCifra.EgresosVinculados) { (e.MatrizConfirmadaEn, e.MatrizConfirmadaPor) = (null, null); }
        return antes is decimal a ? Pesos(a) : "sin dato";
    }

    // ============================================== Respuestas y confirmacion ==============================================

    public async Task<PtResult> ResponderCasillaAsync(Guid id, long version, int casilla, bool? respuesta, CancellationToken ct = default)
    {
        if (casilla is not (87 or 88)) { return PtResult.Mal("Casilla desconocida."); }
        if (casilla == 87 && await FotoAsync(id, ct) is { DelCliente: true }) { return PtResult.Mal("La casilla 87 sale del F1 aceptado: para cambiarla, reabra el F1"); }
        return await CapturaAsync(id, version, (e, _) =>
        {
            var antes = casilla == 87 ? e.Reestructuracion : e.CostosCompartidos;
            if (antes == respuesta) { return Cambio.Nada; }
            if (casilla == 87) { e.Reestructuracion = respuesta; } else { e.CostosCompartidos = respuesta; }
            return Cambio.Con($"Casilla {casilla}, {(casilla == 87 ? "reestructuraci\u00f3n en el a\u00f1o" : "acuerdo de costos compartidos")}: {(respuesta is bool b ? b ? "s\u00ed" : "no" : "sin responder")}");
        }, ct, calcula: false);
    }

    public Task<PtResult> DeclararSinIdAsync(Guid id, long version, Guid vinculadoId, string? motivo, CancellationToken ct = default)
    {
        PtEncargoVinculado? v = null;
        return CapturaAsync(id, version, (e, _) =>
        {
            v = e.Vinculados.FirstOrDefault(x => x.Id == vinculadoId);
            if (v is null) { return Cambio.Mal("Vinculado no encontrado."); }
            if (v.TipoVinculacion == 6) { return Cambio.Mal("Un vinculado de zona franca se identifica con su NIT: no usa el documento 43"); }
            if (v.TaxId is not null) { return Cambio.Mal("Ese vinculado ya tiene identificaci\u00f3n fiscal"); }
            if (Clip(motivo, 400) is not { Length: >= 10 } m) { return Cambio.Mal("Escriba por qu\u00e9 no tiene identificaci\u00f3n fiscal (m\u00ednimo 10 caracteres)"); }
            v.SinIdMotivo = m;
            Pt1125.Numerar(e);
            return Cambio.Con($"Vinculado {v.Nombre}: sin identificaci\u00f3n fiscal, documento 43 y n\u00famero {v.SinIdNumero}. Motivo: {m}");
        }, ct, calcula: false, alGuardar: (_, yo) => (v!.SinIdPor, v.SinIdEn) = (yo.Nombre, reloj.Ahora()));
    }

    public async Task<PtResult> ConfirmarMatrizAsync(Guid id, long version, string? explicacion, CancellationToken ct = default)
    {
        if (await FotoAsync(id, ct) is not { } f) { return PtResult.Mal("Encargo no encontrado."); }
        if (f.E.Operaciones.Count == 0) { return PtResult.Mal("La matriz no tiene operaciones"); }
        if (f.Alertas.Count(a => a.Alta) is > 0 and var n) { return PtResult.Mal($"La matriz tiene {n} error(es) por corregir antes de confirmarla"); }
        var m = Clip(explicacion, 500);
        if (f.Alertas.Count > 0 && m is not { Length: >= 10 }) { return PtResult.Mal($"Hay {f.Alertas.Count} aviso(s) abierto(s): explique por qu\u00e9 se acepta la matriz as\u00ed (m\u00ednimo 10 caracteres)"); }
        return await CapturaAsync(id, version, (_, _) => Cambio.Con("Matriz confirmada" + (m is null ? "" : $" con {f.Alertas.Count} aviso(s). Explicaci\u00f3n: {m}")), ct, calcula: false,
            alGuardar: (e, yo) => (e.MatrizConfirmadaEn, e.MatrizConfirmadaPor) = (reloj.Ahora(), yo.Nombre));
    }

    // ============================================== Paquete 1125 ==============================================

    public async Task<PtResult> GenerarPaqueteAsync(Guid id, long version, int concepto, int numeroEnvio, CancellationToken ct = default)
    {
        if (concepto is not (1 or 2)) { return PtResult.Mal("Escoja si el env\u00edo es inicial o de reemplazo"); }
        if (numeroEnvio is < 1 or > 99_999_999) { return PtResult.Mal("El n\u00famero de env\u00edo va de 1 a 99.999.999"); }
        if (!Puede(await YoAsync(ct), Captura)) { return PtResult.Mal("Solo el documentador o el gerente generan el paquete 1125"); }
        if (await FotoAsync(id, ct) is not { } f) { return PtResult.Mal("Encargo no encontrado."); }
        if (f.E.Derivado == PtDerivado.Correccion && concepto != 2) { return PtResult.Mal("Una correcci\u00f3n se env\u00eda con concepto 2, reemplazo (RN-PT-107)"); }
        if (f.E.Version != version) { return PtResult.Mal(Recargar); }
        if (PtEncargoTextos.SoloLectura(f.E.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(f.E.Estado).ToLower(Co)}: queda en solo consulta"); }
        var rs = f.Registros();
        if (Reglas(f, rs).Where(r => r.Estado == PtChequeoEstado.Incumple).ToList() is { Count: > 0 } mal)
        {
            return PtResult.Mal($"El paquete 1125 no se genera: {string.Join("; ", mal.Take(3).Select(r => $"{r.Codigo}, {r.Detalle}"))}{(mal.Count > 3 ? $"; y {mal.Count - 3} regla(s) m\u00e1s" : "")}");
        }
        if (f.E.MatrizConfirmadaEn is null) { return PtResult.Mal("El paquete 1125 no se genera: falta confirmar la matriz"); }
        var usados = await EnviosUsadosAsync(f.E.ClienteId, ct);
        if (usados.Contains(numeroEnvio)) { return PtResult.Mal($"El env\u00edo n.\u00ba {numeroEnvio} ya se us\u00f3 en este cliente: use el siguiente, {usados.Max() + 1}"); }
        var ahora = reloj.Ahora();
        var cabeza = new Pt1125Cabeza(concepto, numeroEnvio, PtZona.LocalConHora(ahora), f.E.AnioGravable, f.Reglas.Total1125PorPais);
        var (nombre, t) = (Pt1125.Nombre(cabeza), Pt1125.Totales(rs));
        var archivo = await archivos.SaveAsync(new FileStorageSaveRequest(PtFormulariosService.Modulo, id.ToString("N"), PtFormulariosService.RefUnica(), nombre, "application/xml", Pt1125.Xml(cabeza, rs)), ct);
        var anteriores = await db.PtPaquetes1125.Where(p => p.EncargoId == id).ToListAsync(ct);
        var p = new PtPaquete1125
        {
            EncargoId = id,
            Numero = anteriores.Select(x => x.Numero).DefaultIfEmpty().Max() + 1,
            Concepto = concepto,
            Huella = Pt1125.Huella(rs),
            Registros = t.Registros,
            TotalIngresos = t.Ingresos,
            TotalEgresos = t.Egresos,
            TotalOtras = t.Otras,
            TotalInformacion = t.Informacion,
            SaldoRecibidos = t.SaldoRecibidos,
            SaldoOtorgados = t.SaldoOtorgados,
            TablaJson = Pt1125.Json(rs),
            NombreXml = nombre,
            StoredFileId = archivo.Id,
            GeneradoEn = ahora,
        };
        PtResult r;
        try
        {
            r = await CapturaAsync(id, version, (e, _) =>
            {
                foreach (var x in anteriores.Where(x => x.Estado == PtPaqueteEstado.Generado)) { (x.Estado, x.DesactualizadoEn, x.MotivoDesactualizado) = (PtPaqueteEstado.Desactualizado, ahora, $"Lo reemplaza el paquete {p.Numero}"); }
                p.TenantId = e.TenantId;
                db.PtPaquetes1125.Add(p);
                // Si solo lleva declaracion informativa no guarda metodo (F-C3): empieza a elaborarse con el paquete.
                var pasa = e.Estado == PtEncargoEstado.ArranqueAprobado;
                if (pasa) { e.Estado = PtEncargoEstado.EnElaboracion; }
                return Cambio.Con($"Paquete 1125 n.\u00ba {p.Numero} generado: {t.Registros} registro(s), archivo {nombre}{(pasa ? ". El encargo pasa a En elaboraci\u00f3n" : "")}");
            }, ct, calcula: false, alGuardar: (_, yo) => p.GeneradoPor = yo.Nombre);
        }
        catch
        {
            await archivos.DeleteAsync(archivo.Id, CancellationToken.None);
            throw;
        }
        if (!r.Ok) { await archivos.DeleteAsync(archivo.Id, ct); }
        return r;
    }

    public async Task<IReadOnlyList<PtChequeoDto>> RevisarXmlAsync(Guid id, string nombre, byte[] archivo, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null || await FotoAsync(id, ct) is not { } f) { return []; }
        if (archivo.Length is 0 or > Pt1125Archivo.MaxBytes) { return [new("X01", "XML bien formado", PtChequeoEstado.Incumple, "El archivo est\u00e1 vac\u00edo o pasa de 10 MB")]; }
        return Pt1125Archivo.Revisar(archivo, nombre, f.Registros(), f.E.AnioGravable, f.Reglas.Total1125PorPais);
    }

    public async Task<FileStorageStream?> PaqueteArchivoAsync(Guid paqueteId, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null) { return null; }
        var p = await db.PtPaquetes1125.AsNoTracking().Where(x => x.Id == paqueteId).Select(x => new { x.StoredFileId, x.NombreXml }).FirstOrDefaultAsync(ct);
        return p?.StoredFileId is Guid sf && await archivos.OpenReadAsync(sf, ct) is { } f ? f with { FileName = p.NombreXml } : null;
    }
}

/// <summary>Lo que comparten la ficha de la firma y los formularios del cliente sobre la hoja de datos y el paquete. No guarda.</summary>
internal static class PtPaquetes
{
    /// <summary>Lo que respondio el cliente en el F1 ya aceptado.</summary>
    public static bool? Casilla87(IEnumerable<PtFormulario> formularios)
        => formularios.FirstOrDefault(f => f is { Clave: PtForm.F1, Estado: PtFormEstado.Aceptado }) is not { } f1 ? null
            : PtFormReglas.Texto(PtFormReglas.Leer(f1.DatosJson), "reestr") switch { "S\u00ed" => true, "No" => false, _ => null };

    /// <summary>Deja los analisis y la hoja de datos rastreados: los cambios sin guardar cuentan en el calculo.</summary>
    public static async Task CargarAnalisisAsync(IApplicationDbContext db, Guid encargoId, CancellationToken ct)
    {
        await db.PtAnalisisEconomicos.Include(a => a.Comparables).Where(a => a.EncargoId == encargoId).LoadAsync(ct);
        await db.PtEncargoCifras.Where(x => x.EncargoId == encargoId).LoadAsync(ct);
    }

    public static IReadOnlyList<PtAnalizado> Analizados(IApplicationDbContext db, PtEncargo e, PtReglas reglas)
        => PtAnalisisReglas.Todos(e, db.PtAnalisisEconomicos.Local.Where(a => a.EncargoId == e.Id), db.PtEncargoCifras.Local.Where(x => x.EncargoId == e.Id).ToList(), reglas.Analisis.Minimo);

    public static PtEncargoCifra PonerCifra(IApplicationDbContext db, PtEncargo e, PtEncargoCifra? fila, PtCifra cifra, decimal n, string fuente, Guid? archivoId)
    {
        if (fila is null) { db.PtEncargoCifras.Add(fila = new PtEncargoCifra { TenantId = e.TenantId, EncargoId = e.Id, Clave = cifra }); }
        (fila.Valor, fila.Fuente, fila.ArchivoId, fila.Estado, fila.ValorLeido, fila.Confianza, fila.FuenteLeida) = (n, fuente, archivoId, PtCifraEstado.Validada, null, null, null);
        if (cifra == PtCifra.Patrimonio) { e.Patrimonio = n; } else if (cifra == PtCifra.Ingresos) { e.Ingresos = n; }
        return fila;
    }

    /// <summary>RN-PT-81: si lo que se declara ya no es lo del paquete vigente, queda desactualizado. Devuelve el aviso.</summary>
    /// <param name="f1">El F1 que se esta guardando, si es el caso; los demas se leen.</param>
    public static async Task<string?> RevisarAsync(IApplicationDbContext db, PtEncargo e, PtReglas reglas, DateTimeOffset ahora, string motivo, CancellationToken ct, PtFormulario? f1 = null)
    {
        var p = await db.PtPaquetes1125.FirstOrDefaultAsync(x => x.EncargoId == e.Id && x.Estado == PtPaqueteEstado.Generado, ct);
        if (p is null) { return null; }
        f1 ??= await db.PtFormularios.AsNoTracking().FirstOrDefaultAsync(x => x.EncargoId == e.Id && x.Clave == PtForm.F1, ct);
        await CargarAnalisisAsync(db, e.Id, ct);
        if (Pt1125.Huella(Pt1125.Registros(e, (f1 is null ? null : Casilla87([f1])) ?? e.Reestructuracion, reglas.CodigosPais, Analizados(db, e, reglas), reglas.Analisis)) == p.Huella) { return null; }
        (p.Estado, p.DesactualizadoEn, p.MotivoDesactualizado) = (PtPaqueteEstado.Desactualizado, ahora, motivo.Length > 500 ? motivo[..500] : motivo);
        return $"El paquete 1125 n.\u00ba {p.Numero} queda desactualizado (RN-PT-81): genere uno nuevo";
    }
}
