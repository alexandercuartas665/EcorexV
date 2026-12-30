using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;

namespace Ecorex.Application.PreciosTransferencia;

public sealed record PtComparableFila(string Nombre, decimal Valor, string? Anios, string? Fuente, DateOnly? Fecha);

/// <summary>
/// Resultado de una busqueda exportado a Excel. Primera hoja, titulos en la primera fila: Comparable (o Nombre), Valor o una columna por
/// ano (2023, 2024...) y, si las trae, Fuente y Fecha de consulta. No toca la base de datos.
/// </summary>
public static class PtComparablesExcel
{
    public const int MaxBytes = 10 * 1024 * 1024, MaxFilas = 200;
    private const long MaxDescomprimido = 100L * 1024 * 1024;

    public static (IReadOnlyList<PtComparableFila> Filas, IReadOnlyList<string> Errores) Leer(byte[] bytes)
    {
        if (bytes.Length is 0 or > MaxBytes) { return ([], ["El archivo est\u00e1 vac\u00edo o pasa de 10 MB"]); }
        try
        {
            using (var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
            {
                if (zip.Entries.Sum(e => e.Length) > MaxDescomprimido) { return ([], ["El archivo descomprimido es demasiado grande"]); }
            }
            using var libro = new XLWorkbook(new MemoryStream(bytes));
            return Leer(libro.Worksheets.First());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return ([], ["No se pudo leer: c\u00e1rguelo como Excel (.xlsx)"]); }
    }

    private static (IReadOnlyList<PtComparableFila>, IReadOnlyList<string>) Leer(IXLWorksheet h)
    {
        var titulos = Enumerable.Range(1, 40).Select(c => (Col: c, T: PtAnexoExcel.Plano(Texto(h.Cell(1, c))))).Where(x => x.T.Length > 0).ToList();
        int De(params string[] ts) => titulos.FirstOrDefault(x => ts.Any(t => x.T == PtAnexoExcel.Plano(t))).Col;
        var nombre = De("Comparable", "Nombre", "Empresa", "Compa\u00f1\u00eda");
        var valor = De("Valor", "Indicador", "Precio", "Tasa", "Promedio");
        var (fuente, fecha) = (De("Fuente"), De("Fecha de consulta", "Fecha"));
        var anios = titulos.Where(x => x.T.Length == 4 && int.TryParse(x.T, out var a) && a is >= 1990 and <= 2100).Select(x => (x.Col, Anio: int.Parse(x.T, CultureInfo.InvariantCulture))).OrderBy(x => x.Anio).ToList();
        if (nombre == 0) { return ([], ["La primera fila debe traer la columna \"Comparable\""]); }
        if (valor == 0 && anios.Count == 0) { return ([], ["La primera fila debe traer la columna \"Valor\" o una columna por a\u00f1o (2023, 2024...)"]); }
        var (filas, errores) = (new List<PtComparableFila>(), new List<string>());
        var ultima = h.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 1;
        if (ultima > MaxFilas + 1) { return ([], [$"Admite hasta {MaxFilas} comparables"]); }
        for (var f = 2; f <= ultima; f++)
        {
            var n = Texto(h.Cell(f, nombre));
            var porAnio = new List<(int Anio, decimal Valor)>();
            decimal? v = null;
            foreach (var (col, anio) in anios.Append((Col: valor, Anio: 0)).Where(x => x.Item1 > 0))
            {
                var c = h.Cell(f, col);
                if (Texto(c).Length == 0) { continue; }
                if (Numero(c) is not decimal x || Math.Abs(x) > PtAnalisisReglas.MaxValor) { errores.Add($"Fila {f}: \"{Corto(Texto(c), 30)}\" no es un n\u00famero"); continue; }
                if (anio == 0) { v = x; } else { porAnio.Add((anio, x)); }
            }
            if (n.Length == 0) { if (v is not null || porAnio.Count > 0) { errores.Add($"Fila {f}: falta el nombre"); } continue; }
            if (porAnio.Count > 0) { v = PtAnalisisReglas.Promedio(porAnio); }
            if (v is null) { if (errores.All(x => !x.StartsWith($"Fila {f}:", StringComparison.Ordinal))) { errores.Add($"Fila {f}: falta el valor de {Corto(n, 40)}"); } continue; }
            DateOnly? d = null;
            if (fecha > 0 && Texto(h.Cell(f, fecha)) is { Length: > 0 } tf)
            {
                d = Valor(h.Cell(f, fecha)) is { IsDateTime: true } dt ? DateOnly.FromDateTime(dt.GetDateTime())
                    : DateOnly.TryParseExact(tf, ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var y) ? y : null;
                if (d is null) { errores.Add($"Fila {f}: \"{Corto(tf, 30)}\" no es una fecha"); }
            }
            filas.Add(new PtComparableFila(Corto(n, 200), v.Value, porAnio.Count > 0 ? PtAnalisisReglas.TextoAnios(porAnio) : null, fuente > 0 && Texto(h.Cell(f, fuente)) is { Length: > 0 } fu ? Corto(fu, 300) : null, d));
        }
        if (filas.Count == 0 && errores.Count == 0) { errores.Add("El archivo no trae comparables"); }
        return (filas, errores.Take(10).ToList());
    }

    // Una formula se lee con el ultimo valor que calculo Excel.
    private static XLCellValue Valor(IXLCell c) => c.HasFormula ? c.CachedValue : c.Value;
    private static string Texto(IXLCell c) => Valor(c).ToString(CultureInfo.InvariantCulture).Trim();
    private static string Corto(string s, int max) => s.Length <= max ? s : s[..max];

    /// <summary>Una celda con formato de porcentaje guarda 0,068 para 6,8 %.</summary>
    private static decimal? Numero(IXLCell c)
    {
        if (Valor(c) is { IsNumber: true } v) { return Math.Abs(v.GetNumber()) > 1e15 ? null : Math.Round((decimal)v.GetNumber() * (c.Style.NumberFormat.Format.Contains('%') || c.Style.NumberFormat.NumberFormatId is 9 or 10 ? 100 : 1), 4); }
        return PtAnalisisReglas.TryNumero(Texto(c).TrimEnd('%', ' '), out var n) ? n : null;
    }
}
