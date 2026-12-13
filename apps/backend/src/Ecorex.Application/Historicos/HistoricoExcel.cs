using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace Ecorex.Application.Historicos;

/// <summary>
/// Libros de Excel: se pasan a CSV y siguen el mismo camino. Un libro se abre entero en memoria y Excel no guarda mas de un
/// millon de filas, asi que solo sirve para archivos pequenos; lo grande va en CSV.
/// </summary>
public static class HistoricoExcel
{
    public const long TopeBytes = 20 * 1024 * 1024;

    /// <summary>Un .xlsx es un ZIP: se reconoce por sus dos primeros bytes, no por el nombre.</summary>
    public static bool EsLibro(string ruta)
    {
        using var s = File.OpenRead(ruta);
        return s.ReadByte() == 'P' && s.ReadByte() == 'K';
    }

    /// <summary>Escribe la primera hoja como CSV: separador punto y coma, coma decimal y fechas 2026-12-10.</summary>
    public static void ACsv(string rutaLibro, string rutaCsv)
    {
        // El lector se guia por la extension; la ruta temporal no la trae.
        using var entrada = File.OpenRead(rutaLibro);
        using var libro = new XLWorkbook(entrada);
        var rango = libro.Worksheets.First().RangeUsed();
        using var w = new StreamWriter(rutaCsv, false, new UTF8Encoding(false));
        if (rango is null) { return; }
        var columnas = rango.ColumnCount();
        foreach (var fila in rango.Rows())
        {
            if (fila.IsEmpty()) { continue; }
            for (var i = 1; i <= columnas; i++)
            {
                if (i > 1) { w.Write(';'); }
                w.Write(Escapar(Texto(fila.Cell(i))));
            }
            w.Write('\n');
        }
    }

    private static string Texto(IXLCell celda)
    {
        var v = celda.Value;
        if (v.IsDateTime) { return v.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        if (v.IsNumber)
        {
            var n = v.GetNumber();
            return Math.Abs(n) < 1e15 ? ((decimal)n).ToString("0.########", CultureInfo.InvariantCulture).Replace('.', ',') : n.ToString("R", CultureInfo.InvariantCulture);
        }
        return v.IsError ? "" : celda.GetString();
    }

    private static string Escapar(string s)
        => s.AsSpan().IndexOfAny(";\"\r\n") < 0 ? s : "\"" + s.Replace("\"", "\"\"") + "\"";
}
