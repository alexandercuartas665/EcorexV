using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Ecorex.Application.Tenancy;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Un archivo ya leido: encabezados y filas, todo en texto.</summary>
public sealed record ContactBulkTabla(IReadOnlyList<string> Encabezados, IReadOnlyList<ContactBulkFilaLeida> Filas);

/// <param name="Fila">Numero de fila en el archivo del usuario (el encabezado es la 1).</param>
/// <param name="Error">La fila no se pudo leer (por ejemplo, le sobran columnas).</param>
public sealed record ContactBulkFilaLeida(int Fila, IReadOnlyList<string?> Celdas, string? Error = null);

/// <summary>Lectura de los tres formatos (CSV, Excel .xlsx y JSON) de una carga masiva de contactos. Sin base de datos.</summary>
public static class ContactBulkArchivo
{
    public const int TopeBytes = 20 * 1024 * 1024;
    /// <summary>Un libro de Excel se abre entero en memoria y pesa mucho mas que el archivo: tope menor.</summary>
    public const int TopeBytesExcel = 8 * 1024 * 1024;
    /// <summary>Un .xlsx es un ZIP: pocos MB pueden volverse cientos al abrirlo. Este tope es sobre lo ya descomprimido.
    /// Medido: con celdas muy cortas ClosedXML usa unos 24 MB de memoria por MB abierto (40 MB = cerca de 1 GB en el peor caso);
    /// un libro normal de 20.000 filas por 20 columnas abre en 18 MB.</summary>
    public const int TopeBytesExcelAbierto = 40 * 1024 * 1024;
    public const int TopeFilas = 20_000;
    public const int TopeColumnas = 150;

    private const char Bom = (char)0xFEFF;
    private const char EspacioDuro = (char)160;

    /// <summary>Un solo Excel a la vez en el servidor: cada uno puede tomar cientos de MB mientras se lee.</summary>
    private static readonly SemaphoreSlim Excel = new(1, 1);

    public static async Task<(ContactBulkTabla? Tabla, string? Error)> LeerAsync(byte[] contenido, CancellationToken ct = default)
    {
        if (contenido.Length == 0) { return (null, "El archivo esta vacio."); }
        if (contenido.Length > TopeBytes) { return (null, $"El archivo supera {TopeBytes / (1024 * 1024)} MB: parte la carga en varios archivos."); }
        ContactBulkTabla tabla;
        try
        {
            // El tipo se reconoce por el contenido, no por el nombre: un .xlsx es un ZIP ("PK") y un .xls viejo empieza D0 CF.
            if (contenido.Length > 4 && contenido[0] == 'P' && contenido[1] == 'K')
            {
                if (contenido.Length > TopeBytesExcel)
                {
                    return (null, $"El Excel supera {TopeBytesExcel / (1024 * 1024)} MB: guardalo como CSV o parte la carga.");
                }
                await Excel.WaitAsync(ct);
                try
                {
                    if (!CabeAbierto(contenido, TopeBytesExcelAbierto, ct))
                    {
                        return (null, $"El Excel ocupa mas de {TopeBytesExcelAbierto / (1024 * 1024)} MB al abrirlo: guardalo como CSV o deja solo la hoja de los contactos.");
                    }
                    tabla = DeExcel(contenido);
                }
                finally { Excel.Release(); }
            }
            else if (contenido.Length > 4 && contenido[0] == 0xD0 && contenido[1] == 0xCF)
            {
                return (null, "Es un Excel antiguo (.xls). Guardalo como .xlsx o CSV.");
            }
            else
            {
                var texto = ATexto(contenido).TrimStart(Bom);
                var inicio = texto.AsSpan().TrimStart();
                tabla = inicio.Length > 0 && (inicio[0] == '[' || inicio[0] == '{') ? DeJson(texto) : DeCsv(texto);
            }
        }
        catch (JsonException ex) { return (null, $"El JSON no es valido: {ex.Message}"); }
        catch (FormatException ex) { return (null, ex.Message); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, "No se pudo leer el archivo. Usa Excel (.xlsx), CSV o JSON.");
        }
        if (tabla.Encabezados.Count == 0 || tabla.Filas.Count == 0) { return (null, "El archivo no tiene filas de datos."); }
        if (tabla.Encabezados.Count > TopeColumnas) { return (null, $"El archivo tiene mas de {TopeColumnas} columnas."); }
        return tabla.Filas.Count > TopeFilas
            ? (null, $"El archivo tiene mas de {TopeFilas} filas, el tope por carga: partelo en varios.")
            : (tabla, null);
    }

    /// <summary>UTF-8 si es valido; si no, Latin-1 (los CSV que guarda Excel en espanol).</summary>
    private static string ATexto(byte[] b)
    {
        if (b.Length > 2 && b[0] == 0xFF && b[1] == 0xFE) { return Encoding.Unicode.GetString(b, 2, b.Length - 2); }
        try { return new UTF8Encoding(false, true).GetString(b); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(b); }
    }

    private static ContactBulkTabla DeCsv(string texto)
    {
        var r = CsvTableParser.Parse(texto);
        var filas = r.Table.Rows.Select(x => new ContactBulkFilaLeida(x.LineNumber, x.Fields.Select(Limpio).ToList()))
            .Concat(r.Errors.Where(e => e.LineNumber > 1).Select(e => new ContactBulkFilaLeida(e.LineNumber, [], e.Message)))
            .Where(f => f.Error is not null || f.Celdas.Any(c => c is not null))
            .OrderBy(f => f.Fila).ToList();
        return new ContactBulkTabla(r.Table.Headers, filas);
    }

    /// <summary>Descomprime sin guardar y se detiene al pasar el tope. No se fia del tamano que declara el ZIP: puede mentir.</summary>
    internal static bool CabeAbierto(byte[] contenido, long tope, CancellationToken ct = default)
    {
        using var zip = new ZipArchive(new MemoryStream(contenido, writable: false), ZipArchiveMode.Read);
        var bloque = new byte[81920];
        long total = 0;
        foreach (var parte in zip.Entries)
        {
            if (total + parte.Length > tope) { return false; }
            using var s = parte.Open();
            int n;
            while ((n = s.Read(bloque, 0, bloque.Length)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                if ((total += n) > tope) { return false; }
            }
        }
        return true;
    }

    private static ContactBulkTabla DeExcel(byte[] contenido)
    {
        using var ms = new MemoryStream(contenido, writable: false);
        using var libro = new XLWorkbook(ms);
        // La primera hoja con datos: la plantilla del Directorio trae tambien una de instrucciones.
        var rango = libro.Worksheets.Where(h => h.Visibility == XLWorksheetVisibility.Visible)
            .Select(h => h.RangeUsed()).FirstOrDefault(x => x is not null);
        if (rango is null) { return new ContactBulkTabla([], []); }
        var columnas = Math.Min(rango.ColumnCount(), TopeColumnas + 1);
        List<string>? enc = null;
        var filas = new List<ContactBulkFilaLeida>();
        foreach (var fila in rango.Rows())
        {
            if (fila.IsEmpty()) { continue; }
            var celdas = new string?[columnas];
            for (var i = 1; i <= columnas; i++) { celdas[i - 1] = Limpio(Texto(fila.Cell(i))); }
            if (celdas.All(c => c is null)) { continue; }
            if (enc is null) { enc = celdas.Select((c, i) => c ?? $"columna_{i + 1}").ToList(); continue; }
            filas.Add(new ContactBulkFilaLeida(fila.RowNumber(), celdas));
            if (filas.Count > TopeFilas) { break; }
        }
        return new ContactBulkTabla(enc ?? [], filas);
    }

    /// <summary>Un numero nunca sale en notacion cientifica: un celular o una cedula deben quedar completos. El decimal sale
    /// con coma, para que "1,234" (un valor con tres decimales) no se confunda con "1.234" (mil doscientos treinta y cuatro).</summary>
    private static string Texto(IXLCell celda)
    {
        var v = celda.Value;
        if (v.IsDateTime) { return v.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        if (v.IsNumber)
        {
            var n = v.GetNumber();
            return Math.Abs(n) < 1e18 ? ((decimal)n).ToString("0.########", CultureInfo.InvariantCulture).Replace('.', ',') : n.ToString("R", CultureInfo.InvariantCulture);
        }
        if (v.IsBoolean) { return v.GetBoolean() ? "true" : "false"; }
        return v.IsError ? "" : celda.GetString();
    }

    /// <summary>[ {...}, {...} ] o { "contactos": [ ... ] }. Un objeto "campos" adentro se aplana.</summary>
    private static ContactBulkTabla DeJson(string texto)
    {
        using var doc = JsonDocument.Parse(texto, new JsonDocumentOptions { AllowTrailingCommas = true, MaxDepth = 16 });
        var raiz = doc.RootElement;
        if (raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("contactos", out var lista)) { raiz = lista; }
        if (raiz.ValueKind != JsonValueKind.Array) { throw new FormatException("El JSON debe ser una lista de contactos: [ { \"nombre\": ... } ]."); }
        var enc = new List<string>();
        var pos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var filas = new List<(int Fila, Dictionary<int, string?> Celdas, string? Error)>();
        var n = 1;
        foreach (var e in raiz.EnumerateArray())
        {
            n++;
            if (filas.Count > TopeFilas) { break; }
            var celdas = new Dictionary<int, string?>();
            if (e.ValueKind != JsonValueKind.Object) { filas.Add((n, celdas, "No es un objeto con campos.")); continue; }
            foreach (var p in e.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.Object && string.Equals(p.Name, "campos", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var c in p.Value.EnumerateObject()) { Poner(celdas, c.Name, c.Value); }
                }
                else { Poner(celdas, p.Name, p.Value); }
            }
            filas.Add((n, celdas, null));
        }
        return new ContactBulkTabla(enc, filas.Select(f => new ContactBulkFilaLeida(f.Fila,
            Enumerable.Range(0, enc.Count).Select(i => f.Celdas.GetValueOrDefault(i)).ToList(), f.Error)).ToList());

        void Poner(Dictionary<int, string?> celdas, string nombre, JsonElement v)
        {
            if (!pos.TryGetValue(nombre, out var i)) { pos[nombre] = i = enc.Count; enc.Add(nombre); }
            celdas[i] = Limpio(v.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Array => string.Join("; ", v.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetRawText())),
                JsonValueKind.Number => v.GetRawText() is var r && !r.Contains('e', StringComparison.OrdinalIgnoreCase) ? r.Replace('.', ',') : v.GetRawText(),
                _ => v.GetRawText()
            });
        }
    }

    private static string? Limpio(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        // jsonb no admite el caracter nulo: un archivo danado no puede tumbar la carga.
        var t = s.Replace(EspacioDuro, ' ').Replace("\0", string.Empty).Trim();
        return t.Length == 0 ? null : t.Length > 4000 ? t[..4000] : t;
    }
}
