using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>F-C3 tal como se guarda.</summary>
public sealed record PtMetodoDatos(string? Metodo, string? Pli, int Parte, IReadOnlyList<string?> Criterios, IReadOnlyDictionary<string, string> Descartes);

/// <summary>Un comparable tal como se escribe. <paramref name="Anios"/>: "2023: 4,1; 2024: 4,3"; si viene, manda sobre el valor.</summary>
public sealed record PtComparableDatos(string? Nombre, string? Valor, string? Anios, string? Fuente, DateOnly? FechaConsulta);

/// <summary>Un analisis en pantalla. <paramref name="Z"/> trae el registro guardado (null si nadie lo ha empezado) y lo calculado.</summary>
public sealed record PtAnalisisDto(PtAnalizado Z, string Titulo, IReadOnlyDictionary<Guid, string> Archivos);

public sealed record PtJncDto(Guid VinculadoId, string Nombre, string Pais, decimal Egresos, PtSoporteJnc? Soporte, string? Archivo, IReadOnlyList<string> Faltas);

public sealed record PtAnalisisEncargoDto(IReadOnlyList<PtAnalisisDto> Analisis, IReadOnlyList<PtConsultaExterna> Consultas, IReadOnlyList<PtJncDto> Jnc, PtOpcionesAnalisis Opciones, long Version)
{
    /// <summary>El ultimo paquete 1125 ya no vale, aunque el ajuste siga confirmado. Null: vale o no hay.</summary>
    public string? PaqueteViejo { get; init; }
    public bool PuedeCargar => !Opciones.ConsultaAntes || Consultas.Any(c => c.Estado == PtConsultaEstado.Aprobada);
}

public partial interface IPtEncargosService
{
    Task<PtAnalisisEncargoDto?> AnalisisAsync(Guid id, CancellationToken ct = default);
    /// <summary>F-C3 (RN-PT-60 y 61). Pasa el metodo y el indicador a las filas del tipo en la matriz.</summary>
    /// <param name="clave">El tipo de operacion; en un prestamo, tipo y operacion (<see cref="PtAnalisisReglas.Clave"/>).</param>
    Task<PtResult> GuardarMetodoAsync(Guid id, long version, string clave, PtMetodoDatos datos, CancellationToken ct = default);
    /// <param name="campo">ingresos, costos, costoVentas, activos, fuenteCifras, indicador, indicadorSoporte, ajustado, tiposAjuste, ajustesSoporte, plurianual, segmentado, bienBasico, politica, formula, fechaFijacion, fuentePrecio, sinPc, plazo, garantia, calificacion o solvencia.</param>
    Task<PtResult> GuardarAnalisisAsync(Guid id, long version, string clave, string campo, string? valor, CancellationToken ct = default);
    /// <summary>Vuelve al indicador que dan las cifras.</summary>
    Task<PtResult> UsarCalculadoAsync(Guid id, long version, string clave, CancellationToken ct = default);
    Task<PtResult> AgregarComparableAsync(Guid id, long version, string clave, PtComparableDatos datos, CancellationToken ct = default);
    Task<PtResult> CorregirComparableAsync(Guid id, long version, Guid comparableId, PtComparableDatos datos, CancellationToken ct = default);
    /// <summary>Rechaza o restaura un comparable. Las dos cosas exigen motivo y quedan en su historial (RN-PT-109).</summary>
    Task<PtResult> DecidirComparableAsync(Guid id, long version, Guid comparableId, bool aceptar, string? motivo, CancellationToken ct = default);
    /// <summary>Carga el Excel de una busqueda externa. La fuente y la fecha se usan donde el archivo no las traiga.</summary>
    Task<PtResult> CargarComparablesAsync(Guid id, long version, string clave, string nombre, byte[] archivo, string? fuente, DateOnly? fecha, CancellationToken ct = default);
    /// <summary>Una persona confirma el ajuste (casilla 86) o, en un prestamo, el resultado. El prestamo no lleva ajuste.</summary>
    Task<PtResult> ConfirmarAnalisisAsync(Guid id, long version, string clave, string? monto, string? soporte, CancellationToken ct = default);
    /// <param name="que">certificacion, estados u hojas (segmentacion, RN-PT-71); jnc con el id del vinculado en <paramref name="clave"/>.</param>
    Task<PtResult> AdjuntarAnalisisAsync(Guid id, long version, string clave, string que, string nombre, byte[] archivo, CancellationToken ct = default);
    /// <summary>C-EXT: el documentador o calidad piden autorizacion para consultar una fuente externa.</summary>
    Task<PtResult> PedirConsultaAsync(Guid id, long version, string? fuente, string? motivo, CancellationToken ct = default);
    /// <summary>C-EXT: decide el socio o el gerente; rechazar exige motivo.</summary>
    Task<PtResult> DecidirConsultaAsync(Guid id, long version, Guid consultaId, bool aprobar, string? motivo, CancellationToken ct = default);
    /// <param name="campo">funciones, activos, riesgos o costos.</param>
    Task<PtResult> GuardarJncAsync(Guid id, long version, Guid vinculadoId, string campo, string? valor, CancellationToken ct = default);
}

public sealed partial class PtEncargosService
{
    public const int MaxSoporte = 25 * 1024 * 1024;
    private const string DelAnalisis = "El m\u00e9todo y el indicador de este tipo salen de su F-C3: c\u00e1mbielos en An\u00e1lisis econ\u00f3mico";
    private static readonly PtRol[] PidenConsulta = [PtRol.Documentador, PtRol.Calidad];

    private bool Analizado(PtEncargo e, PtEncargoOperacion o) => db.PtAnalisisEconomicos.Local.Any(a => a.EncargoId == e.Id && a.Tipo == o.Tipo && a.MetodoEn is not null);

    private static string Titulo(PtEncargo e, PtAnalizado z) => PtEncargoTextos.Tipo(z.Tipo)
        + (z.EsPrestamo ? $" con {e.Vinculados.FirstOrDefault(v => v.Id == z.Operaciones[0].VinculadoId)?.Nombre ?? "-"}" : "");

    // ============================================== Lectura ==============================================

    public async Task<PtAnalisisEncargoDto?> AnalisisAsync(Guid id, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null || await FotoAsync(id, ct) is not { } f) { return null; }
        var archivosDe = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.Formulario == null).ToDictionaryAsync(a => a.Id, a => $"RI-{a.Numero:00} {a.Nombre}", ct);
        var consultas = await db.PtConsultasExternas.AsNoTracking().Where(c => c.EncargoId == id).OrderByDescending(c => c.Numero).ToListAsync(ct);
        var soportes = await db.PtSoportesJnc.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct);
        return new PtAnalisisEncargoDto(f.Analisis.Select(z => new PtAnalisisDto(z, Titulo(f.E, z), archivosDe)).ToList(), consultas, Jnc(f.E, f.Reglas, soportes, archivosDe), f.Reglas.Analisis, f.E.Version) { PaqueteViejo = await PaqueteViejoAsync(id, f, ct) };
    }

    /// <summary>Vinculados en jurisdiccion no cooperante con egresos: sin este soporte no se redacta el 3.1 del informe local.</summary>
    internal static IReadOnlyList<PtJncDto> Jnc(PtEncargo e, PtReglas reglas, IReadOnlyCollection<PtSoporteJnc> soportes, IReadOnlyDictionary<Guid, string> archivos)
        => e.Vinculados.Where(v => !v.IsDeleted && reglas.EsJnc(v.Pais)).OrderBy(v => v.Orden)
            .Select(v => (V: v, Egresos: e.Operaciones.Where(o => !o.IsDeleted && o.VinculadoId == v.Id && PtSujecion.Tipo(o.Tipo)?.Naturaleza == PtNaturaleza.Egreso).Sum(o => o.Monto)))
            .Where(x => x.Egresos > 0)
            .Select(x =>
            {
                var s = soportes.FirstOrDefault(s => s.VinculadoId == x.V.Id);
                var faltas = new[] { (s?.Funciones, "las funciones"), (s?.Activos, "los activos"), (s?.Riesgos, "los riesgos"), (s?.Costos, "los costos y gastos"), (s?.ArchivoId?.ToString(), "el documento de soporte") }
                    .Where(y => string.IsNullOrWhiteSpace(y.Item1)).Select(y => y.Item2).ToList();
                return new PtJncDto(x.V.Id, x.V.Nombre, x.V.Pais, x.Egresos, s, s?.ArchivoId is Guid a ? archivos.GetValueOrDefault(a) : null, faltas);
            }).ToList();

    // ============================================== Editar ==============================================

    /// <summary>Cambio sobre un analisis. La fila se crea con el primer dato; nada de esto vuelve a abrir la confirmacion de la matriz.</summary>
    private Task<PtResult> EnAnalisisAsync(Guid id, long version, string clave, Func<PtEncargo, PtAnalisis, PtAnalizado, Cambio> aplicar, CancellationToken ct, Action<PtEncargo, PtYoDto>? alGuardar = null)
        => EditarAsync(id, version, Captura, "Solo el documentador o el gerente trabajan el an\u00e1lisis econ\u00f3mico", false, (e, reglas) =>
        {
            if (PtPaquetes.Analizados(db, e, reglas).FirstOrDefault(z => z.Clave == clave) is not { } z) { return Cambio.Mal("Ese tipo ya no se documenta: vuelva a abrir el an\u00e1lisis"); }
            var a = z.Analisis;
            if (a is null) { db.PtAnalisisEconomicos.Add(a = new PtAnalisis { TenantId = e.TenantId, EncargoId = e.Id, Tipo = z.Tipo, OperacionId = z.EsPrestamo ? z.Operaciones[0].Id : null }); }
            var c = aplicar(e, a, z);
            return c.Texto is null ? c : Cambio.Con($"An\u00e1lisis, {Titulo(e, z)}: {c.Texto}");
        }, ct, alGuardar, matriz: false);

    private Task<PtResult> EnComparableAsync(Guid id, long version, Guid comparableId, Func<PtAnalisis, PtComparable, Cambio> aplicar, CancellationToken ct)
        => EditarAsync(id, version, Captura, "Solo el documentador o el gerente cambian los comparables", false, (e, _) =>
        {
            var a = db.PtAnalisisEconomicos.Local.FirstOrDefault(a => a.EncargoId == e.Id && a.Comparables.Any(c => c.Id == comparableId));
            return a is null ? Cambio.Mal("Comparable no encontrado.") : aplicar(a, a.Comparables.First(c => c.Id == comparableId));
        }, ct, matriz: false);

    public Task<PtResult> GuardarMetodoAsync(Guid id, long version, string clave, PtMetodoDatos d, CancellationToken ct = default)
    {
        PtAnalisis? fila = null;
        return EnAnalisisAsync(id, version, clave, (e, a, z) =>
        {
            if (z.EsPrestamo) { return Cambio.Mal("Un pr\u00e9stamo se analiza siempre con PC sobre la tasa de inter\u00e9s"); }
            var pli = Clip(d.Pli, 10);
            var cs = Enumerable.Range(0, 4).Select(i => Clip(d.Criterios.ElementAtOrDefault(i), 4000)).ToList();
            var ds = PtEncargoTextos.Metodos.Keys.Where(k => k != d.Metodo).Select(k => (k, V: Clip(d.Descartes.GetValueOrDefault(k), 1000))).Where(x => x.V is not null).ToDictionary(x => x.k, x => x.V!);
            if (PtAnalisisReglas.FaltaMetodo(d.Metodo, pli, cs, ds) is string falta) { return Cambio.Mal($"El F-C3 no se guarda: {falta}"); }
            if (pli is not null && !PtEncargoTextos.Indicadores.ContainsKey(pli)) { return Cambio.Mal("Indicador desconocido"); }
            if (d.Parte is not (1 or 2)) { return Cambio.Mal("Escoja la parte analizada (casilla 85)"); }
            fila = a;
            (a.Metodo, a.Pli, a.Parte) = (d.Metodo, pli, d.Parte);
            (a.CriterioHechos, a.CriterioInformacion, a.CriterioComparabilidad, a.CriterioAjustes) = (cs[0], cs[1], cs[2], cs[3]);
            a.DescartesJson = JsonSerializer.Serialize(ds);
            a.MetodoEn = reloj.Ahora();
            // Con el arranque ya aprobado, guardar el metodo es empezar a elaborar.
            var pasa = e.Estado == PtEncargoEstado.ArranqueAprobado;
            if (pasa) { e.Estado = PtEncargoEstado.EnElaboracion; }
            return Cambio.Con($"F-C3 guardado: {d.Metodo}{(pli is null ? "" : $" con {pli}")}, parte analizada {(d.Parte == 1 ? "Colombia" : "exterior")}; descartados {string.Join(", ", ds.Keys)}{(pasa ? ". El encargo pasa a En elaboraci\u00f3n" : "")}");
        }, ct, (_, yo) => fila!.MetodoPor = yo.Nombre);
    }

    public Task<PtResult> GuardarAnalisisAsync(Guid id, long version, string clave, string campo, string? valor, CancellationToken ct = default)
        => EnAnalisisAsync(id, version, clave, (_, a, z) =>
        {
            var s = Clip(valor, 1000);
            var prestamo = campo is "plazo" or "garantia" or "calificacion" or "solvencia";
            if (prestamo != z.EsPrestamo) { return Cambio.Mal(prestamo ? "Ese dato es de los pr\u00e9stamos" : "Ese dato no aplica a un pr\u00e9stamo"); }

            Cambio Texto(string? antes, Action<string?> poner, string nombre)
            {
                if (antes == s) { return Cambio.Nada; }
                poner(s);
                return Cambio.Con($"{nombre} = {(s is null ? "sin dato" : s.Length > 200 ? s[..200] + "..." : s)}");
            }
            Cambio Cifra(decimal? antes, Action<decimal?> poner, string nombre)
            {
                decimal? n = null;
                if (s is not null) { if (!TryPesos(s, out var x)) { return Cambio.Mal("Escriba el valor en pesos, sin decimales"); } n = x; }
                if (antes == n) { return Cambio.Nada; }
                poner(n);
                return Cambio.Con($"{nombre} = {(n is decimal d ? Pesos(d) : "sin dato")}");
            }
            Cambio Numero(decimal? antes, Action<decimal?> poner, string nombre)
            {
                decimal? n = null;
                if (s is not null) { if (!PtAnalisisReglas.TryNumero(s, out var x)) { return Cambio.Mal("Escriba un n\u00famero, por ejemplo 7,15"); } n = x; }
                if (antes == n) { return Cambio.Nada; }
                poner(n);
                return Cambio.Con($"{nombre} = {(n is decimal d ? d.ToString("0.####", Co) : "sin dato")}");
            }
            Cambio Marca(bool antes, Action<bool> poner, string nombre)
            {
                var n = s == "true";
                if (antes == n) { return Cambio.Nada; }
                poner(n);
                return Cambio.Con($"{nombre} = {(n ? "s\u00ed" : "no")}");
            }
            switch (campo)
            {
                case "ingresos": return Cifra(a.Ingresos, x => a.Ingresos = x, "ingresos de la parte analizada");
                case "costos": return Cifra(a.Costos, x => a.Costos = x, "costos y gastos de la parte analizada");
                case "costoVentas": return Cifra(a.CostoVentas, x => a.CostoVentas = x, "costo de ventas de la parte analizada");
                case "activos": return Cifra(a.Activos, x => a.Activos = x, "activos de la parte analizada");
                case "fuenteCifras": return Texto(a.FuenteCifras, x => a.FuenteCifras = x, "fuente de las cifras");
                case "indicador": return Numero(a.Indicador, x => a.Indicador = x, a.Metodo == "PC" ? "precio pactado" : "indicador de la parte analizada");
                case "indicadorSoporte": return Texto(a.IndicadorSoporte, x => a.IndicadorSoporte = x, "de d\u00f3nde sale el indicador");
                case "ajustado": return Numero(a.IndicadorAjustado, x => a.IndicadorAjustado = x, "indicador despu\u00e9s de los ajustes de comparabilidad");
                case "tiposAjuste":
                    var ks = (s ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToList();
                    if (ks.Any(k => !int.TryParse(k, NumberStyles.None, CultureInfo.InvariantCulture, out var t) || !PtAnalisisReglas.TiposAjuste.ContainsKey(t))) { return Cambio.Mal("Tipo de ajuste desconocido (casilla 77)"); }
                    s = ks.Count == 0 ? null : string.Join(",", ks.Order(StringComparer.Ordinal));
                    return Texto(a.TiposAjuste, x => a.TiposAjuste = x, "tipos de ajuste (casilla 77)");
                case "ajustesSoporte": return Texto(a.AjustesSoporte, x => a.AjustesSoporte = x, "soporte de los ajustes de comparabilidad");
                case "plurianual": return Texto(a.PlurianualMotivo, x => a.PlurianualMotivo = x, "motivo de usar varios a\u00f1os");
                case "segmentado": return Marca(a.Segmentado, x => a.Segmentado = x, "informaci\u00f3n financiera segmentada (casilla 76)");
                case "bienBasico": return Marca(a.BienBasico, x => a.BienBasico = x, "bien b\u00e1sico (commodity)");
                case "politica": return Texto(a.PoliticaPrecio, x => a.PoliticaPrecio = x, "pol\u00edtica de precio");
                case "formula": return Texto(a.FormulaPrecio, x => a.FormulaPrecio = x, "f\u00f3rmula del precio");
                case "sinPc": return Texto(a.MotivoSinPc, x => a.MotivoSinPc = x, "por qu\u00e9 no se usa PC");
                case "fechaFijacion":
                    DateOnly? f = null;
                    if (s is not null) { if (!DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var x)) { return Cambio.Mal("Escoja la fecha en que se fij\u00f3 el precio"); } f = x; }
                    if (a.FechaFijacion == f) { return Cambio.Nada; }
                    a.FechaFijacion = f;
                    return Cambio.Con($"fecha de fijaci\u00f3n del precio = {(f is DateOnly y ? y.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "sin dato")}");
                case "fuentePrecio":
                    PtFuentePrecio? fp = Enum.TryParse<PtFuentePrecio>(s, out var p) && Enum.IsDefined(p) ? p : null;
                    if (a.FuentePrecio == fp) { return Cambio.Nada; }
                    a.FuentePrecio = fp;
                    return Cambio.Con($"fuente del precio = {(fp is null ? "sin dato" : FuentePrecio(fp.Value))}");
                case "plazo":
                    int? meses = null;
                    if (s is not null) { if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var x) || x is < 1 or > 1200) { return Cambio.Mal("Escriba el plazo en meses, de 1 a 1.200"); } meses = x; }
                    if (a.PlazoMeses == meses) { return Cambio.Nada; }
                    a.PlazoMeses = meses;
                    return Cambio.Con($"plazo = {(meses is int m ? $"{m} meses" : "sin dato")}");
                case "garantia": return Texto(a.Garantia, x => a.Garantia = x, "garant\u00eda");
                case "solvencia": return Texto(a.Solvencia, x => a.Solvencia = x, "solvencia del deudor");
                case "calificacion":
                    if (s is not null && !PtAnalisisReglas.Calificaciones.Contains(s)) { return Cambio.Mal("Calificaci\u00f3n de riesgo desconocida"); }
                    return Texto(a.Calificacion, x => a.Calificacion = x, "calificaci\u00f3n de riesgo del deudor");
                default: return Cambio.Mal("Campo desconocido.");
            }
        }, ct);

    public static string FuentePrecio(PtFuentePrecio f) => f switch
    {
        PtFuentePrecio.BolsaOIndicePublico => "Bolsa o \u00edndice p\u00fablico",
        PtFuentePrecio.AvaluoTecnico => "Aval\u00fao t\u00e9cnico",
        _ => "Precio interno del grupo",
    };

    public Task<PtResult> UsarCalculadoAsync(Guid id, long version, string clave, CancellationToken ct = default)
        => EnAnalisisAsync(id, version, clave, (_, a, z) =>
        {
            if (z.R.Calculado is not decimal c) { return Cambio.Mal("Faltan cifras para calcular el indicador"); }
            if (a.Indicador is null) { return Cambio.Nada; }
            (a.Indicador, a.IndicadorSoporte) = (null, null);
            return Cambio.Con($"se usa el indicador que dan las cifras, {PtAnalisisReglas.N(c)} %");
        }, ct);

    // ============================================== Comparables ==============================================

    private (string? Error, string Nombre, decimal Valor, string? Anios, string? Fuente) Leer(PtComparableDatos d)
    {
        if (Clip(d.Nombre, 200) is not string nombre) { return ("Escriba el nombre del comparable", "", 0, null, null); }
        if (PtAnalisisReglas.LeerAnios(d.Anios) is not { } anios) { return ("Escriba los a\u00f1os as\u00ed: 2023: 4,1; 2024: 4,3", "", 0, null, null); }
        var valor = 0m;
        if (anios.Count > 0) { valor = PtAnalisisReglas.Promedio(anios.ToList()); }
        else if (!PtAnalisisReglas.TryNumero(d.Valor, out valor)) { return ("Escriba el valor del comparable, por ejemplo 7,15", "", 0, null, null); }
        if (d.FechaConsulta is DateOnly f && f > reloj.Hoy()) { return ("La fecha de consulta no puede ser futura", "", 0, null, null); }
        return (null, nombre, valor, anios.Count > 0 ? PtAnalisisReglas.TextoAnios(anios) : null, Clip(d.Fuente, 300));
    }

    private static string Descrito(PtComparable c) => $"{c.Nombre}, {c.Valor.ToString("0.####", Co)}{(c.Fuente is null || c.FechaConsulta is null ? ", sin fuente o sin fecha de consulta (RN-PT-65)" : $", {c.Fuente} ({c.FechaConsulta:dd/MM/yyyy})")}";

    public Task<PtResult> AgregarComparableAsync(Guid id, long version, string clave, PtComparableDatos datos, CancellationToken ct = default)
        => EnAnalisisAsync(id, version, clave, (e, a, _) =>
        {
            var (error, nombre, valor, anios, fuente) = Leer(datos);
            if (error is not null) { return Cambio.Mal(error); }
            if (a.Comparables.Any(c => PtMatrizExcel.Igual(c.Nombre, nombre))) { return Cambio.Mal($"{nombre} ya est\u00e1 en la lista"); }
            if (a.Comparables.Count >= PtComparablesExcel.MaxFilas) { return Cambio.Mal($"Un an\u00e1lisis admite hasta {PtComparablesExcel.MaxFilas} comparables"); }
            var c = new PtComparable { TenantId = e.TenantId, AnalisisId = a.Id, Orden = Siguiente(a.Comparables.Select(x => x.Orden)), Nombre = nombre, Valor = valor, Anios = anios, Fuente = fuente, FechaConsulta = datos.FechaConsulta };
            db.PtComparables.Add(c);
            return Cambio.Con($"comparable agregado: {Descrito(c)}");
        }, ct);

    public Task<PtResult> CorregirComparableAsync(Guid id, long version, Guid comparableId, PtComparableDatos datos, CancellationToken ct = default)
        => EnComparableAsync(id, version, comparableId, (a, c) =>
        {
            var (error, nombre, valor, anios, fuente) = Leer(datos);
            if (error is not null) { return Cambio.Mal(error); }
            if (a.Comparables.Any(x => x != c && PtMatrizExcel.Igual(x.Nombre, nombre))) { return Cambio.Mal($"{nombre} ya est\u00e1 en la lista"); }
            if ((c.Nombre, c.Valor, c.Anios, c.Fuente, c.FechaConsulta) == (nombre, valor, anios, fuente, datos.FechaConsulta)) { return Cambio.Nada; }
            var antes = Descrito(c);
            (c.Nombre, c.Valor, c.Anios, c.Fuente, c.FechaConsulta) = (nombre, valor, anios, fuente, datos.FechaConsulta);
            return Cambio.Con($"An\u00e1lisis, tipo {a.Tipo}: comparable corregido: {antes} -> {Descrito(c)}");
        }, ct);

    public async Task<PtResult> DecidirComparableAsync(Guid id, long version, Guid comparableId, bool aceptar, string? motivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        return await EnComparableAsync(id, version, comparableId, (a, c) =>
        {
            if (Clip(motivo, 500) is not string m) { return Cambio.Mal(aceptar ? "Escriba el motivo para restaurarlo (RN-PT-109)" : "Escriba el motivo del rechazo: queda en el historial"); }
            var nuevo = aceptar ? PtComparableEstado.Aceptado : PtComparableEstado.Rechazado;
            if (c.Estado == nuevo) { return Cambio.Nada; }
            c.Estado = nuevo;
            db.PtComparableCambios.Add(new PtComparableCambio { TenantId = c.TenantId, ComparableId = c.Id, Estado = nuevo, Motivo = m, Por = yo.Nombre, Fecha = reloj.Ahora() });
            return Cambio.Con($"An\u00e1lisis, tipo {a.Tipo}: comparable {c.Nombre} {(aceptar ? "restaurado (RN-PT-109)" : "rechazado")}. Motivo: {m}");
        }, ct);
    }

    public async Task<PtResult> CargarComparablesAsync(Guid id, long version, string clave, string nombre, byte[] archivo, string? fuente, DateOnly? fecha, CancellationToken ct = default)
    {
        if (await AnalisisAsync(id, ct) is not { } d) { return PtResult.Mal("Encargo no encontrado."); }
        if (!d.PuedeCargar) { return PtResult.Mal("Consulta externa sin autorizar (C-EXT): p\u00eddala en esta pesta\u00f1a; la deciden el socio o el gerente"); }
        if (fecha > reloj.Hoy()) { return PtResult.Mal("La fecha de consulta no puede ser futura"); }
        if (!nombre.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) { return PtResult.Mal("Cargue el resultado como Excel (.xlsx)"); }
        var (filas, errores) = PtComparablesExcel.Leer(archivo);
        if (errores.Count > 0) { return PtResult.Mal($"No se carg\u00f3 nada. {string.Join(". ", errores)}"); }
        return await ConArchivoAsync(id, version, $"comparables {clave}", nombre, archivo, (fila, alGuardar) => EnAnalisisAsync(id, version, clave, (e, a, _) =>
        {
            var nuevas = filas.Where(f => !a.Comparables.Any(c => PtMatrizExcel.Igual(c.Nombre, f.Nombre))).DistinctBy(f => f.Nombre.ToUpperInvariant()).ToList();
            if (nuevas.Count == 0) { return Cambio.Mal("Todos los comparables del archivo ya est\u00e1n en la lista"); }
            if (a.Comparables.Count + nuevas.Count > PtComparablesExcel.MaxFilas) { return Cambio.Mal($"Un an\u00e1lisis admite hasta {PtComparablesExcel.MaxFilas} comparables"); }
            var orden = Siguiente(a.Comparables.Select(x => x.Orden));
            foreach (var f in nuevas)
            {
                db.PtComparables.Add(new PtComparable { TenantId = e.TenantId, AnalisisId = a.Id, Orden = orden++, Nombre = f.Nombre, Valor = f.Valor, Anios = f.Anios, Fuente = f.Fuente ?? Clip(fuente, 300), FechaConsulta = f.Fecha ?? fecha, ArchivoId = fila.Id });
            }
            var saltados = filas.Count - nuevas.Count;
            return Cambio.Con($"{nuevas.Count} comparable(s) cargados de RI-{fila.Numero:00} {fila.Nombre}{(saltados > 0 ? $"; {saltados} ya estaba(n) en la lista" : "")}");
        }, ct, alGuardar), ct);
    }

    // ============================================== Confirmacion ==============================================

    public Task<PtResult> ConfirmarAnalisisAsync(Guid id, long version, string clave, string? monto, string? soporte, CancellationToken ct = default)
    {
        PtAnalisis? fila = null;
        return EnAnalisisAsync(id, version, clave, (_, a, z) =>
        {
            var r = z.R;
            if (r.Faltas.Count > 0) { return Cambio.Mal($"El an\u00e1lisis est\u00e1 incompleto: {string.Join("; ", r.Faltas)}"); }
            var s = Clip(soporte, 1000);
            var rango = r.Rango?.Texto ?? PtAnalisisReglas.N(r.Unico ?? 0);
            string texto;
            if (z.EsPrestamo)
            {
                if (r.Dentro == false && s is not { Length: >= 10 }) { return Cambio.Mal($"La tasa {PtAnalisisReglas.N(r.Comparado!.Value)} % est\u00e1 fuera del rango {rango}: escriba el sustento (m\u00ednimo 10 caracteres). El sistema no calcula ajuste"); }
                a.AjusteMonto = null;
                texto = $"resultado confirmado: tasa {PtAnalisisReglas.N(r.Comparado!.Value)} % {(r.Dentro == true ? "dentro" : "fuera")} del rango {rango}";
            }
            else
            {
                if (r.Dentro != false) { return Cambio.Mal("El resultado est\u00e1 dentro del rango: no hay ajuste que confirmar"); }
                if (!TryPesos(monto, out var n)) { return Cambio.Mal("Escriba el ajuste en pesos, sin decimales; si no hay ajuste, 0"); }
                if (r.Tope is decimal tope && n > tope) { return Cambio.Mal($"El ajuste no puede superar los egresos con vinculados del tipo, {Pesos(tope)} (RN-PT-69)"); }
                if ((r.Propuesto is null || n != r.Propuesto || n == 0) && s is not { Length: >= 10 })
                {
                    return Cambio.Mal(r.Propuesto is null ? "Este caso no tiene f\u00f3rmula: explique c\u00f3mo se calcul\u00f3 el ajuste (m\u00ednimo 10 caracteres)"
                        : n == 0 ? "Resultado fuera del rango sin ajuste: explique por qu\u00e9 (m\u00ednimo 10 caracteres)" : $"La cifra es distinta de la propuesta ({Pesos(r.Propuesto.Value)}): explique por qu\u00e9 (m\u00ednimo 10 caracteres)");
                }
                a.AjusteMonto = n;
                texto = $"ajuste a la mediana confirmado en {Pesos(n)} (casilla 86); resultado {PtAnalisisReglas.N(r.Comparado!.Value)} fuera del rango {rango}{(r.Propuesto is decimal p && p != n ? $", propuesto {Pesos(p)}" : "")}";
            }
            fila = a;
            (a.ConfirmadoSoporte, a.ConfirmadoHuella, a.ConfirmadoEn) = (s, r.Huella, reloj.Ahora());
            return Cambio.Con(texto + (s is null ? "" : $". Soporte: {s}"));
        }, ct, (_, yo) => fila!.ConfirmadoPor = yo.Nombre);
    }

    // ============================================== Archivos de la firma ==============================================

    /// <summary>Guarda un archivo de la firma en el expediente junto con el cambio que lo usa. Si el cambio no pasa, el archivo se borra.</summary>
    private async Task<PtResult> ConArchivoAsync(Guid id, long version, string campo, string nombre, byte[] bytes, Func<PtArchivo, Action<PtEncargo, PtYoDto>, Task<PtResult>> cambio, CancellationToken ct)
    {
        nombre = Path.GetFileName((nombre ?? string.Empty).Replace('\\', '/')).Trim();
        if (nombre.Length is 0 or > 200) { return PtResult.Mal("El nombre del archivo debe tener entre 1 y 200 caracteres"); }
        if (bytes.Length is 0 or > MaxSoporte) { return PtResult.Mal($"El archivo est\u00e1 vac\u00edo o pasa de {MaxSoporte / 1024 / 1024} MB"); }
        if (!Puede(await YoAsync(ct), Captura)) { return PtResult.Mal("Solo el documentador o el gerente cargan soportes del an\u00e1lisis"); }
        if (await db.PtEncargos.AsNoTracking().Where(e => e.Id == id).Select(e => new { e.Version, e.AnioGravable }).FirstOrDefaultAsync(ct) is not { } e) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        var tipos = PtTiposArchivo.Lista(await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == e.AnioGravable).Select(p => p.TiposArchivo).FirstOrDefaultAsync(ct));
        if (PtTiposArchivo.Rechazo(nombre, campo.StartsWith("comparables", StringComparison.Ordinal) ? ["xlsx"] : tipos) is string no) { return PtResult.Mal(no); }
        if (PtTiposArchivo.EsPrograma(bytes)) { return PtResult.Mal("El contenido es el de un programa o un script: no se recibe"); }
        if (nombre.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && PtTiposArchivo.ProgramaEnZip(new MemoryStream(bytes)) is string dentro) { return PtResult.Mal($"El .zip trae un ejecutable o un script (\"{dentro}\"): qu\u00edtelo y vuelva a cargarlo"); }

        var previos = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id).Select(a => new { a.Numero, a.VersionArchivo, a.Formulario, a.Campo }).ToListAsync(ct);
        var mismo = previos.Where(a => a.Formulario is null && a.Campo == campo).MaxBy(a => a.VersionArchivo);
        var guardado = await archivos.SaveAsync(new FileStorageSaveRequest(PtFormulariosService.Modulo, id.ToString("N"), PtFormulariosService.RefUnica(), nombre, PtFormulariosService.TipoDe(nombre), bytes), ct);
        var fila = new PtArchivo
        {
            EncargoId = id,
            Numero = mismo?.Numero ?? previos.Select(a => a.Numero).DefaultIfEmpty().Max() + 1,
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Campo = campo,
            Nombre = nombre,
            Bytes = bytes.Length,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)),
            StoredFileId = guardado.Id,
            Fecha = reloj.Ahora(),
        };
        PtResult r;
        try
        {
            r = await cambio(fila, (enc, yo) =>
            {
                (fila.TenantId, fila.PorNombre, fila.PorUserId) = (enc.TenantId, yo.Nombre, yo.UserId);
                db.PtArchivos.Add(fila);
            });
        }
        catch
        {
            await archivos.DeleteAsync(guardado.Id, CancellationToken.None);
            throw;
        }
        if (!r.Ok) { await archivos.DeleteAsync(guardado.Id, ct); }
        return r;
    }

    public Task<PtResult> AdjuntarAnalisisAsync(Guid id, long version, string clave, string que, string nombre, byte[] archivo, CancellationToken ct = default)
    {
        string Carga(PtArchivo f) => $"RI-{f.Numero:00} v{f.VersionArchivo} {f.Nombre}, SHA-256 {f.Sha256[..8]}";
        if (que == "jnc")
        {
            return !Guid.TryParse(clave, out var vid) ? Task.FromResult(PtResult.Mal("Vinculado no encontrado."))
                : ConArchivoAsync(id, version, $"jnc {vid:N}", nombre, archivo, (f, g) => EnJncAsync(id, version, vid, (s, v) => { s.ArchivoId = f.Id; return Cambio.Con($"Soporte JNC de {v.Nombre}: {Carga(f)}"); }, ct, g), ct);
        }
        if (que is not ("certificacion" or "estados" or "hojas")) { return Task.FromResult(PtResult.Mal("Soporte desconocido.")); }
        return ConArchivoAsync(id, version, $"{que} {clave}", nombre, archivo, (f, g) => EnAnalisisAsync(id, version, clave, (_, a, z) =>
        {
            if (z.EsPrestamo || !a.Segmentado) { return Cambio.Mal("Marque primero que la informaci\u00f3n financiera est\u00e1 segmentada"); }
            switch (que)
            {
                case "certificacion": a.SegCertificacionId = f.Id; break;
                case "estados": a.SegEstadosId = f.Id; break;
                default: a.SegHojasId = f.Id; break;
            }
            return Cambio.Con($"segmentaci\u00f3n, {(que switch { "certificacion" => "certificaci\u00f3n", "estados" => "estados financieros segmentados", _ => "hojas de trabajo" })}: {Carga(f)}");
        }, ct, g), ct);
    }

    // ============================================== Jurisdicciones no cooperantes ==============================================

    private async Task<PtResult> EnJncAsync(Guid id, long version, Guid vinculadoId, Func<PtSoporteJnc, PtEncargoVinculado, Cambio> aplicar, CancellationToken ct, Action<PtEncargo, PtYoDto>? alGuardar = null)
    {
        var fila = await db.PtSoportesJnc.FirstOrDefaultAsync(s => s.EncargoId == id && s.VinculadoId == vinculadoId, ct);
        return await EditarAsync(id, version, Captura, "Solo el documentador o el gerente documentan las operaciones con JNC", false, (e, reglas) =>
        {
            if (e.Vinculados.FirstOrDefault(v => v.Id == vinculadoId && !v.IsDeleted) is not { } v || !reglas.EsJnc(v.Pais)) { return Cambio.Mal("Ese vinculado no est\u00e1 en una jurisdicci\u00f3n no cooperante"); }
            if (fila is null) { db.PtSoportesJnc.Add(fila = new PtSoporteJnc { TenantId = e.TenantId, EncargoId = e.Id, VinculadoId = vinculadoId }); }
            return aplicar(fila, v);
        }, ct, alGuardar, matriz: false);
    }

    public Task<PtResult> GuardarJncAsync(Guid id, long version, Guid vinculadoId, string campo, string? valor, CancellationToken ct = default)
        => EnJncAsync(id, version, vinculadoId, (s, v) =>
        {
            var t = Clip(valor, 2000);
            var antes = campo switch { "funciones" => s.Funciones, "activos" => s.Activos, "riesgos" => s.Riesgos, "costos" => s.Costos, _ => null };
            if (campo is not ("funciones" or "activos" or "riesgos" or "costos")) { return Cambio.Mal("Campo desconocido."); }
            if (antes == t) { return Cambio.Nada; }
            switch (campo)
            {
                case "funciones": s.Funciones = t; break;
                case "activos": s.Activos = t; break;
                case "riesgos": s.Riesgos = t; break;
                default: s.Costos = t; break;
            }
            return Cambio.Con($"Soporte JNC de {v.Nombre}, {campo} (RN-PT-74): {(t is null ? "sin dato" : t.Length > 200 ? t[..200] + "..." : t)}");
        }, ct);

    // ============================================== C-EXT ==============================================

    public async Task<PtResult> PedirConsultaAsync(Guid id, long version, string? fuente, string? motivo, CancellationToken ct = default)
    {
        var numero = (await db.PtConsultasExternas.Where(c => c.EncargoId == id).MaxAsync(c => (int?)c.Numero, ct) ?? 0) + 1;
        PtConsultaExterna? fila = null;
        return await EditarAsync(id, version, PidenConsulta, "La consulta externa la piden el documentador o calidad", false, (e, _) =>
        {
            if (Clip(fuente, 200) is not string f) { return Cambio.Mal("Escriba qu\u00e9 fuente externa se va a consultar"); }
            if (Clip(motivo, 500) is not string m) { return Cambio.Mal("Escriba para qu\u00e9 se necesita la consulta"); }
            db.PtConsultasExternas.Add(fila = new PtConsultaExterna { TenantId = e.TenantId, EncargoId = e.Id, Numero = numero, Fuente = f, Motivo = m, PedidaEn = reloj.Ahora() });
            return Cambio.Con($"C-EXT n.\u00ba {numero} pedida: {f}. Motivo: {m}");
        }, ct, (e, yo) =>
        {
            (fila!.PedidaPor, fila.PedidaPorUserId) = (yo.Nombre, yo.UserId);
            foreach (var u in new[] { e.GerenteId, e.SocioId }.OfType<Guid>().Distinct()) { db.Notifications.Add(PtTareas.Aviso(e, u, $"{e.Codigo}: consulta externa por autorizar", $"{yo.Nombre} pide consultar {fila.Fuente}. {fila.Motivo}")); }
        }, matriz: false);
    }

    public async Task<PtResult> DecidirConsultaAsync(Guid id, long version, Guid consultaId, bool aprobar, string? motivo, CancellationToken ct = default)
    {
        var fila = await db.PtConsultasExternas.FirstOrDefaultAsync(c => c.Id == consultaId && c.EncargoId == id, ct);
        return await EditarAsync(id, version, Gestion, "La consulta externa la autorizan el socio o el gerente", false, (_, _) =>
        {
            if (fila is null) { return Cambio.Mal("Consulta no encontrada."); }
            if (fila.Estado != PtConsultaEstado.Pedida) { return Cambio.Mal("Esa consulta ya se decidi\u00f3"); }
            var m = Clip(motivo, 500);
            if (!aprobar && m is null) { return Cambio.Mal("Escriba el motivo del rechazo"); }
            (fila.Estado, fila.MotivoDecision, fila.DecididaEn) = (aprobar ? PtConsultaEstado.Aprobada : PtConsultaEstado.Rechazada, m, reloj.Ahora());
            return Cambio.Con($"C-EXT n.\u00ba {fila.Numero} {(aprobar ? "aprobada" : "rechazada")}: {fila.Fuente}{(m is null ? "" : $". Motivo: {m}")}");
        }, ct, (_, yo) => fila!.DecididaPor = yo.Nombre, matriz: false);
    }
}
