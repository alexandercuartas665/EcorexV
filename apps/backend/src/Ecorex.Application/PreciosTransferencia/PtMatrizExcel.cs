using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;

namespace Ecorex.Application.PreciosTransferencia;

public sealed record PtMatVinculado(string Nombre, string? Pais, int? Tipo, string? TaxId, string? Ciudad);

/// <summary>Fila de "Reporte Operaciones". <paramref name="Fila"/> es la de Excel; <paramref name="Ref"/> la une con la que ya tenia el encargo.</summary>
public sealed record PtMatOperacion(int Fila, Guid? Ref, string Vinculado, string Tipo, decimal Monto, decimal? Principal, decimal? Tasa, bool? Deducible, decimal? Saldo = null, int? Naturaleza = null);

public sealed record PtMatConcepto(string Concepto, decimal Monto);

/// <summary>Contenido de la plantilla de la matriz, tal como se escribe y se lee.</summary>
public sealed record PtMatLibro(string Codigo, IReadOnlyList<PtMatVinculado> Vinculados, IReadOnlyList<PtMatOperacion> Operaciones,
    IReadOnlyList<PtMatConcepto> OtrosIngresos, IReadOnlyDictionary<string, decimal> Cuadre)
{
    /// <summary>Hojas encontradas, "01" a "10".</summary>
    public IReadOnlyList<string> Hojas { get; init; } = [];
    /// <summary>Letra de Excel de cada columna de la hoja 02, en el orden de la plantilla: el cliente pudo moverlas.</summary>
    public string Letras { get; init; } = "ABCDEFGHI";
    /// <summary>Lo que impide cargarla, con su hoja y celda.</summary>
    public IReadOnlyList<string> Errores { get; init; } = [];
}

/// <summary>
/// Plantilla Excel de la matriz (10 hojas). Al encargo pasan las hojas 01, 02, 05 y 10; las demas son detalle de soporte y quedan en el
/// archivo del expediente. No toca la base de datos.
/// </summary>
public static class PtMatrizExcel
{
    public const int MaxBytes = 10 * 1024 * 1024;
    private const long MaxDescomprimido = 150L * 1024 * 1024;
    private const int MaxFilas = 500;
    private const int MaxErrores = 20;
    private const string Marca = "PtEncargo";

    public static readonly IReadOnlyList<(string Codigo, string Nombre)> Hojas =
    [
        ("01", "Vinculados"), ("02", "Reporte Operaciones"), ("03", "Ingresos"), ("04", "Egresos"), ("05", "Otros ingresos"), ("06", "Activos"),
        ("07", "Pasivos"), ("08", "T\u00e9rminos y registro"), ("09", "Garant\u00edas"), ("10", "Cuadre con EEFF"),
    ];

    /// <summary>Filas de la hoja 10 y el campo de la MAT al que van.</summary>
    public static readonly IReadOnlyList<(string Campo, string Nombre)> Cuadre =
    [
        ("ingresos", "Ingresos operacionales"), ("costos", "Costos y gastos operacionales"), ("patrimonio", "Patrimonio bruto a 31-dic"),
        ("egresosVinc", "Egresos con vinculados seg\u00fan los EEFF"),
    ];

    private static readonly Dictionary<string, string[]> Columnas = new()
    {
        ["01"] = ["Vinculado", "Pa\u00eds", "Tipo de vinculaci\u00f3n (1 a 8)", "Tax ID", "Ciudad"],
        ["02"] = ["Vinculado", "Tipo de operaci\u00f3n", "Monto en pesos", "Principal del pr\u00e9stamo", "Tasa %", "Costo o deducci\u00f3n (S\u00ed / No)", "Referencia (no la cambie)",
            "Saldo del pr\u00e9stamo a 31-dic", "Naturaleza, tipos 61 a 63 (Cr\u00e9dito / D\u00e9bito)"],
        ["03"] = ["Vinculado", "Concepto", "Cuenta contable", "Monto en pesos"],
        ["04"] = ["Vinculado", "Concepto", "Cuenta contable", "Monto en pesos"],
        ["05"] = ["Concepto", "Monto en pesos"],
        ["06"] = ["Vinculado", "Concepto", "Cuenta contable", "Saldo a 31-dic"],
        ["07"] = ["Vinculado", "Concepto", "Cuenta contable", "Saldo a 31-dic"],
        ["08"] = ["Operaci\u00f3n", "T\u00e9rminos", "Forma de pago", "Cuenta contable"],
        ["09"] = ["Tipo de garant\u00eda", "Otorgante", "Monto en pesos"],
        ["10"] = ["Dato", "Valor en pesos"],
    };

    /// <summary>Columnas que no traian las plantillas descargadas antes: si faltan, el dato queda por completar.</summary>
    private static readonly string[] Opcionales = ["Saldo del pr\u00e9stamo a 31-dic", "Naturaleza, tipos 61 a 63 (Cr\u00e9dito / D\u00e9bito)", "Referencia (no la cambie)"];

    // ============================================== Escribir ==============================================

    public static byte[] Escribir(PtMatLibro m)
    {
        using var libro = new XLWorkbook();
        libro.CustomProperties.Add(Marca, m.Codigo);
        foreach (var (codigo, nombre) in Hojas)
        {
            var h = libro.Worksheets.Add($"{codigo} {nombre}");
            var cols = Columnas[codigo];
            for (var i = 0; i < cols.Length; i++) { h.Cell(1, i + 1).SetValue(cols[i]); }
            var titulo = h.Range(1, 1, 1, cols.Length);
            titulo.Style.Font.Bold = true;
            titulo.Style.Fill.BackgroundColor = XLColor.FromHtml("#E5E7EB");
            h.SheetView.FreezeRows(1);
            h.Columns(1, cols.Length).Width = 30;
        }
        IXLWorksheet H(string c) => libro.Worksheets.First(w => w.Name.StartsWith(c, StringComparison.Ordinal));

        var h1 = H("01");
        for (var i = 0; i < m.Vinculados.Count; i++)
        {
            var (v, f) = (m.Vinculados[i], i + 2);
            h1.Cell(f, 1).SetValue(v.Nombre);
            h1.Cell(f, 2).SetValue(v.Pais);
            if (v.Tipo is int t) { h1.Cell(f, 3).SetValue(t); }
            h1.Cell(f, 4).SetValue(v.TaxId);
            h1.Cell(f, 5).SetValue(v.Ciudad);
        }
        var h2 = H("02");
        for (var i = 0; i < m.Operaciones.Count; i++)
        {
            var (o, f) = (m.Operaciones[i], i + 2);
            h2.Cell(f, 1).SetValue(o.Vinculado);
            h2.Cell(f, 2).SetValue(PtEncargoTextos.Tipo(o.Tipo));
            h2.Cell(f, 3).SetValue(o.Monto);
            if (o.Principal is decimal p) { h2.Cell(f, 4).SetValue(p); }
            if (o.Tasa is decimal t) { h2.Cell(f, 5).SetValue(t); }
            if (o.Deducible is bool d) { h2.Cell(f, 6).SetValue(d ? "S\u00ed" : "No"); }
            if (o.Ref is Guid id) { h2.Cell(f, 7).SetValue(id.ToString("N")); }
            if (o.Saldo is decimal sal) { h2.Cell(f, 8).SetValue(sal); }
            if (o.Naturaleza is int nat) { h2.Cell(f, 9).SetValue(nat == 1 ? "Cr\u00e9dito" : "D\u00e9bito"); }
        }
        h2.Range(2, 3, MaxFilas + 1, 4).Style.NumberFormat.Format = "#,##0";
        h2.Range(2, 8, MaxFilas + 1, 8).Style.NumberFormat.Format = "#,##0";
        var h5 = H("05");
        for (var i = 0; i < m.OtrosIngresos.Count; i++)
        {
            h5.Cell(i + 2, 1).SetValue(m.OtrosIngresos[i].Concepto);
            h5.Cell(i + 2, 2).SetValue(m.OtrosIngresos[i].Monto);
        }
        var h10 = H("10");
        for (var i = 0; i < Cuadre.Count; i++)
        {
            h10.Cell(i + 2, 1).SetValue(Cuadre[i].Nombre);
            if (m.Cuadre.TryGetValue(Cuadre[i].Campo, out var n)) { h10.Cell(i + 2, 2).SetValue(n); }
        }
        h10.Column(2).Style.NumberFormat.Format = "#,##0";
        libro.Worksheets.First(w => w.Name.StartsWith("02", StringComparison.Ordinal)).SetTabActive();
        using var s = new MemoryStream();
        libro.SaveAs(s);
        return s.ToArray();
    }

    // ============================================== Leer ==============================================

    /// <summary>Lee una plantilla diligenciada. Nunca lanza por un archivo malo: lo que este mal queda en los errores.</summary>
    public static PtMatLibro Leer(byte[] bytes)
    {
        if (bytes.Length > MaxBytes) { return Malo($"La plantilla supera {MaxBytes / 1024 / 1024} MB"); }
        try
        {
            using (var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
            {
                if (zip.Entries.Sum(e => e.Length) > MaxDescomprimido) { return Malo("El archivo descomprimido es demasiado grande"); }
            }
            using var libro = new XLWorkbook(new MemoryStream(bytes));
            return Leer(libro);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) // ClosedXML lanza tipos muy distintos ante un libro danado
        {
            return Malo("No se pudo leer: use la plantilla de Excel (.xlsx) descargada de este encargo");
        }
    }

    private static PtMatLibro Malo(string error) => new(string.Empty, [], [], [], new Dictionary<string, decimal>()) { Errores = [error] };

    private static PtMatLibro Leer(XLWorkbook libro)
    {
        var err = new List<string>();
        // Las columnas se buscan por su titulo: el cliente pudo cambiarlas de orden. 0: no esta.
        var mapa = new Dictionary<string, int[]>();
        int Col(IXLWorksheet h, int c) => mapa.GetValueOrDefault(h.Name)?[c - 1] ?? c;
        void Mal(IXLWorksheet h, int f, int c, string m) => err.Add($"Hoja \"{h.Name}\", celda {(char)('A' + Math.Max(Col(h, c), 1) - 1)}{f}: {m}");
        var hojas = Hojas.Select(x => (x.Codigo, x.Nombre, Hoja: libro.Worksheets.FirstOrDefault(w => w.Name.StartsWith(x.Codigo + " ", StringComparison.Ordinal)))).ToList();
        if (hojas.Where(x => x.Hoja is null).Select(x => $"{x.Codigo} {x.Nombre}").ToList() is { Count: > 0 } faltan) { err.Add($"Faltan hojas de la plantilla: {string.Join(", ", faltan)}"); }
        IXLWorksheet? H(string c) => hojas.First(x => x.Codigo == c).Hoja;
        foreach (var codigo in new[] { "01", "02", "05", "10" })
        {
            if (H(codigo) is not { } h) { continue; }
            var titulos = Enumerable.Range(1, 26).Select(c => Texto(h.Cell(1, c))).ToList();
            mapa[h.Name] = Columnas[codigo].Select(t => titulos.FindIndex(x => Igual(x, t)) + 1).ToArray();
            var sin = Columnas[codigo].Where((t, i) => mapa[h.Name][i] == 0 && !Opcionales.Contains(t)).ToList();
            if (sin.Count > 0) { err.Add($"Hoja \"{h.Name}\": falta la columna {string.Join(", ", sin.Select(t => $"\"{t}\""))}"); }
        }
        if (err.Count > 0 && mapa.Values.Any(m => m.Any(c => c == 0)) && err.Any(x => x.Contains("falta la columna"))) { return new PtMatLibro(string.Empty, [], [], [], new Dictionary<string, decimal>()) { Errores = err }; }

        // Cada hoja, fila por fila y sin las vacias. El titulo ocupa la primera.
        IEnumerable<(IXLWorksheet H, int F, string[] V)> Filas(string codigo)
        {
            if (H(codigo) is not { } h) { yield break; }
            var ultima = h.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 1;
            if (ultima > MaxFilas + 1) { err.Add($"Hoja \"{h.Name}\": admite hasta {MaxFilas} filas"); ultima = MaxFilas + 1; }
            for (var f = 2; f <= ultima; f++)
            {
                var v = Enumerable.Range(1, Columnas[codigo].Length).Select(c => Col(h, c) is > 0 and var k ? Texto(h.Cell(f, k)) : string.Empty).ToArray();
                if (v.Any(x => x.Length > 0)) { yield return (h, f, v); }
            }
        }
        decimal? Pesos(IXLWorksheet h, int f, int c, bool exige)
        {
            var celda = Col(h, c) is > 0 and var k ? h.Cell(f, k) : null;
            var t = celda is null ? string.Empty : Texto(celda);
            if (celda is null || t.Length == 0) { if (exige) { Mal(h, f, c, "falta el valor en pesos"); } return null; }
            if (Numero(celda) is decimal n && n >= 0 && PtEncargosService.TryPesos(Math.Round(n, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture), out var ok)) { return ok; }
            if (!EsNumero(celda) && PtEncargosService.TryPesos(t, out var p)) { return p; }
            Mal(h, f, c, $"\"{Corto(t)}\" no es un valor en pesos");
            return null;
        }

        var vinculados = new List<PtMatVinculado>();
        foreach (var (h, f, v) in Filas("01"))
        {
            if (v[0].Length == 0) { Mal(h, f, 1, "falta el nombre del vinculado"); continue; }
            if (vinculados.Any(x => Igual(x.Nombre, v[0]))) { Mal(h, f, 1, $"\"{Corto(v[0])}\" est\u00e1 repetido"); continue; }
            int? tipo = int.TryParse(v[2].Split(' ')[0], out var t) && PtEncargoTextos.Vinculaciones.ContainsKey(t) ? t : null;
            if (v[2].Length > 0 && tipo is null) { Mal(h, f, 3, "el tipo de vinculaci\u00f3n va de 1 a 8"); }
            vinculados.Add(new PtMatVinculado(Tope(v[0], 200), Nulo(v[1], 120), tipo, Nulo(v[3], 60), Nulo(v[4], 120)));
        }

        var ops = new List<PtMatOperacion>();
        foreach (var (h, f, v) in Filas("02"))
        {
            if (v[0].Length == 0) { Mal(h, f, 1, "falta el vinculado"); }
            else if (!vinculados.Any(x => Igual(x.Nombre, v[0]))) { Mal(h, f, 1, $"\"{Corto(v[0])}\" no est\u00e1 en la hoja 01"); }
            var codigo = new string(v[1].TakeWhile(char.IsDigit).ToArray()).PadLeft(2, '0');
            var tipo = PtSujecion.Tipo(codigo);
            if (tipo is null) { Mal(h, f, 2, v[1].Length == 0 ? "falta el tipo de operaci\u00f3n" : $"tipo de operaci\u00f3n desconocido: \"{Corto(v[1])}\""); }
            var monto = Pesos(h, f, 3, true);
            if (monto == 0) { Mal(h, f, 3, "el monto debe ser mayor que cero"); }
            var principal = Pesos(h, f, 4, false);
            if (tipo is { EsPrestamo: false } && principal > 0) { Mal(h, f, 4, "el principal solo va en los pr\u00e9stamos (tipos 13 y 42)"); }
            decimal? tasa = v[4].Length == 0 ? null : Tasa(h.Cell(f, Col(h, 5)), v[4]);
            if (v[4].Length > 0 && tasa is null) { Mal(h, f, 5, "escriba la tasa en %, por ejemplo 6,8"); }
            bool? ded = v[5].ToUpperInvariant() switch { "" => null, "SI" or "S\u00cd" or "S" => true, "NO" or "N" => false, _ => null };
            if (v[5].Length > 0 && ded is null) { Mal(h, f, 6, "escriba S\u00ed o No"); }
            var saldo = Pesos(h, f, 8, false);
            if (tipo is { EsPrestamo: false } && saldo > 0) { Mal(h, f, 8, "el saldo solo va en los pr\u00e9stamos (tipos 13 y 42)"); }
            int? nat = v[8].ToUpperInvariant() switch { "1" or "CR\u00c9DITO" or "CREDITO" => 1, "2" or "D\u00c9BITO" or "DEBITO" => 2, _ => null };
            if (v[8].Length > 0 && nat is null) { Mal(h, f, 9, "escriba Cr\u00e9dito o D\u00e9bito"); }
            if (tipo is { Naturaleza: not PtNaturaleza.NoReflejada } && nat is not null) { Mal(h, f, 9, "la naturaleza solo va en los tipos 61 a 63"); }
            if (tipo is null || monto is null) { continue; }
            ops.Add(new PtMatOperacion(f, Guid.TryParse(v[6], out var id) ? id : null, v[0], tipo.Codigo, monto.Value,
                tipo.EsPrestamo && principal > 0 ? principal : null, tipo.EsPrestamo ? tasa : null, tipo.Naturaleza == PtNaturaleza.Egreso ? ded : null,
                tipo.EsPrestamo ? saldo : null, tipo.Naturaleza == PtNaturaleza.NoReflejada ? nat : null));
        }
        if (H("02") is not null && ops.Count == 0 && err.Count == 0) { err.Add("La hoja \"02 Reporte Operaciones\" no trae operaciones"); }

        var otros = new List<PtMatConcepto>();
        foreach (var (h, f, v) in Filas("05"))
        {
            if (v[0].Length == 0) { Mal(h, f, 1, "falta el concepto"); }
            if (Pesos(h, f, 2, true) is decimal n && v[0].Length > 0) { otros.Add(new PtMatConcepto(Tope(v[0], 300), n)); }
        }

        var cuadre = new Dictionary<string, decimal>();
        foreach (var (h, f, v) in Filas("10"))
        {
            if (Cuadre.FirstOrDefault(x => Igual(x.Nombre, v[0])).Campo is not { } campo) { Mal(h, f, 1, $"dato desconocido: \"{Corto(v[0])}\""); continue; }
            if (Pesos(h, f, 2, false) is decimal n) { cuadre[campo] = n; }
        }

        var marca = libro.CustomProperties.FirstOrDefault(p => p.Name == Marca)?.GetValue<string>() ?? string.Empty;
        return new PtMatLibro(marca, vinculados, ops, otros, cuadre)
        {
            Letras = H("02") is { } h02 ? string.Concat(Enumerable.Range(1, 9).Select(c => Col(h02, c) is > 0 and var k ? (char)('A' + k - 1) : (char)('A' + c - 1))) : "ABCDEFGHI",
            Hojas = hojas.Where(x => x.Hoja is not null).Select(x => x.Codigo).ToList(),
            Errores = err.Count <= MaxErrores ? err : [.. err.Take(MaxErrores), $"Y {err.Count - MaxErrores} error(es) m\u00e1s"],
        };
    }

    // Una formula se lee con el ultimo valor que calculo Excel: no se evalua aqui.
    private static XLCellValue Valor(IXLCell c) => c.HasFormula ? c.CachedValue : c.Value;
    private static bool EsNumero(IXLCell c) => Valor(c).IsNumber;
    private static decimal? Numero(IXLCell c) => Valor(c) is { IsNumber: true } v && Math.Abs(v.GetNumber()) < 1e18 ? (decimal)v.GetNumber() : null;
    private static string Texto(IXLCell c) => (Numero(c) is decimal n ? n.ToString(CultureInfo.InvariantCulture) : Valor(c).ToString(CultureInfo.InvariantCulture)).Trim();

    /// <summary>6.8 escrito como numero es 6,8 %; una celda con formato de porcentaje guarda 0,068.</summary>
    private static decimal? Tasa(IXLCell c, string texto)
    {
        decimal t;
        if (Numero(c) is decimal n) { t = c.Style.NumberFormat.Format.Contains('%') || c.Style.NumberFormat.NumberFormatId is 9 or 10 ? n * 100 : n; }
        else if (!PtCatalogo.TryPorcentaje(texto, out t)) { return null; }
        return t is >= 0 and <= 1000 ? Math.Round(t, 4) : null;
    }

    public static bool Igual(string? a, string? b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
    private static string Corto(string s) => Tope(s, 40);
    private static string Tope(string s, int max) => s.Length <= max ? s : s[..max];
    private static string? Nulo(string s, int max) => s.Length == 0 ? null : Tope(s, max);
}
