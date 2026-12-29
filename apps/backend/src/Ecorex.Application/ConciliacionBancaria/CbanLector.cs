using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Ecorex.Domain.Entities;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Tabla cruda de un archivo: encabezado detectado y renglones. Las celdas son texto, decimal o fecha.</summary>
public sealed record CbanTabla(string Nombre, string Huella, string Preambulo, IReadOnlyList<string> Encabezado, IReadOnlyList<object?[]> Filas);

public sealed record CbanMensaje(string Tipo, string Texto);

public sealed record CbanRevision(IReadOnlyList<CbanMovimiento> Movimientos, IReadOnlyList<CbanMensaje> Mensajes, decimal? SaldoInicial, decimal? SaldoFinal)
{
    public bool HayError => Mensajes.Any(m => m.Tipo == "error");
    public string? PrimerError => Mensajes.FirstOrDefault(m => m.Tipo == "error")?.Texto;
}

/// <summary>Como leer el archivo: que columna es cada dato, el separador decimal y los saldos que la persona escribe.</summary>
public sealed record CbanLectura(IReadOnlyDictionary<string, string> Columnas, string Decimal, bool InvertirSigno, decimal? SaldoInicial, decimal? SaldoFinal, CbanPdfConfirmado? Pdf = null);

/// <summary>Lee extractos y auxiliares en Excel o CSV y los revisa antes de cargarlos. No toca la base de datos.</summary>
public static partial class CbanLector
{
    public const int MaxFilas = 50_000;
    public static readonly string[] CamposBanco = ["Fecha", "Descripci\u00f3n", "Referencia", "Valor", "Abono", "Cargo", "Saldo"];
    public static readonly string[] CamposLibros = ["Fecha", "Tipo", "Comprobante", "NIT", "Tercero", "Descripci\u00f3n", "D\u00e9bito", "Cr\u00e9dito", "Saldo"];
    public static string[] Campos(CbanLado lado) => lado == CbanLado.Banco ? CamposBanco : CamposLibros;

    private static readonly Dictionary<string, string[]> Alias = new(StringComparer.Ordinal)
    {
        ["Fecha"] = ["FECHA", "F. OPERACION", "FECHA OPERACION", "FECHA MOVIMIENTO", "FECHA TRANSACCION", "FECHA DOCUMENTO", "DIA"],
        ["Descripci\u00f3n"] = ["DESCRIPCION", "CONCEPTO", "DETALLE", "TRANSACCION", "OBSERVACION", "DESCRIPCION MOTIVO", "MOVIMIENTO"],
        ["Referencia"] = ["REFERENCIA", "REFERENCIA 1", "DOCUMENTO", "NO. DOCUMENTO", "NUMERO DOCUMENTO", "REF"],
        ["Valor"] = ["VALOR", "MONTO", "IMPORTE", "VALOR TOTAL"],
        ["Abono"] = ["ABONO", "ABONOS", "CREDITO", "CREDITOS", "DEPOSITO", "DEPOSITOS", "ENTRADAS"],
        ["Cargo"] = ["CARGO", "CARGOS", "DEBITO", "DEBITOS", "RETIRO", "RETIROS", "SALIDAS"],
        ["Saldo"] = ["SALDO", "SALDO FINAL", "NUEVO SALDO"],
        ["Tipo"] = ["TIPO", "TIPO COMPROBANTE", "TIPO DOC", "CLASE", "FUENTE"],
        ["Comprobante"] = ["COMPROBANTE", "NUMERO", "NUMERO COMPROBANTE", "DOCUMENTO", "CONSECUTIVO", "NO."],
        ["NIT"] = ["NIT", "IDENTIFICACION", "NIT TERCERO", "CEDULA"],
        ["Tercero"] = ["TERCERO", "NOMBRE TERCERO", "NOMBRE", "BENEFICIARIO", "RAZON SOCIAL"],
        ["D\u00e9bito"] = ["DEBITO", "DEBITOS", "DEBE", "VALOR DEBITO"],
        ["Cr\u00e9dito"] = ["CREDITO", "CREDITOS", "HABER", "VALOR CREDITO"],
    };

    // ------------------------------------------ Lectura ------------------------------------------

    /// <summary>Lee la primera hoja con datos. El error de lectura llega como texto para la persona.</summary>
    public static (CbanTabla? Tabla, string? Error) Leer(byte[] contenido, string nombre, CbanLado lado)
    {
        if (contenido.Length == 0) { return (null, "El archivo est\u00e1 vac\u00edo: no trae movimientos. Desc\u00e1rguelo de nuevo."); }
        var ext = Path.GetExtension(nombre).ToLowerInvariant();
        List<object?[]> filas;
        if (ext == ".xlsx")
        {
            // Un Excel con clave no es un zip: es un contenedor OLE.
            if (contenido.Length > 8 && contenido[0] == 0xD0 && contenido[1] == 0xCF) { return (null, "El archivo tiene clave o es de un Excel antiguo y no se puede leer. Qu\u00edtele la clave y gu\u00e1rdelo como .xlsx."); }
            try { filas = Excel(contenido); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return (null, "El archivo no se puede abrir como Excel. Desc\u00e1rguelo de nuevo o gu\u00e1rdelo como .xlsx."); }
        }
        else if (ext is ".csv" or ".txt") { filas = Csv(contenido); }
        else { return (null, "Solo se leen archivos de Excel (.xlsx) o de texto (.csv). Gu\u00e1rdelo en uno de esos formatos."); }

        if (filas.Count > MaxFilas) { return (null, $"El archivo tiene m\u00e1s de {MaxFilas:N0} renglones. Div\u00eddalo por mes."); }
        var h = BuscarEncabezado(filas, lado);
        if (h < 0) { return (null, "No se encontr\u00f3 la fila con los t\u00edtulos de las columnas (Fecha, Descripci\u00f3n, Valor...). Revise que el archivo sea el correcto."); }
        var hdr = new List<string>();
        foreach (var (c, i) in filas[h].Select((c, i) => (c, i)))
        {
            var t = Texto(c); if (t.Length == 0) { t = $"Columna {i + 1}"; }
            var u = t; var n = 2; while (hdr.Contains(u, StringComparer.OrdinalIgnoreCase)) { u = $"{t} ({n++})"; }
            hdr.Add(u);
        }
        var datos = filas.Skip(h + 1).Where(f => f.Any(c => Texto(c).Length > 0)).ToList();
        if (datos.Count == 0) { return (null, "El archivo est\u00e1 vac\u00edo: no trae movimientos. Desc\u00e1rguelo de nuevo."); }
        var pre = string.Join(" ", filas.Take(h).SelectMany(f => f).Select(Texto).Where(t => t.Length > 0));
        return (new(nombre, Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant(), pre, hdr, datos), null);
    }

    public static bool EsPdf(string nombre) => Path.GetExtension(nombre).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Extracto en PDF: las filas son las que reviso la persona y la huella es la del PDF. De aqui en adelante pasa por
    /// las mismas revisiones que un Excel.
    /// </summary>
    public static (CbanTabla? Tabla, CbanLectura? Lectura, string? Error) DesdePdf(byte[] contenido, string nombre, CbanLado lado, CbanLectura? l)
    {
        if (lado != CbanLado.Banco) { return (null, null, "El auxiliar se carga en Excel (.xlsx) o texto (.csv). En PDF solo se lee el extracto del banco."); }
        if (l?.Pdf is not { } pdf) { return (null, null, "El PDF todav\u00eda no se ha le\u00eddo."); }
        if (pdf.Filas.Count is 0 or > MaxFilas) { return (null, null, "En el PDF no se encontraron movimientos. Pida el extracto en Excel."); }
        List<string> hdr = ["Fecha", "Descripci\u00f3n", "Referencia", "Valor", "Saldo"];
        var t = new CbanTabla(nombre, Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant(), pdf.NumeroCuenta ?? "", hdr,
            pdf.Filas.Select(f => new object?[] { f.Fecha, f.Descripcion, f.Referencia, f.Valor, f.Saldo }).ToList());
        decimal? S(decimal? s) => l.InvertirSigno ? -s : s;
        return (t, l with { Columnas = Mapa(hdr, lado), Decimal = ",", SaldoInicial = S(pdf.SaldoInicial), SaldoFinal = S(pdf.SaldoFinal) }, null);
    }

    private static List<object?[]> Excel(byte[] contenido)
    {
        using var ms = new MemoryStream(contenido);
        using var wb = new XLWorkbook(ms);
        foreach (var ws in wb.Worksheets.Where(w => w.Visibility == XLWorksheetVisibility.Visible))
        {
            if (ws.RangeUsed() is not { } r || r.RowCount() < 2) { continue; }
            int cols = r.LastColumn().ColumnNumber(), filas = r.LastRow().RowNumber();
            var res = new List<object?[]>();
            for (var i = 1; i <= Math.Min(filas, MaxFilas + 1); i++)
            {
                var f = new object?[cols];
                for (var j = 1; j <= cols; j++)
                {
                    var v = ws.Cell(i, j).Value;
                    f[j - 1] = v.IsBlank ? null : v.IsNumber ? (decimal)v.GetNumber() : v.IsDateTime ? DateOnly.FromDateTime(v.GetDateTime()) : v.ToString(CultureInfo.InvariantCulture);
                }
                res.Add(f);
            }
            return res;
        }
        return [];
    }

    private static List<object?[]> Csv(byte[] contenido)
    {
        string s;
        try { s = new UTF8Encoding(false, true).GetString(contenido); }
        catch (DecoderFallbackException) { s = Encoding.Latin1.GetString(contenido); }
        s = s.TrimStart('\uFEFF');
        var muestra = string.Join('\n', s.Split('\n').Take(20));
        var sep = new[] { ';', '\t', '|', ',' }.MaxBy(c => muestra.Count(z => z == c));
        var filas = new List<object?[]>(); var fila = new List<object?>(); var sb = new StringBuilder(); var q = false;
        void Celda() { fila.Add(sb.ToString().Trim()); sb.Clear(); }
        void Fila() { Celda(); filas.Add(fila.ToArray()); fila.Clear(); }
        for (var i = 0; i < s.Length && filas.Count <= MaxFilas; i++)
        {
            var ch = s[i];
            if (q) { if (ch == '"') { if (i + 1 < s.Length && s[i + 1] == '"') { sb.Append('"'); i++; } else { q = false; } } else { sb.Append(ch); } }
            else if (ch == '"' && sb.Length == 0) { q = true; }
            else if (ch == sep) { Celda(); }
            else if (ch == '\n') { Fila(); }
            else if (ch != '\r') { sb.Append(ch); }
        }
        if (sb.Length > 0 || fila.Count > 0) { Fila(); }
        return filas;
    }

    private static int BuscarEncabezado(List<object?[]> filas, CbanLado lado)
    {
        int mejor = -1, puntos = 0;
        for (var i = 0; i < Math.Min(filas.Count, 40); i++)
        {
            var hs = filas[i].Select(Texto).ToList();
            var m = Mapa(hs, lado);
            if (m.ContainsKey("Fecha") && m.Count >= 3 && m.Count > puntos) { mejor = i; puntos = m.Count; }
        }
        if (mejor >= 0) { return mejor; }
        // Titulos desconocidos: la fila de texto justo antes de la primera que tiene una fecha; la persona elige las columnas.
        var f = filas.FindIndex(r => r.Any(c => Fecha(c) is not null) && r.Count(c => Texto(c).Length > 0) >= 3);
        return f > 0 && filas[f - 1].Count(c => Texto(c).Length > 0) >= 3 ? f - 1 : -1;
    }

    private static Dictionary<string, string> Mapa(IReadOnlyList<string> hdr, CbanLado lado)
    {
        var m = new Dictionary<string, string>(StringComparer.Ordinal); var usadas = new HashSet<int>();
        foreach (var campo in Campos(lado))
        {
            foreach (var a in Alias[campo])
            {
                var i = Enumerable.Range(0, hdr.Count).Where(z => !usadas.Contains(z) && Norm(hdr[z]) == a).DefaultIfEmpty(-1).First();
                if (i >= 0) { m[campo] = hdr[i]; usadas.Add(i); break; }
            }
        }
        return m;
    }

    /// <summary>Columnas que dice la plantilla; lo que falte se reconoce por el nombre.</summary>
    public static IReadOnlyDictionary<string, string> Columnas(CbanTabla t, CbanLado lado, CbanPlantilla? plantilla)
    {
        var m = Mapa(t.Encabezado, lado);
        if (lado == CbanLado.Banco && !string.IsNullOrEmpty(plantilla?.ColumnasJson))
        {
            foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, string>>(plantilla.ColumnasJson) ?? new())
            {
                if (t.Encabezado.FirstOrDefault(h => Norm(h) == Norm(v)) is string h) { m[k] = h; }
            }
        }
        return m;
    }

    // ------------------------------------------ Revision ------------------------------------------

    public static CbanRevision Revisar(CbanConciliacion c, CbanCuenta cuenta, IReadOnlyList<CbanCuenta> otras, CbanTabla t, CbanLado lado, CbanLectura l)
    {
        var msgs = new List<CbanMensaje>(); var movs = new List<CbanMovimiento>(); var saldos = new List<decimal?>();
        var moneda = cuenta.Tipo == CbanTipoCuenta.Dolares && lado == CbanLado.Banco ? "US$" : "$";
        string P(decimal n) => Plata(n, moneda);
        void E(string s) => msgs.Add(new("error", s));
        void W(string s) => msgs.Add(new("aviso", s));
        void O(string s) => msgs.Add(new("ok", s));
        CbanRevision Fin(decimal? i = null, decimal? f = null) => new(movs, msgs, i, f);

        if (c.Archivos.Any(a => a.Huella == t.Huella)) { E($"El archivo {t.Nombre} ya se carg\u00f3 en esta conciliaci\u00f3n. No se vuelve a cargar."); return Fin(); }
        if (c.EsPrimerMes && !c.TieneSaldosIniciales) { E("Es el primer mes de esta cuenta. Escriba antes los saldos iniciales."); return Fin(); }
        var pre = Digitos(t.Preambulo);
        if (lado == CbanLado.Banco && Digitos(cuenta.Numero) is { Length: >= 6 } mio && !pre.Contains(mio, StringComparison.Ordinal)
            && otras.FirstOrDefault(o => o.Id != cuenta.Id && Digitos(o.Numero) is { Length: >= 6 } d && pre.Contains(d, StringComparison.Ordinal)) is { } otra)
        {
            E($"El archivo es de la cuenta {otra.Numero} y esta conciliaci\u00f3n es de la cuenta {cuenta.Numero}. Elija el archivo correcto."); return Fin();
        }

        int Ix(string campo) => l.Columnas.TryGetValue(campo, out var h) && !string.IsNullOrEmpty(h) ? Enumerable.Range(0, t.Encabezado.Count).Where(i => t.Encabezado[i] == h).DefaultIfEmpty(-1).First() : -1;
        var falta = (lado == CbanLado.Banco ? new[] { "Fecha", "Descripci\u00f3n" } : ["Fecha", "Comprobante", "D\u00e9bito", "Cr\u00e9dito"]).Where(k => Ix(k) < 0).ToList();
        if (lado == CbanLado.Banco && Ix("Valor") < 0 && (Ix("Abono") < 0 || Ix("Cargo") < 0)) { falta.Add("Valor (o Abono y Cargo)"); }
        if (falta.Count > 0) { E($"Falta decir en qu\u00e9 columna est\u00e1: {string.Join(", ", falta)}. El\u00edjala en la lista de columnas."); return Fin(); }

        int malos = 0, cero = 0, orden = 0; string? ejemplo = null;
        object? C(object?[] f, string campo) { var i = Ix(campo); return i >= 0 && i < f.Length ? f[i] : null; }
        string? S(object?[] f, string campo, int max) { var s = Texto(C(f, campo)); return s.Length == 0 ? null : s.Length > max ? s[..max] : s; }
        foreach (var f in t.Filas)
        {
            var crudos = (lado == CbanLado.Banco ? new[] { "Valor", "Abono", "Cargo" } : ["D\u00e9bito", "Cr\u00e9dito"]).Select(k => (k, Celda: C(f, k))).Where(z => Texto(z.Celda).Length > 0).ToDictionary(z => z.k, z => z.Celda);
            var texto = Texto(C(f, "Fecha"));
            var fecha = Fecha(C(f, "Fecha"));
            // Totales, notas al pie y saldos sueltos no son movimientos.
            if (fecha is null && (crudos.Count == 0 || Norm(texto).StartsWith("TOTAL", StringComparison.Ordinal) || Norm(texto).StartsWith("SALDO", StringComparison.Ordinal)
                || f.Any(z => z is string s && Norm(s).StartsWith("TOTAL", StringComparison.Ordinal)))) { continue; }
            var nums = crudos.ToDictionary(z => z.Key, z => Numero(z.Value, l.Decimal));
            if (fecha is null || nums.Values.Any(v => v is null)) { malos++; ejemplo ??= fecha is null ? $"la fecha \"{texto}\"" : $"el valor \"{Texto(crudos.First(z => nums[z.Key] is null).Value)}\""; continue; }
            decimal v = lado == CbanLado.Libros ? (nums.GetValueOrDefault("D\u00e9bito") ?? 0) - (nums.GetValueOrDefault("Cr\u00e9dito") ?? 0)
                : nums.TryGetValue("Valor", out var vv) && vv is not null and not 0 ? vv.Value : Math.Abs(nums.GetValueOrDefault("Abono") ?? 0) - Math.Abs(nums.GetValueOrDefault("Cargo") ?? 0);
            v = Math.Round(v, 2, MidpointRounding.AwayFromZero);
            if (l.InvertirSigno && lado == CbanLado.Banco) { v = -v; }
            if (v == 0) { cero++; continue; }
            movs.Add(new()
            {
                Lado = lado,
                Fecha = fecha.Value,
                Valor = v,
                Orden = orden++,
                Descripcion = S(f, "Descripci\u00f3n", 500) ?? S(f, "Tercero", 500) ?? "Sin descripci\u00f3n",
                Referencia = lado == CbanLado.Banco ? S(f, "Referencia", 100) : null,
                TipoComprobante = lado == CbanLado.Libros ? S(f, "Tipo", 20) : null,
                Comprobante = lado == CbanLado.Libros ? S(f, "Comprobante", 60) : null,
                Tercero = lado == CbanLado.Libros ? S(f, "Tercero", 200) : null,
                Nit = lado == CbanLado.Libros ? S(f, "NIT", 30) : null
            });
            saldos.Add(Numero(C(f, "Saldo"), l.Decimal) is decimal sd ? Math.Round(l.InvertirSigno && lado == CbanLado.Banco ? -sd : sd, 2) : null);
        }
        if (malos > 0) { E($"{malos} de {movs.Count + malos + cero} renglones no se pueden leer, por ejemplo {ejemplo}. Revise las columnas y el separador decimal ({(l.Decimal == "," ? "coma" : "punto")})."); return Fin(); }
        if (movs.Count == 0) { E("El archivo no trae movimientos."); return Fin(); }

        var fuera = movs.Where(m => m.Fecha.Year != c.Periodo.Year || m.Fecha.Month != c.Periodo.Month).ToList();
        if (fuera.Count == movs.Count) { E($"El archivo es de {Mes(movs[0].Fecha)} y esta conciliaci\u00f3n es de {Mes(c.Periodo)}. Elija el archivo del mes correcto."); return Fin(); }
        if (fuera.Count > 0) { E($"{fuera.Count} movimientos no son de {Mes(c.Periodo)}, por ejemplo el del {Dia(fuera[0].Fecha)}. Descargue el archivo solo de ese mes."); return Fin(); }
        O($"{Cuantos(movs.Count, "movimiento le\u00eddo", "movimientos le\u00eddos")}, del {Dia(movs.Min(m => m.Fecha))} al {Dia(movs.Max(m => m.Fecha))}.");
        if (cero > 0) { W(cero == 1 ? "1 rengl\u00f3n con valor cero: no se carga." : $"{cero} renglones con valor cero: no se cargan."); }

        // Saldos: los que escribe la persona mandan; si no, los del archivo cuando la columna Saldo va corriendo renglon por renglon.
        var (ai, af) = Saldos(movs, saldos);
        decimal? ini = l.SaldoInicial ?? ai, fin = l.SaldoFinal ?? af;
        var ya = c.Movimientos.Where(m => m.Lado == lado && !m.DeMesAnterior).ToList();
        var abre = lado == CbanLado.Banco ? c.SaldoInicialBanco : c.SaldoInicialLibros;
        var hoy = lado == CbanLado.Banco ? c.SaldoFinalBanco : c.SaldoFinalLibros;
        var continua = ya.Count > 0 && ini is not null && ini == hoy && ini != abre;
        ini ??= abre;
        var quien = lado == CbanLado.Banco ? "extracto" : "auxiliar";
        if (ini is null) { E($"El archivo no dice con qu\u00e9 saldo empieza. Escriba el saldo inicial del {quien}."); return Fin(); }
        var calc = ini.Value + movs.Sum(m => m.Valor);
        if (fin is null)
        {
            // Sin saldo final no hay como saber si falta un renglon: en el extracto se exige.
            if (lado == CbanLado.Banco) { E($"El archivo no trae un saldo que se pueda comprobar. Escriba el saldo final que dice el extracto: con estos movimientos da {P(calc)}."); return Fin(ini); }
            W($"El auxiliar no trae un saldo que se pueda comprobar. Con estos movimientos termina en {P(calc)}: comp\u00e1relo con el programa contable.");
            fin = calc;
        }
        else if (calc != fin) { E($"El {quien} no cuadra: saldo inicial {P(ini.Value)} m\u00e1s movimientos da {P(calc)}, pero el saldo final dice {P(fin.Value)}. Diferencia: {P(calc - fin.Value)}. Falta o sobra un rengl\u00f3n{(l.Pdf is null ? "" : ", o la IA ley\u00f3 mal un valor: comp\u00e1relo con el PDF")}."); }
        else { O($"Saldo inicial {P(ini.Value)} m\u00e1s movimientos da el saldo final {P(fin.Value)}."); }
        if (continua) { O("Empieza donde termin\u00f3 el archivo anterior."); }
        else if (abre is decimal a0 && a0 != ini)
        {
            E($"El saldo inicial del {quien} es {P(ini.Value)} y el mes anterior cerr\u00f3 {(lado == CbanLado.Banco ? "en" : "en libros con")} {P(a0)}. Diferencia: {P(ini.Value - a0)}."
                + (lado == CbanLado.Libros ? " Falta registrar comprobantes del mes anterior en el programa contable." : ""));
        }
        else if (abre is not null) { O(lado == CbanLado.Banco ? "El saldo inicial es igual al cierre del mes anterior." : "El saldo inicial del auxiliar es igual al cierre del mes anterior en libros."); }

        if (ya.Count > 0 && !continua)
        {
            (DateOnly, string?, string?, string?, decimal) K(CbanMovimiento m) => lado == CbanLado.Banco ? (m.Fecha, m.Referencia, m.Descripcion, null, m.Valor) : (m.Fecha, m.TipoComprobante, m.Comprobante, m.Tercero, m.Valor);
            var cu = ya.GroupBy(K).ToDictionary(g => g.Key, g => g.Count());
            var nue = movs.Where(m => { var k = K(m); if (cu.GetValueOrDefault(k) > 0) { cu[k]--; return false; } return true; }).ToList();
            var perdidos = cu.Values.Sum();
            if (perdidos > 0) { E($"{perdidos} movimientos ya cargados no est\u00e1n en este archivo. Si el {quien} cambi\u00f3, anule la conciliaci\u00f3n y empiece de nuevo con el archivo corregido."); }
            W($"{movs.Count - nue.Count} movimientos ya estaban cargados y no se repiten. Entran {nue.Count} nuevos.");
            movs = nue;
        }
        return Fin(ini, fin);
    }

    private static (decimal? Ini, decimal? Fin) Saldos(List<CbanMovimiento> ms, List<decimal?> s)
    {
        if (s.Count == 0 || s.Any(z => z is null)) { return (null, null); }
        if (Enumerable.Range(1, s.Count - 1).All(i => s[i - 1] + ms[i].Valor == s[i])) { return (s[0] - ms[0].Valor, s[^1]); }
        // Del mas nuevo al mas viejo, como lo entregan algunos portales.
        if (Enumerable.Range(0, s.Count - 1).All(i => s[i + 1] + ms[i].Valor == s[i])) { return (s[^1] - ms[^1].Valor, s[0]); }
        return (null, null);
    }

    /// <summary>Partidas iniciales del primer mes: comprobantes en libros que el banco no habia reflejado.</summary>
    public static (IReadOnlyList<CbanMovimiento> Partidas, string? Error) Partidas(CbanTabla t, string dec, DateOnly periodo)
    {
        var m = Mapa(t.Encabezado, CbanLado.Libros);
        if (!m.ContainsKey("D\u00e9bito") && t.Encabezado.FirstOrDefault(h => Alias["Valor"].Contains(Norm(h))) is string v) { m["Valor"] = v; }
        if (!m.ContainsKey("Fecha") || !(m.ContainsKey("Valor") || (m.ContainsKey("D\u00e9bito") && m.ContainsKey("Cr\u00e9dito")))) { return ([], "El archivo de partidas necesita las columnas Fecha y Valor (o D\u00e9bito y Cr\u00e9dito)."); }
        object? C(object?[] f, string k) { if (!m.TryGetValue(k, out var h)) { return null; } var i = t.Encabezado.ToList().IndexOf(h); return i < f.Length ? f[i] : null; }
        string? S(object?[] f, string k, int max) { var s = Texto(C(f, k)); return s.Length == 0 ? null : s.Length > max ? s[..max] : s; }
        var ps = new List<CbanMovimiento>();
        foreach (var f in t.Filas)
        {
            if (Norm(Texto(C(f, "Fecha"))).StartsWith("TOTAL", StringComparison.Ordinal)) { continue; }
            var fe = Fecha(C(f, "Fecha"));
            decimal? val = m.ContainsKey("Valor") ? Numero(C(f, "Valor"), dec) : (Texto(C(f, "D\u00e9bito")).Length == 0 ? 0 : Numero(C(f, "D\u00e9bito"), dec)) - (Texto(C(f, "Cr\u00e9dito")).Length == 0 ? 0 : Numero(C(f, "Cr\u00e9dito"), dec));
            if (fe is null || val is null or 0) { return ([], $"No se puede leer la partida del rengl\u00f3n {ps.Count + 1}: revise la fecha y el valor."); }
            if (fe >= periodo) { return ([], $"La partida del {Dia(fe.Value)} es del mes que se va a conciliar. Aqu\u00ed solo van las de meses anteriores."); }
            ps.Add(new() { Lado = CbanLado.Libros, Fecha = fe.Value, Valor = Math.Round(val.Value, 2), Orden = ps.Count, Descripcion = S(f, "Descripci\u00f3n", 500) ?? S(f, "Tercero", 500) ?? "Partida inicial", TipoComprobante = S(f, "Tipo", 20), Comprobante = S(f, "Comprobante", 60), Tercero = S(f, "Tercero", 200), Nit = S(f, "NIT", 30) });
        }
        return (ps, null);
    }

    /// <summary>Renglones del auxiliar nuevo, para comprobar los comprobantes registrados.</summary>
    public static (IReadOnlyList<CbanFilaErp> Filas, string? Error) FilasErp(CbanTabla t, string dec)
    {
        var m = Mapa(t.Encabezado, CbanLado.Libros);
        if (new[] { "Fecha", "D\u00e9bito", "Cr\u00e9dito" }.Where(k => !m.ContainsKey(k)).ToList() is { Count: > 0 } f0) { return ([], $"Al auxiliar le falta la columna {string.Join(", ", f0)}."); }
        int Ix(string k) => m.TryGetValue(k, out var h) ? t.Encabezado.ToList().IndexOf(h) : -1;
        int fe = Ix("Fecha"), de = Ix("D\u00e9bito"), cr = Ix("Cr\u00e9dito"), ti = Ix("Tipo"), co = Ix("Comprobante");
        object? C(object?[] f, int i) => i >= 0 && i < f.Length ? f[i] : null;
        var res = new List<CbanFilaErp>();
        foreach (var f in t.Filas)
        {
            if (Fecha(C(f, fe)) is not DateOnly d) { continue; }
            var (x, y) = (Texto(C(f, de)).Length == 0 ? 0 : Numero(C(f, de), dec), Texto(C(f, cr)).Length == 0 ? 0 : Numero(C(f, cr), dec));
            if (x is null || y is null) { return ([], "Hay valores que no se pueden leer. Revise el separador decimal."); }
            res.Add(new(d, Texto(C(f, ti)), Texto(C(f, co)), Math.Round(x.Value - y.Value, 2)));
        }
        return res.Count == 0 ? ([], "El auxiliar no trae movimientos.") : (res, null);
    }

    // ------------------------------------------ Celdas ------------------------------------------

    public static string Texto(object? c) => c switch
    {
        null => string.Empty,
        decimal n => n.ToString("0.############", CultureInfo.InvariantCulture),
        DateOnly d => Dia(d),
        _ => Espacios().Replace(c.ToString() ?? string.Empty, " ").Trim()
    };

    private static readonly string[] Formatos = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "yyyy/MM/dd", "dd-MM-yyyy", "d-M-yyyy", "yyyyMMdd", "dd.MM.yyyy", "dd/MM/yy"];

    public static DateOnly? Fecha(object? c)
    {
        if (c is DateOnly d) { return d; }
        var s = Texto(c).Split(' ', 'T')[0];
        return DateOnly.TryParseExact(s, Formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var r) && r.Year is >= 2000 and <= 2100 ? r : null;
    }

    /// <summary>Numero con el separador decimal indicado. Es estricto: "1.234" con punto decimal no se adivina como mil.</summary>
    public static decimal? Numero(object? c, string dec)
    {
        if (c is decimal n) { return n; }
        var s = Texto(c).Replace("US$", "").Replace("$", "").Replace(" ", "").Replace("\u00a0", "");
        if (s.Length == 0) { return null; }
        var neg = false;
        if (s.StartsWith('(') && s.EndsWith(')')) { neg = true; s = s[1..^1]; }
        if (s.EndsWith('-')) { neg = true; s = s[..^1]; }
        if (s.StartsWith('-')) { neg = !neg; s = s[1..]; } else if (s.StartsWith('+')) { s = s[1..]; }
        if (!(dec == "," ? Coma() : Punto()).IsMatch(s)) { return null; }
        s = dec == "," ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? neg ? -v : v : null;
    }

    private static string Digitos(string s) => string.Concat(s.Where(char.IsAsciiDigit));

    [GeneratedRegex(@"\s+")] private static partial Regex Espacios();
    [GeneratedRegex(@"^(\d{1,3}(\.\d{3})+|\d+)(,\d+)?$")] private static partial Regex Coma();
    [GeneratedRegex(@"^(\d{1,3}(,\d{3})+|\d+)(\.\d+)?$")] private static partial Regex Punto();
}
