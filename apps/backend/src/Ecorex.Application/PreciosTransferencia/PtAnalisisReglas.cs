using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Rango intercuartil del DUR 1.2.2.2.4.5, con sus pasos.</summary>
public sealed record PtRango(IReadOnlyList<decimal> Valores, decimal Q1, decimal Mediana, decimal Q3, IReadOnlyList<string> Pasos)
{
    public decimal Minimo => Valores[0];
    public decimal Maximo => Valores[^1];
    public bool Contiene(decimal v) => v >= Q1 && v <= Q3;
    public string Texto => $"[{PtAnalisisReglas.N(Q1)} ; {PtAnalisisReglas.N(Q3)}]";
}

/// <summary>Cifras que usa el analisis, ya resueltas contra la hoja de datos.</summary>
public sealed record PtBaseAnalisis(decimal? Ingresos, decimal? Costos, decimal? CostoVentas, decimal? Activos, bool DeLaHoja);

public enum PtAnalisisEstado { Incompleto, PorConfirmar, Desactualizado, Completo }

/// <summary>Lo que el sistema calcula de un analisis. <paramref name="Faltas"/> impide darlo por completo; <paramref name="Avisos"/>, no.</summary>
public sealed record PtAnalisisResultado(PtAnalisisEstado Estado, IReadOnlyList<string> Faltas, IReadOnlyList<string> Avisos)
{
    public int Aceptados { get; init; }
    public PtRango? Rango { get; init; }
    /// <summary>Con PC y un solo comparable no hay rango: va en la casilla 75.</summary>
    public decimal? Unico { get; init; }
    public PtBaseAnalisis Base { get; init; } = new(null, null, null, null, false);
    public decimal? Calculado { get; init; }
    /// <summary>El indicador que manda: el escrito y, si no hay, el calculado.</summary>
    public decimal? Indicador { get; init; }
    /// <summary>El que se compara con el rango: despues de los ajustes de comparabilidad.</summary>
    public decimal? Comparado { get; init; }
    public bool? Dentro { get; init; }
    /// <summary>Ajuste propuesto en pesos. Null: no hay formula y lo escribe una persona.</summary>
    public decimal? Propuesto { get; init; }
    public string? Formula { get; init; }
    /// <summary>Egresos con vinculados del tipo; el ajuste no los supera (RN-PT-69). Null: es un ingreso.</summary>
    public decimal? Tope { get; init; }
    public string Huella { get; init; } = string.Empty;
    /// <summary>La confirmacion corresponde a las cifras de hoy.</summary>
    public bool Confirmado { get; init; }
    public bool Completo => Estado == PtAnalisisEstado.Completo;
}

/// <summary>Un analisis con su resultado y las operaciones que cubre.</summary>
public sealed record PtAnalizado(string Clave, string Tipo, IReadOnlyList<PtEncargoOperacion> Operaciones, PtAnalisis? Analisis, PtAnalisisResultado R)
{
    public bool EsPrestamo => PtSujecion.Tipo(Tipo)?.EsPrestamo == true;
}

/// <summary>Opciones del ano sobre el analisis, todas por validar con la firma.</summary>
/// <param name="Minimo">Comparables aceptados que exige un analisis.</param>
/// <param name="ConsultaAntes">Cargar el archivo de una busqueda externa exige la autorizacion C-EXT.</param>
/// <param name="AjusteRepartido">La casilla 86 se reparte entre las filas del tipo, segun su monto; si no, va toda en la mayor.</param>
/// <param name="RangoPrestamos">Los prestamos llevan en el XML su rango de tasas (casillas 76 a 85).</param>
/// <param name="MetodoBajoTope">Las operaciones de un tipo bajo el tope llevan metodo e indicador (casillas 69 y 70).</param>
public sealed record PtOpcionesAnalisis(int Minimo = PtAnalisisReglas.MinimoBase, bool ConsultaAntes = true, bool AjusteRepartido = false, bool RangoPrestamos = false, bool MetodoBajoTope = true)
{
    public static PtOpcionesAnalisis De(PtParametroAnio p) => new(p.MinimoComparables ?? PtAnalisisReglas.MinimoBase, p.ConsultaAntesDeCargar ?? true, p.AjusteRepartido ?? false, p.RangoPrestamos1125 ?? false, p.MetodoBajoTope1125 ?? true);
}

/// <summary>Reglas del analisis economico. Calculo puro: no toca la base de datos.</summary>
public static class PtAnalisisReglas
{
    public const int MinimoBase = 2;
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public static readonly IReadOnlyList<(string Clave, string Nombre)> Criterios =
    [
        ("hechos", "Hechos y circunstancias de la operaci\u00f3n"), ("informacion", "Informaci\u00f3n disponible"),
        ("comparabilidad", "Grado de comparabilidad"), ("ajustes", "Confiabilidad de los ajustes"),
    ];

    public static readonly IReadOnlyDictionary<string, string> DescartesTipo = new Dictionary<string, string>
    {
        ["PC"] = "No hay precios de operaciones comparables no controladas con el mismo bien y las mismas condiciones.",
        ["PR"] = "La compa\u00f1\u00eda no revende los bienes sin transformarlos; no aplica el margen de reventa.",
        ["CA"] = "No hay informaci\u00f3n confiable de costos de los comparables para medir el margen sobre costos directos.",
        ["PU"] = "Ninguna de las partes aporta intangibles \u00fanicos ni hay operaciones altamente integradas.",
        ["TU"] = "Hay informaci\u00f3n de comparables m\u00e1s directa que el margen operacional a nivel de transacci\u00f3n.",
    };

    /// <summary>Casilla 77.</summary>
    public static readonly IReadOnlyDictionary<int, string> TiposAjuste = new Dictionary<int, string>
    {
        [1] = "Ajuste de capital",
        [2] = "Ajuste por capacidad ociosa",
        [3] = "Ajuste por diferencia en las pr\u00e1cticas contables",
        [4] = "Ajuste por riesgo pa\u00eds",
        [5] = "Ajuste por tasa de cambio",
        [6] = "Ajuste por tasa de inflaci\u00f3n",
        [7] = "Ajuste por tasa de inter\u00e9s",
        [8] = "Ajuste por t\u00e9rminos contractuales",
        [9] = "Ajuste a cero",
        [0] = "Ajustes econ\u00f3micos extraordinarios, otros",
    };

    public static readonly IReadOnlyList<string> Calificaciones = ["AAA a A", "BBB", "BB", "B o inferior", "Sin calificaci\u00f3n"];

    /// <summary>Tope de un indicador, precio o tasa: 16 enteros es la columna; mas que esto es un error de captura.</summary>
    public const decimal MaxValor = 999_999_999_999m;

    /// <summary>Numero con signo y hasta 4 decimales: "7,15", "-3.5" o "1.234,56".</summary>
    public static bool TryNumero(string? s, out decimal n)
    {
        var t = (s ?? string.Empty).Trim();
        if (t.Contains(',', StringComparison.Ordinal)) { t = t.Replace(".", "", StringComparison.Ordinal).Replace(',', '.'); }
        if (!decimal.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Math.Abs(n) > MaxValor) { n = 0; return false; }
        n = Math.Round(n, 4, MidpointRounding.AwayFromZero);
        return true;
    }

    public static decimal Promedio(IReadOnlyCollection<(int Anio, decimal Valor)> xs) => Math.Round(xs.Average(x => x.Valor), 4, MidpointRounding.AwayFromZero);
    public static string TextoAnios(IEnumerable<(int Anio, decimal Valor)> xs) => string.Join(';', xs.OrderBy(x => x.Anio).Select(x => $"{x.Anio}={x.Valor.ToString("0.####", CultureInfo.InvariantCulture)}"));

    /// <summary>"2023: 4,1; 2024: 4,3". Null: no se entiende.</summary>
    public static IReadOnlyList<(int Anio, decimal Valor)>? LeerAnios(string? s)
    {
        var r = new List<(int, decimal)>();
        foreach (var p in (s ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var x = p.Split([':', '='], 2, StringSplitOptions.TrimEntries);
            if (x.Length != 2 || !int.TryParse(x[0], NumberStyles.None, CultureInfo.InvariantCulture, out var a) || a is < 1990 or > 2100 || !TryNumero(x[1], out var v) || r.Any(y => y.Item1 == a) || r.Count == 10) { return null; }
            r.Add((a, v));
        }
        return r;
    }

    /// <summary>Con dos decimales, o hasta cuatro si los tiene: el mismo formato en pantalla, pasos, mensajes e informe.</summary>
    public static string N(decimal v) => v.ToString("#,##0.00##", Co);

    // ============================================== Rango ==============================================

    /// <summary>Formula literal: m = (n+1)/2; P25 = (m+1)/2; P75 = (m-1) + P25, con interpolacion. Con menos de dos datos no hay rango.</summary>
    public static PtRango? Rango(IEnumerable<decimal> valores)
    {
        var v = valores.Order().ToList();
        if (v.Count < 2) { return null; }
        decimal En(decimal pos)
        {
            var i = (int)Math.Floor(pos);
            var a = v[Math.Clamp(i, 1, v.Count) - 1];
            var b = v[Math.Clamp(i + 1, 1, v.Count) - 1];
            return Math.Round(a + (b - a) * (pos - i), 4, MidpointRounding.AwayFromZero);
        }
        var m = (v.Count + 1) / 2m;
        var p25 = (m + 1) / 2;
        var p75 = m - 1 + p25;
        string P(decimal x) => x.ToString("0.##", Co);
        var (q1, med, q3) = (En(p25), En(m), En(p75));
        return new PtRango(v, q1, med, q3,
        [
            $"Se ordenan los {v.Count} datos de menor a mayor",
            $"Mediana: posici\u00f3n ({v.Count} + 1) / 2 = {P(m)}, valor {N(med)}",
            $"Percentil 25: posici\u00f3n ({P(m)} + 1) / 2 = {P(p25)}, valor {N(q1)}",
            $"Percentil 75: posici\u00f3n ({P(m)} - 1) + {P(p25)} = {P(p75)}, valor {N(q3)}",
        ]);
    }

    // ============================================== Indicador ==============================================

    /// <summary>Indicador en %, con dos decimales. Null si falta una cifra o el divisor es cero.</summary>
    public static decimal? Indicador(string? pli, PtBaseAnalisis b)
    {
        static decimal? Div(decimal? a, decimal? c, decimal? por) => a - c is decimal n && por is decimal d && d != 0 ? Math.Round(n / d * 100, 2, MidpointRounding.AwayFromZero) : null;
        return pli switch
        {
            "MCG" => Div(b.Ingresos, b.Costos, b.Costos),
            "MO" => Div(b.Ingresos, b.Costos, b.Ingresos),
            "MB" => Div(b.Ingresos, b.CostoVentas, b.Ingresos),
            "MB2" => Div(b.Ingresos, b.CostoVentas, b.CostoVentas),
            "ROA" => Div(b.Ingresos, b.Costos, b.Activos),
            _ => null,
        };
    }

    /// <summary>
    /// Ajuste que lleva el resultado a la mediana. Null: no hay formula (parte del exterior, PU u otro indicador, o falta una cifra).
    /// Un resultado que ya favorece a Colombia da cero.
    /// </summary>
    public static (decimal Monto, string Formula)? Ajuste(string? metodo, string? pli, int parte, bool egreso, PtBaseAnalisis b, decimal mediana, decimal comparado, decimal monto)
    {
        var m = mediana / 100;
        (decimal? X, string F) r;
        if (metodo == "PC")
        {
            if (comparado == 0) { return null; }
            r = egreso ? (monto - monto * mediana / comparado, "monto - monto x mediana / precio pactado") : (monto * mediana / comparado - monto, "monto x mediana / precio pactado - monto");
        }
        else if (parte != 1) { return null; }
        else
        {
            var bruto = pli is "MB" or "MB2";
            var (c, nc) = bruto ? (b.CostoVentas, "costo de ventas") : (b.Costos, "costos y gastos");
            switch (pli)
            {
                case "MCG" or "MB2":
                    if (1 + m <= 0) { return null; }
                    r = egreso ? (c - b.Ingresos / (1 + m), $"{nc} - ingresos / (1 + mediana)") : (c * (1 + m) - b.Ingresos, $"{nc} x (1 + mediana) - ingresos");
                    break;
                case "MO" or "MB":
                    if (1 - m <= 0) { return null; }
                    r = egreso ? (c - b.Ingresos * (1 - m), $"{nc} - ingresos x (1 - mediana)") : (c / (1 - m) - b.Ingresos, $"{nc} / (1 - mediana) - ingresos");
                    break;
                case "ROA":
                    r = ((mediana - comparado) / 100 * b.Activos, "(mediana - indicador) x activos");
                    break;
                default: return null;
            }
        }
        return r.X is decimal x ? (Math.Max(0, Math.Round(x, 0, MidpointRounding.AwayFromZero)), r.F) : null;
    }

    // ============================================== Un analisis ==============================================

    public static PtBaseAnalisis Base(PtAnalisis a, PtEncargo e, IEnumerable<PtEncargoCifra> hoja)
    {
        var usa = a.Parte == 1 && !a.Segmentado;
        var ingresos = a.Ingresos ?? (usa && e.Ingresos > 0 ? e.Ingresos : null);
        var costos = a.Costos ?? (usa ? hoja.FirstOrDefault(h => h.Clave == PtCifra.Costos)?.Valor : null);
        return new PtBaseAnalisis(ingresos, costos, a.CostoVentas, a.Activos, usa && (a.Ingresos is null || a.Costos is null));
    }

    public static IReadOnlyDictionary<string, string> Descartes(PtAnalisis a) => JsonSerializer.Deserialize<Dictionary<string, string>>(a.DescartesJson) ?? [];

    public static IReadOnlyList<(int Anio, decimal Valor)> Anios(string? s) => (s ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(x => x.Split('=')).Select(x => (int.Parse(x[0], CultureInfo.InvariantCulture), decimal.Parse(x[1], CultureInfo.InvariantCulture))).ToList();

    /// <summary>Falta de la justificacion F-C3; null si esta completa.</summary>
    public static string? FaltaMetodo(string? metodo, string? pli, IReadOnlyList<string?> criterios, IReadOnlyDictionary<string, string> descartes)
    {
        if (metodo is null || !PtEncargoTextos.Metodos.ContainsKey(metodo)) { return "escoja el m\u00e9todo"; }
        if (metodo == "PC" && pli is not null) { return "con PC el indicador va vac\u00edo (RN-PT-64)"; }
        if (metodo is "PR" or "CA" or "TU" && pli is null) { return $"con {metodo} el indicador es obligatorio (RN-PT-64)"; }
        if (Criterios.Where((_, i) => string.IsNullOrWhiteSpace(criterios.ElementAtOrDefault(i))).Select(c => c.Nombre.ToLower(Co)).ToList() is { Count: > 0 } sin) { return $"falta justificar: {string.Join(", ", sin)} (RN-PT-61)"; }
        if (PtEncargoTextos.Metodos.Keys.Where(k => k != metodo && string.IsNullOrWhiteSpace(descartes.GetValueOrDefault(k))).ToList() is { Count: > 0 } d) { return $"falta decir por qu\u00e9 se descarta {string.Join(", ", d)} (RN-PT-61)"; }
        return null;
    }

    public static PtAnalisisResultado Calcular(PtAnalisis? a, IReadOnlyList<PtEncargoOperacion> ops, PtEncargo e, IReadOnlyCollection<PtEncargoCifra> hoja, int minimo)
    {
        var prestamo = PtSujecion.Tipo(ops[0].Tipo)!.EsPrestamo;
        a ??= new PtAnalisis { Tipo = ops[0].Tipo };
        var (faltas, avisos) = (new List<string>(), new List<string>());
        var cs = a.Comparables.Where(c => c.Estado == PtComparableEstado.Aceptado).ToList();
        var que = prestamo ? "tasa(s) comparable(s)" : "comparable(s)";
        var metodo = prestamo ? "PC" : a.MetodoEn is null ? null : a.Metodo;

        if (!prestamo && a.MetodoEn is null) { faltas.Add("falta guardar el m\u00e9todo con su justificaci\u00f3n y el descarte de los dem\u00e1s (F-C3)"); }
        // Con PC basta un comparable identico: va en la casilla 75. Los demas metodos necesitan un rango.
        var unico = !prestamo && metodo == "PC" && cs.Count == 1 ? cs[0].Valor : (decimal?)null;
        if (unico is null && cs.Count < Math.Max(minimo, 2)) { faltas.Add($"hay {cs.Count} {que} aceptado(s) y se necesitan {Math.Max(minimo, 2)}"); }
        if (cs.Where(c => string.IsNullOrWhiteSpace(c.Fuente) || c.FechaConsulta is null).Select(c => c.Nombre).ToList() is { Count: > 0 } sf) { faltas.Add($"sin fuente o sin fecha de consulta (RN-PT-65): {Lista(sf)}"); }
        if (cs.Any(c => Anios(c.Anios).Count > 1) && string.IsNullOrWhiteSpace(a.PlurianualMotivo)) { avisos.Add("los comparables traen datos de varios a\u00f1os: explique por qu\u00e9 (RN-PT-66)"); }
        var rango = Rango(cs.Select(c => c.Valor));

        if (a.Segmentado && new[] { (a.SegCertificacionId, "la certificaci\u00f3n"), (a.SegEstadosId, "los estados financieros segmentados firmados por el representante legal"), (a.SegHojasId, "las hojas de trabajo") }.Where(x => x.Item1 is null).Select(x => x.Item2).ToList() is { Count: > 0 } seg)
        {
            faltas.Add($"segmentaci\u00f3n sin {string.Join(", ", seg)} (RN-PT-71)");
        }
        if (a.BienBasico)
        {
            if (metodo is not (null or "PC") && string.IsNullOrWhiteSpace(a.MotivoSinPc)) { faltas.Add("un bien b\u00e1sico se analiza con PC: justifique por qu\u00e9 se usa otro m\u00e9todo (RN-PT-62)"); }
            if (new[] { (a.PoliticaPrecio, "la pol\u00edtica de precio"), (a.FormulaPrecio, "la f\u00f3rmula"), (a.FechaFijacion?.ToString(), "la fecha de fijaci\u00f3n"), (a.FuentePrecio?.ToString(), "la fuente del precio") }.Where(x => string.IsNullOrWhiteSpace(x.Item1)).Select(x => x.Item2).ToList() is { Count: > 0 } bb) { faltas.Add($"bien b\u00e1sico sin {string.Join(", ", bb)} (RN-PT-63)"); }
            if (a.FuentePrecio == PtFuentePrecio.PrecioInternoDelGrupo) { faltas.Add("un precio interno del grupo no es una fuente independiente para un bien b\u00e1sico (RN-PT-63)"); }
            if (a.FuentePrecio == PtFuentePrecio.AvaluoTecnico) { avisos.Add("el aval\u00fao t\u00e9cnico no reemplaza un precio de bolsa o \u00edndice p\u00fablico: sustente por qu\u00e9 no lo hay (RN-PT-63)"); }
        }

        var b = Base(a, e, hoja);
        decimal? calculado, indicador;
        if (prestamo)
        {
            (calculado, indicador) = (null, ops[0].Tasa);
            if (indicador is null) { faltas.Add("falta la tasa pactada en la matriz"); }
            if (ops[0].Principal is not > 0) { faltas.Add("falta el principal en la matriz"); }
            if (new[] { (a.PlazoMeses?.ToString(Co), "el plazo"), (a.Garantia, "la garant\u00eda"), (a.Calificacion, "la calificaci\u00f3n de riesgo"), (a.Solvencia, "la solvencia del deudor") }.Where(x => string.IsNullOrWhiteSpace(x.Item1)).Select(x => x.Item2).ToList() is { Count: > 0 } f) { faltas.Add($"falta {string.Join(", ", f)} (ET 260-4 num. 1 lit. a)"); }
        }
        else
        {
            calculado = metodo is "PC" or "PU" ? null : Indicador(a.Pli, b);
            indicador = a.Indicador ?? calculado;
            if (indicador is null && metodo is not null) { faltas.Add(metodo == "PC" ? "falta el precio pactado" : "falta el indicador de la parte analizada o las cifras para calcularlo"); }
            if (a.Indicador is decimal i && (calculado is not decimal c || Math.Abs(i - c) >= 0.005m) && string.IsNullOrWhiteSpace(a.IndicadorSoporte))
            {
                faltas.Add(calculado is decimal k ? $"el indicador escrito ({N(i)}) no es el que dan las cifras ({N(k)}): diga de d\u00f3nde sale" : "diga de d\u00f3nde sale el indicador");
            }
        }
        var comparado = prestamo ? indicador : a.IndicadorAjustado ?? indicador;
        if (!prestamo && a.IndicadorAjustado is not null && (string.IsNullOrEmpty(a.TiposAjuste) || string.IsNullOrWhiteSpace(a.AjustesSoporte))) { faltas.Add("los ajustes de comparabilidad necesitan su tipo (casilla 77) y su soporte"); }

        bool? dentro = comparado is not decimal x ? null : rango is not null ? rango.Contiene(x) : unico is decimal u ? x == u : null;
        var egreso = PtSujecion.Tipo(ops[0].Tipo)!.Naturaleza == PtNaturaleza.Egreso;
        // Un egreso que no se pidio como deduccion no tiene nada que ajustar en la renta.
        var deduc = ops.Where(o => o.Deducible != false).ToList();
        decimal? tope = egreso ? deduc.Sum(o => o.Monto) : null;
        var referencia = rango?.Mediana ?? unico;
        var prop = !prestamo && dentro == false ? Ajuste(metodo, a.Pli, a.Parte, egreso, b, referencia!.Value, comparado!.Value, deduc.Sum(o => o.Monto)) : null;
        if (prop is var (pm, pf) && tope is decimal t && pm > t) { prop = (t, $"{pf}; limitado a los egresos con vinculados del tipo (RN-PT-69)"); }

        // El orden de los comparables no cuenta; todo lo demas que mueve el resultado, si.
        var huella = Hash(string.Join('|', new object?[] { metodo, a.Pli, a.Parte, comparado, rango?.Q1, rango?.Mediana, rango?.Q3, unico, prop?.Monto, tope, deduc.Sum(o => o.Monto) }
            .Concat(prestamo ? [ops[0].Principal, a.PlazoMeses, a.Garantia, a.Calificacion, a.Solvencia] : []).Select(z => Convert.ToString(z is decimal d ? d.ToString("0.####", CultureInfo.InvariantCulture) : z, CultureInfo.InvariantCulture))));
        var exige = prestamo || dentro == false;
        var confirmado = a.ConfirmadoHuella is not null && a.ConfirmadoHuella == huella;
        var estado = faltas.Count > 0 || dentro is null ? PtAnalisisEstado.Incompleto
            : !exige || confirmado ? PtAnalisisEstado.Completo
            : a.ConfirmadoHuella is null ? PtAnalisisEstado.PorConfirmar : PtAnalisisEstado.Desactualizado;
        return new PtAnalisisResultado(estado, faltas, avisos)
        {
            Aceptados = cs.Count,
            Rango = rango,
            Unico = unico,
            Base = b,
            Calculado = calculado,
            Indicador = indicador,
            Comparado = comparado,
            Dentro = dentro,
            Propuesto = prop?.Monto,
            Formula = prop?.Formula,
            Tope = tope,
            Huella = huella,
            Confirmado = confirmado && exige,
        };
    }

    private static string Lista(IReadOnlyList<string> xs) => string.Join(", ", xs.Take(5)) + (xs.Count > 5 ? $" y {xs.Count - 5} m\u00e1s" : "");
    private static string Hash(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    // ============================================== Todos los del encargo ==============================================

    public static string Clave(string tipo, Guid? operacionId) => operacionId is Guid o ? $"{tipo}:{o:N}" : tipo;

    /// <summary>Uno por tipo que se documenta y, en los prestamos, uno por operacion. Los tipos bajo el tope no llevan analisis (R1125-13).</summary>
    public static IReadOnlyList<PtAnalizado> Todos(PtEncargo e, IEnumerable<PtAnalisis> analisis, IReadOnlyCollection<PtEncargoCifra> hoja, int minimo)
    {
        var guardados = analisis.ToList();
        var r = new List<PtAnalizado>();
        foreach (var tipo in e.TiposDocumentados.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var ops = e.Operaciones.Where(o => !o.IsDeleted && o.Tipo == tipo).OrderBy(o => o.Orden).ThenBy(o => o.Id).ToList();
            if (ops.Count == 0) { continue; }
            IEnumerable<(Guid? Op, List<PtEncargoOperacion> Ops)> grupos = PtSujecion.Tipo(tipo)!.EsPrestamo ? ops.Select(o => ((Guid?)o.Id, new List<PtEncargoOperacion> { o })) : [(null, ops)];
            foreach (var (op, xs) in grupos)
            {
                var a = guardados.FirstOrDefault(x => x.Tipo == tipo && x.OperacionId == op);
                r.Add(new PtAnalizado(Clave(tipo, op), tipo, xs, a, Calcular(a, xs, e, hoja, minimo)));
            }
        }
        return r;
    }

    /// <summary>El metodo del F-C3 es el de todas las filas del tipo en la matriz. Devuelve cuantas cambio.</summary>
    public static int Sincronizar(PtEncargo e, IEnumerable<PtAnalisis> analisis)
    {
        var n = 0;
        foreach (var a in analisis.Where(a => a.MetodoEn is not null && a.OperacionId is null))
        {
            foreach (var o in e.Operaciones.Where(o => !o.IsDeleted && o.Tipo == a.Tipo && o.Deducible != false && (o.Metodo != a.Metodo || o.Pli != a.Pli))) { (o.Metodo, o.Pli) = (a.Metodo, a.Pli); n++; }
        }
        return n;
    }

    /// <summary>
    /// Casillas 71 a 86 de una operacion. El ajuste va en la fila de mayor monto del tipo o repartido entre todas, segun la opcion del ano;
    /// el redondeo del reparto queda en la mayor.
    /// </summary>
    public static void Casillas(PtAnalizado z, PtEncargoOperacion o, bool reparte, bool rangoPrestamos, Action<string, string?> poner)
    {
        if (z.Analisis is not { } a || z.R.Comparado is not decimal comparado || z.R.Indicador is not decimal indicador || z.R.Rango is null && z.R.Unico is null || z.EsPrestamo && !rangoPrestamos || !z.EsPrestamo && a.MetodoEn is null) { return; }
        static string Tres(decimal n) => Math.Abs(n).ToString("0.000", CultureInfo.InvariantCulture);
        void Signo(string pos, string neg, decimal v) => poner(v < 0 ? neg : pos, Tres(v));
        if (!z.EsPrestamo) { Signo("spos", "sneg", indicador); Signo("apos", "aneg", comparado); }
        if (a.IndicadorAjustado is not null) { poner("tipajus", a.TiposAjuste?.Replace(",", "", StringComparison.Ordinal)); }
        poner("globseg", a.Segmentado ? "1" : "2");
        if (z.R.Unico is decimal u) { poner("vaco", Tres(u)); }
        else
        {
            poner("tiprang", "2");
            Signo("liminp", "liminn", z.R.Rango!.Q1);
            Signo("med", "medn", z.R.Rango.Mediana);
            Signo("limsup", "limsun", z.R.Rango.Q3);
        }
        poner("paranlz", a.Parte.ToString(CultureInfo.InvariantCulture));
        if (z.EsPrestamo || z.R.Dentro != false || !z.R.Confirmado || a.AjusteMonto is not decimal total) { return; }
        var ops = z.Operaciones.Where(x => x.Deducible != false).OrderByDescending(x => x.Monto).ThenBy(x => x.Orden).ToList();
        var mayor = o.Id == ops[0].Id;
        var suma = ops.Sum(x => x.Monto);
        decimal Parte(PtEncargoOperacion x) => suma == 0 ? 0 : Math.Round(total * x.Monto / suma, 0, MidpointRounding.AwayFromZero);
        var valor = !reparte ? mayor ? total : (decimal?)null : mayor ? total - ops.Skip(1).Sum(Parte) : Parte(o);
        if (valor is decimal v) { poner("ajuste", v.ToString("0", CultureInfo.InvariantCulture)); }
    }
}
