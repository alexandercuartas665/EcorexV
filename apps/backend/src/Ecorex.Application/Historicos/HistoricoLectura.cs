using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Historicos;

/// <summary>Papel que cumple una columna de un Historico. El motor lee por papel, no por nombre: la columna se puede renombrar.</summary>
public sealed record HistoricoPapel(string Clave, string Nombre, DataContainerColumnType Tipo, bool Obligatorio, string Ayuda, string[] Sinonimos);

public static class HistoricoPapeles
{
    public const int Fecha = 0, Documento = 1, Articulo = 2, Cantidad = 3, Cliente = 4, Bodega = 5, Precio = 6, Costo = 7, Proveedor = 8, Entrega = 9;

    public static readonly IReadOnlyList<HistoricoPapel> Todos =
    [
        new("fecha", "Fecha de la venta", DataContainerColumnType.Date, true, "Ordena la historia", ["fecha", "fechaventa", "fechafactura", "fechadelaventa", "date", "fec"]),
        new("documento", "Factura y l\u00ednea", DataContainerColumnType.Text, true, "Evita duplicados", ["facturaylinea", "factura", "documento", "numerofactura", "nrofactura", "id", "consecutivo"]),
        new("articulo", "Art\u00edculo", DataContainerColumnType.Text, true, "", ["articulo", "producto", "item", "referencia", "sku", "codigo", "codigoarticulo", "codproducto"]),
        new("cantidad", "Cantidad", DataContainerColumnType.Decimal, true, "", ["cantidad", "cant", "unidades", "qty", "cantidadvendida"]),
        new("cliente", "Qui\u00e9n compr\u00f3", DataContainerColumnType.Text, false, "", ["quiencompro", "cliente", "comprador", "tercero"]),
        new("bodega", "Bodega", DataContainerColumnType.Text, false, "", ["bodega", "almacen", "sede", "sucursal"]),
        new("precio", "Precio", DataContainerColumnType.Decimal, false, "", ["precio", "preciounitario", "valorunitario", "vrunitario"]),
        new("costo", "Costo", DataContainerColumnType.Decimal, false, "", ["costo", "costounitario"]),
        new("proveedor", "Proveedor", DataContainerColumnType.Text, false, "", ["proveedor"]),
        new("entrega", "D\u00edas de entrega", DataContainerColumnType.Number, false, "", ["diasdeentrega", "diasentrega", "entrega", "leadtime"])
    ];

    public static int Indice(string clave)
    {
        for (var i = 0; i < Todos.Count; i++) { if (Todos[i].Clave == clave) { return i; } }
        return -1;
    }

    /// <summary>Solo letras y numeros, en minuscula y sin tildes: "Fecha de la Venta" y "FECHA_DE_LA_VENTA" son lo mismo.</summary>
    public static string Normalizar(string? texto)
    {
        var sb = new StringBuilder();
        foreach (var c in (texto ?? "").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) { continue; }
            if (char.IsLetterOrDigit(c)) { sb.Append(char.ToLowerInvariant(c)); }
        }
        return sb.ToString();
    }

    /// <summary>Propone que columna del archivo va en cada papel. Documento puede llevar dos: factura y linea.</summary>
    public static Dictionary<string, List<string>> Sugerir(IReadOnlyList<string> encabezados)
    {
        var norm = encabezados.Select(e => (Original: e, Limpio: Normalizar(e))).ToList();
        var usados = new HashSet<string>();
        var r = new Dictionary<string, List<string>>();
        foreach (var p in Todos)
        {
            foreach (var s in p.Sinonimos.Prepend(Normalizar(p.Nombre)))
            {
                var hit = norm.FirstOrDefault(n => n.Limpio == s && !usados.Contains(n.Original));
                if (hit.Original is null) { continue; }
                usados.Add(hit.Original);
                r[p.Clave] = [hit.Original];
                break;
            }
        }
        if (r.TryGetValue("documento", out var doc) && Normalizar(doc[0]) != "facturaylinea")
        {
            var linea = norm.FirstOrDefault(n => n.Limpio is "linea" or "renglon" or "nrolinea" or "numerolinea" or "item" && !usados.Contains(n.Original));
            if (linea.Original is not null) { doc.Add(linea.Original); }
        }
        return r;
    }
}

/// <summary>Como leer un archivo: que columna va en cada papel y como vienen escritos los numeros y las fechas.</summary>
public sealed class HistoricoMapeo
{
    public char Separador { get; set; } = ';';
    public bool ComaDecimal { get; set; } = true;
    /// <summary>true = 12/10/2026 es 10 de diciembre. Las fechas que empiezan por el anio se reconocen siempre.</summary>
    public bool MesPrimero { get; set; }
    /// <summary>Papel -> columnas del archivo (documento puede llevar varias). Los campos propios usan "x:" + Id de columna.</summary>
    public Dictionary<string, List<string>> Columnas { get; set; } = [];

    public string ToJson() => JsonSerializer.Serialize(this);
    public static HistoricoMapeo FromJson(string? json) => string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<HistoricoMapeo>(json) ?? new();

    public IReadOnlyList<string> Faltantes()
        => HistoricoPapeles.Todos.Where(p => p.Obligatorio && (!Columnas.TryGetValue(p.Clave, out var c) || c.Count == 0)).Select(p => p.Nombre).ToList();
}

/// <summary>Un registro ya interpretado, listo para guardar.</summary>
public sealed record HistoricoFila(
    byte[] Clave, string Documento, DateOnly Fecha, string Articulo, decimal Cantidad, string? Bodega, decimal? Precio,
    decimal? Costo, string? Cliente, string? Proveedor, int? DiasEntrega, string? ExtrasJson);

/// <summary>
/// Convierte textos en un registro. Nada se adivina en silencio: lo que no se entiende se rechaza con su motivo, en vez
/// de guardar un numero o una fecha equivocados.
/// </summary>
public sealed class HistoricoInterprete
{
    private readonly int[][] _idx;
    private readonly List<(string ColumnId, int[] Idx)> _extras = [];
    private readonly bool _comaDecimal;
    private readonly bool _mesPrimero;

    public HistoricoInterprete(HistoricoMapeo mapeo, IReadOnlyList<string> encabezados)
    {
        _comaDecimal = mapeo.ComaDecimal;
        _mesPrimero = mapeo.MesPrimero;
        var pos = new Dictionary<string, int>();
        for (var i = 0; i < encabezados.Count; i++) { pos.TryAdd(encabezados[i], i); }
        int[] Buscar(List<string> cols) => cols.Where(pos.ContainsKey).Select(c => pos[c]).ToArray();
        _idx = HistoricoPapeles.Todos.Select(p => mapeo.Columnas.TryGetValue(p.Clave, out var c) ? Buscar(c) : []).ToArray();
        foreach (var (k, c) in mapeo.Columnas)
        {
            if (k.StartsWith("x:", StringComparison.Ordinal)) { _extras.Add((k[2..], Buscar(c))); }
        }
    }

    private static string? Valor(IReadOnlyList<string?> v, int[] idx)
    {
        if (idx.Length == 0) { return null; }
        if (idx.Length == 1) { var s = idx[0] < v.Count ? v[idx[0]]?.Trim() : null; return string.IsNullOrEmpty(s) ? null : s; }
        var partes = idx.Select(i => i < v.Count ? (v[i] ?? "").Trim() : "").ToArray();
        // Un identificador de varias columnas necesita todas: con una vacia, dos lineas distintas parecerian la misma.
        return partes.Any(p => p.Length == 0) ? null : string.Join("-", partes);
    }

    public HistoricoFila? Leer(IReadOnlyList<string?> v, out string? motivo)
    {
        motivo = null;
        var fechaTxt = Valor(v, _idx[HistoricoPapeles.Fecha]);
        if (fechaTxt is null || !TryFecha(fechaTxt, _mesPrimero, out var fecha)) { motivo = fechaTxt is null ? "No trae fecha" : $"No se entiende la fecha \"{Corto(fechaTxt)}\""; return null; }
        var doc = Valor(v, _idx[HistoricoPapeles.Documento]);
        if (doc is null) { motivo = "No trae factura y l\u00ednea"; return null; }
        var art = Valor(v, _idx[HistoricoPapeles.Articulo]);
        if (art is null) { motivo = "No trae art\u00edculo"; return null; }
        var cantTxt = Valor(v, _idx[HistoricoPapeles.Cantidad]);
        if (cantTxt is null || !TryNumero(cantTxt, _comaDecimal, out var cant)) { motivo = cantTxt is null ? "No trae cantidad" : $"No se entiende la cantidad \"{Corto(cantTxt)}\""; return null; }

        decimal? precio = null, costo = null; int? dias = null;
        if (Valor(v, _idx[HistoricoPapeles.Precio]) is { } p) { if (!TryNumero(p, _comaDecimal, out var n)) { motivo = $"No se entiende el precio \"{Corto(p)}\""; return null; } precio = n; }
        if (Valor(v, _idx[HistoricoPapeles.Costo]) is { } c) { if (!TryNumero(c, _comaDecimal, out var n)) { motivo = $"No se entiende el costo \"{Corto(c)}\""; return null; } costo = n; }
        if (Valor(v, _idx[HistoricoPapeles.Entrega]) is { } e) { if (!TryNumero(e, _comaDecimal, out var n) || Math.Abs(n) > 36500) { motivo = $"No se entienden los d\u00edas de entrega \"{Corto(e)}\""; return null; } dias = (int)Math.Round(n); }

        var cliente = Valor(v, _idx[HistoricoPapeles.Cliente]);
        var bodega = Valor(v, _idx[HistoricoPapeles.Bodega]);
        var prov = Valor(v, _idx[HistoricoPapeles.Proveedor]);
        if (doc.Length > 200 || art.Length > 120 || bodega?.Length > 80 || cliente?.Length > 160 || prov?.Length > 160) { motivo = "Un texto es demasiado largo"; return null; }

        string? extras = null;
        if (_extras.Count > 0)
        {
            var d = new Dictionary<string, string>();
            foreach (var (col, idx) in _extras) { if (Valor(v, idx) is { } x) { d[col] = x; } }
            if (d.Count > 0) { extras = JsonSerializer.Serialize(d); }
        }
        return new HistoricoFila(Huella(doc), doc, fecha, art, cant, bodega, precio, costo, cliente, prov, dias, extras);
    }

    private static byte[] Huella(string documento)
        => SHA256.HashData(Encoding.UTF8.GetBytes(documento.ToUpperInvariant()))[..16];

    private static string Corto(string s) => s.Length > 30 ? s[..30] + "..." : s;

    /// <summary>Acepta 2026-12-10, 20261210, 10/12/2026 (o 12/10/2026 si el mes va primero), con hora o sin ella.</summary>
    public static bool TryFecha(string texto, bool mesPrimero, out DateOnly fecha)
    {
        fecha = default;
        var t = texto.AsSpan().Trim();
        var corte = t.IndexOfAny(' ', 'T');
        if (corte > 0) { t = t[..corte]; }
        if (t.Length == 8 && int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var n))
        {
            return Armar(n / 10000, n / 100 % 100, n % 100, out fecha);
        }
        Span<int> partes = stackalloc int[3];
        var k = 0; var largo0 = 0; var ini = 0;
        for (var i = 0; i <= t.Length; i++)
        {
            if (i < t.Length && char.IsAsciiDigit(t[i])) { continue; }
            if (i < t.Length && t[i] is not ('/' or '-' or '.')) { return false; }
            if (k == 3 || !int.TryParse(t[ini..i], NumberStyles.None, CultureInfo.InvariantCulture, out var x)) { return false; }
            if (k == 0) { largo0 = i - ini; }
            partes[k++] = x; ini = i + 1;
        }
        if (k != 3) { return false; }
        if (largo0 == 4) { return Armar(partes[0], partes[1], partes[2], out fecha); }
        var anio = partes[2] < 100 ? 2000 + partes[2] : partes[2];
        return mesPrimero ? Armar(anio, partes[0], partes[1], out fecha) : Armar(anio, partes[1], partes[0], out fecha);
    }

    private static bool Armar(int a, int m, int d, out DateOnly f)
    {
        f = default;
        if (a is < 1990 or > 2100 || m is < 1 or > 12 || d < 1 || d > DateTime.DaysInMonth(a, m)) { return false; }
        f = new DateOnly(a, m, d);
        return true;
    }

    /// <summary>"1.234,56" con coma decimal, "1,234.56" con punto. Un separador donde no toca se RECHAZA: "12.5" leido como
    /// 125 seria un error que nadie veria.</summary>
    public static bool TryNumero(string texto, bool comaDecimal, out decimal valor)
    {
        valor = 0;
        var t = texto.Trim().Replace("$", "").Replace(" ", "").Replace("\u00a0", "");
        var negativo = false;
        if (t.StartsWith('(') && t.EndsWith(')')) { negativo = true; t = t[1..^1]; }
        if (t.StartsWith('-')) { negativo = !negativo; t = t[1..]; }
        char dec = comaDecimal ? ',' : '.', mil = comaDecimal ? '.' : ',';
        var i = t.IndexOf(dec);
        var entero = i < 0 ? t : t[..i];
        var fraccion = i < 0 ? "" : t[(i + 1)..];
        if (entero.Contains(mil))
        {
            var g = entero.Split(mil);
            if (g[0].Length is < 1 or > 3 || g.Skip(1).Any(x => x.Length != 3)) { return false; }
            entero = string.Concat(g);
        }
        if (entero.Length + fraccion.Length == 0 || entero.Any(x => !char.IsAsciiDigit(x)) || fraccion.Any(x => !char.IsAsciiDigit(x))) { return false; }
        if (!decimal.TryParse($"{(entero.Length == 0 ? "0" : entero)}.{(fraccion.Length == 0 ? "0" : fraccion)}", NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor)) { return false; }
        valor = Math.Round(negativo ? -valor : valor, 4);
        return Math.Abs(valor) < 100_000_000_000_000m;
    }

    /// <summary>Mira una muestra y deduce si el decimal es coma o punto. Sin pistas, coma (Colombia) salvo que se diga otra cosa.</summary>
    public static bool DetectarComaDecimal(IEnumerable<string?> muestra, bool sinPistas = true)
    {
        int coma = 0, punto = 0;
        foreach (var s in muestra)
        {
            if (string.IsNullOrWhiteSpace(s)) { continue; }
            int uc = s.LastIndexOf(','), up = s.LastIndexOf('.');
            if (uc >= 0 && up >= 0) { if (uc > up) { coma++; } else { punto++; } continue; }
            var u = Math.Max(uc, up);
            if (u < 0) { continue; }
            var sep = s[u];
            var unico = s.IndexOf(sep) == u;
            var decs = s.Trim().Length - 1 - s.TrimStart().LastIndexOf(sep);
            if (unico && decs != 3) { if (sep == ',') { coma++; } else { punto++; } }
            else if (!unico) { if (sep == ',') { punto++; } else { coma++; } }
        }
        return coma == punto ? sinPistas : coma > punto;
    }

    /// <summary>Mira una muestra y deduce si el mes va primero. Sin pistas, el dia va primero.</summary>
    public static bool DetectarMesPrimero(IEnumerable<string?> muestra)
    {
        int dia = 0, mes = 0;
        foreach (var s in muestra)
        {
            var p = (s ?? "").Trim().Split('/', '-', '.', ' ');
            if (p.Length < 3 || p[0].Length > 2 || !int.TryParse(p[0], out var a) || !int.TryParse(p[1], out var b)) { continue; }
            if (a > 12) { dia++; }
            if (b > 12) { mes++; }
        }
        return mes > dia;
    }
}

/// <summary>Lector de CSV por flujo: nunca carga el archivo entero en memoria.</summary>
public static class HistoricoCsv
{
    public static char DetectarSeparador(string primeraLinea)
        => new[] { ';', ',', '\t', '|' }.OrderByDescending(s => primeraLinea.Count(c => c == s)).First();

    /// <summary>UTF-8 si los primeros bytes lo son; si no, Latin-1 (lo que guarda Excel en espanol).</summary>
    public static Encoding DetectarCodificacion(Stream s)
    {
        var buf = new byte[65536];
        var n = s.ReadAtLeast(buf, buf.Length, throwOnEndOfStream: false);
        s.Position = 0;
        var utf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
        // El corte puede caer a mitad de un caracter: se le quitan hasta 3 bytes del final.
        for (var quita = 0; quita <= 3 && quita <= n; quita++)
        {
            try { utf8.GetCharCount(buf, 0, n - quita); return new UTF8Encoding(false); }
            catch (DecoderFallbackException) { if (n < buf.Length) { break; } }
        }
        return Encoding.Latin1;
    }

    public static IEnumerable<List<string?>> Leer(TextReader r, char sep)
    {
        var buf = new char[65536];
        var fila = new List<string?>();
        var campo = new StringBuilder();
        bool comillas = false, cerrando = false, hayAlgo = false;
        int n;
        while ((n = r.Read(buf, 0, buf.Length)) > 0)
        {
            for (var i = 0; i < n; i++)
            {
                var c = buf[i];
                if (comillas)
                {
                    if (cerrando)
                    {
                        cerrando = false;
                        if (c == '"') { campo.Append('"'); continue; }
                        comillas = false;
                    }
                    else if (c == '"') { cerrando = true; continue; }
                    else { campo.Append(c); continue; }
                }
                if (c == '"' && campo.Length == 0) { comillas = true; hayAlgo = true; }
                else if (c == sep) { fila.Add(campo.ToString()); campo.Clear(); hayAlgo = true; }
                else if (c == '\n')
                {
                    if (hayAlgo || campo.Length > 0) { fila.Add(campo.ToString()); yield return fila; fila = new List<string?>(fila.Count); }
                    campo.Clear(); hayAlgo = false;
                }
                else if (c != '\r') { campo.Append(c); }
            }
        }
        if (hayAlgo || campo.Length > 0) { fila.Add(campo.ToString()); yield return fila; }
    }
}

/// <summary>Primer vistazo a un archivo: encabezados, muestra y como leerlo.</summary>
public sealed record HistoricoVistazo(IReadOnlyList<string> Encabezados, IReadOnlyList<IReadOnlyList<string?>> Muestra, HistoricoMapeo Sugerido);

/// <summary>Archivo de ventas abierto por flujo (CSV/TXT).</summary>
public sealed class HistoricoArchivo : IDisposable
{
    private readonly StreamReader _r;
    private readonly IEnumerator<List<string?>> _filas;

    public IReadOnlyList<string> Encabezados { get; }

    public HistoricoArchivo(string ruta, char separador)
    {
        var s = File.OpenRead(ruta);
        _r = new StreamReader(s, HistoricoCsv.DetectarCodificacion(s));
        _filas = HistoricoCsv.Leer(_r, separador).GetEnumerator();
        Encabezados = _filas.MoveNext() ? Nombrar(_filas.Current) : [];
    }

    public bool Siguiente(out List<string?> fila)
    {
        if (_filas.MoveNext()) { fila = _filas.Current; return true; }
        fila = [];
        return false;
    }

    public void Dispose() { _filas.Dispose(); _r.Dispose(); }

    // Sin nombre o repetido: se numera, para que cada columna se pueda elegir.
    private static List<string> Nombrar(List<string?> fila)
    {
        var r = new List<string>();
        for (var i = 0; i < fila.Count; i++)
        {
            var n = (fila[i] ?? "").Trim().TrimStart('\ufeff');
            if (n.Length == 0) { n = $"Columna {i + 1}"; }
            if (r.Contains(n)) { n = $"{n} ({i + 1})"; }
            r.Add(n);
        }
        return r;
    }

    public static HistoricoVistazo Vistazo(string ruta)
    {
        char sep;
        using (var s = File.OpenRead(ruta))
        using (var r = new StreamReader(s, HistoricoCsv.DetectarCodificacion(s))) { sep = HistoricoCsv.DetectarSeparador(r.ReadLine() ?? ""); }
        using var a = new HistoricoArchivo(ruta, sep);
        var muestra = new List<IReadOnlyList<string?>>();
        while (muestra.Count < 2000 && a.Siguiente(out var f)) { muestra.Add(f); }
        var m = new HistoricoMapeo { Separador = sep, Columnas = HistoricoPapeles.Sugerir(a.Encabezados) };
        Deducir(m, a.Encabezados, muestra);
        return new HistoricoVistazo(a.Encabezados, muestra, m);
    }

    /// <summary>Deduce el decimal y el orden de la fecha a partir de las columnas elegidas.</summary>
    public static void Deducir(HistoricoMapeo m, IReadOnlyList<string> encabezados, IReadOnlyList<IReadOnlyList<string?>> muestra)
    {
        IEnumerable<string?> Col(string papel) => m.Columnas.TryGetValue(papel, out var c) && c.Count > 0 && Pos(c[0]) is var p and >= 0 ? muestra.Select(f => p < f.Count ? f[p] : null) : [];
        int Pos(string nombre) { for (var i = 0; i < encabezados.Count; i++) { if (encabezados[i] == nombre) { return i; } } return -1; }
        m.ComaDecimal = HistoricoInterprete.DetectarComaDecimal(Col("cantidad").Concat(Col("precio")).Concat(Col("costo")));
        m.MesPrimero = HistoricoInterprete.DetectarMesPrimero(Col("fecha"));
    }
}