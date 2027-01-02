using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Revision de un archivo XML del formato 1125 antes de presentarlo, lo haya armado este sistema u otro (CU-69).</summary>
public static partial class Pt1125Archivo
{
    public const int MaxBytes = 10 * 1024 * 1024;

    [GeneratedRegex(@"^Dmuisca_0[12]0112513\d{4}\d{8}\.xml$")]
    private static partial Regex NombreValido();
    [GeneratedRegex(@"^\d{1,17}\.\d{3}$")]
    private static partial Regex Decimal3();
    [GeneratedRegex(@"^<\?xml[^>]*encoding\s*=\s*[""']([^""']+)[""']")]
    private static partial Regex Codificacion();

    /// <param name="vigentes">Registros que hoy daria la matriz del encargo.</param>
    public static IReadOnlyList<PtChequeoDto> Revisar(byte[] archivo, string nombre, IReadOnlyList<Pt1125Registro> vigentes, int anioGravable, bool totalPorPais)
    {
        var r = new List<PtChequeoDto>();
        void Put(string cod, string texto, bool? ok, string detalle) => r.Add(new PtChequeoDto(cod, texto, ok switch { null => PtChequeoEstado.NoAplica, true => PtChequeoEstado.Cumple, _ => PtChequeoEstado.Incumple }, detalle));

        XDocument? doc = null;
        try
        {
            // Sin DTD ni recursos externos: es un archivo de afuera.
            using var x = XmlReader.Create(new MemoryStream(archivo), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxBytes });
            doc = XDocument.Load(x);
        }
        catch (Exception ex) when (ex is XmlException or DecoderFallbackException or ArgumentException) { }
        Put("X01", "XML bien formado", doc?.Root is not null, doc is null ? "El archivo no es un XML v\u00e1lido: lo dem\u00e1s no se puede revisar" : "Se pudo leer");
        var cod = Codificacion().Match(Encoding.Latin1.GetString(archivo, 0, Math.Min(archivo.Length, 200)).TrimStart('\u00ef', '\u00bb', '\u00bf'));
        Put("X02", "Codificaci\u00f3n ISO-8859-1", cod.Success && cod.Groups[1].Value.Equals("ISO-8859-1", StringComparison.OrdinalIgnoreCase), cod.Success ? $"Declara {cod.Groups[1].Value}" : "No declara la codificaci\u00f3n");
        Put("X03", "Nombre Dmuisca_ con formato 01125 y versi\u00f3n 13", NombreValido().IsMatch(nombre), nombre);
        if (doc?.Root is not { } raiz) { return r; }

        string Tag(string n) => raiz.Element("Cab")?.Element(n)?.Value.Trim() ?? string.Empty;
        var faltan = new[] { "Ano", "CodCpt", "Formato", "Version", "NumEnvio", "FecEnvio", "FecInicial", "FecFinal", "ValorTotal", "CantReg" }.Where(n => Tag(n).Length == 0).ToList();
        Put("X04", "Encabezado completo: formato 1125, versi\u00f3n 13, a\u00f1o y periodo", raiz.Name == "mas" && faltan.Count == 0 && Tag("Formato") == "1125" && Tag("Version") == "13",
            faltan.Count > 0 ? $"Falta {string.Join(", ", faltan)}" : $"Formato {Tag("Formato")}, versi\u00f3n {Tag("Version")}");
        var items = raiz.Elements("item").Select((x, i) => new Pt1125Registro(i + 1, x.Attributes().Where(a => a.Value.Length > 0).GroupBy(a => a.Name.LocalName).ToDictionary(a => a.Key, a => a.First().Value))).ToList();
        var otros = raiz.Elements().Where(x => x.Name != "Cab" && x.Name != "item").Select(x => x.Name.LocalName).Distinct().Take(3).ToList();
        Put("X05", $"Registros en el elemento item, m\u00e1ximo 5.000", items.Count is > 0 and <= Pt1125.MaxRegistros && otros.Count == 0, otros.Count > 0 ? $"Trae elementos que el anexo no tiene: {string.Join(", ", otros)}" : $"{items.Count} registro(s)");

        static bool Hay(Pt1125Registro o, string k) => o[k].Length > 0;
        static List<string> Algunos(Pt1125Registro o, IEnumerable<string> ks) => ks.Where(k => Hay(o, k)).ToList();
        static int Top(Pt1125Registro o) => int.TryParse(o["top"], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
        static bool Info(Pt1125Registro o) => Top(o) is >= 61 and <= 63;
        static bool Egreso(Pt1125Registro o) => Top(o) is >= 30 and <= 58;
        void Regla(string c, string texto, Func<Pt1125Registro, bool> aplica, Func<Pt1125Registro, string?> falla)
        {
            var ap = items.Where(aplica).ToList();
            var mal = ap.Select(o => (o.Fila, Texto: falla(o))).Where(x => x.Texto is not null).ToList();
            Put(c, texto, ap.Count == 0 ? null : mal.Count == 0, ap.Count == 0 ? "Ning\u00fan registro" : mal.Count == 0 ? $"{ap.Count} registro(s) revisados"
                : $"{mal.Count} registro(s): " + string.Join("; ", mal.Take(4).Select(m => $"n.\u00ba {m.Fila} {Corto(m.Texto!)}")));
        }

        Regla("X06", "Documento, nombre, vinculaci\u00f3n, tipo, pa\u00eds, ciudad, monto y casillas 87 y 88 en cada registro", _ => true, o =>
        {
            var f = new List<string>();
            if (o["tdoc"] is not ("31" or "42" or "43")) { f.Add($"documento {(Hay(o, "tdoc") ? o["tdoc"] : "vac\u00edo")}"); }
            if (o["nid"].Length is 0 or > 20 || !o["nid"].All(char.IsLetterOrDigit)) { f.Add("identificaci\u00f3n vac\u00eda, larga o con signos"); }
            if (!Hay(o, "raz") && !(Hay(o, "apl1") && Hay(o, "nom1"))) { f.Add("sin nombre"); }
            if (o["tipvinc"].Length != 1 || o["tipvinc"][0] is < '1' or > '8') { f.Add("vinculaci\u00f3n"); }
            if (Top(o) is < 1 or > 63) { f.Add("tipo de operaci\u00f3n"); }
            if (o["pais"].Length is 0 or > 3 || !o["pais"].All(char.IsAsciiDigit)) { f.Add("c\u00f3digo de pa\u00eds"); }
            if (o["ciudad"].Length is 0 or > 40) { f.Add("ciudad"); }
            if (o["monto"].Length is 0 or > 20 || !o["monto"].All(char.IsAsciiDigit)) { f.Add("monto"); }
            if (o["reest"] is not ("SI" or "NO")) { f.Add("casilla 87"); }
            if (o["accost"] is not ("SI" or "NO")) { f.Add("casilla 88"); }
            return f.Count == 0 ? null : string.Join(", ", f);
        });
        Regla("R1125-01", "Tipos 61 a 63 con naturaleza (1 o 2) y sin casillas 66 a 86", Info, o => o["natdeope"] is not ("1" or "2") ? "sin naturaleza" : Algunos(o, ["cosdedren", .. Pt1125.De67A86]) is { Count: > 0 } x ? $"con {string.Join(", ", x)}" : null);
        Regla("R1125-02", "Fuera de 61 a 63, sin naturaleza", o => !Info(o), o => Hay(o, "natdeope") ? $"tipo {o["top"]} con naturaleza" : null);
        Regla("R1125-03", "Egresos (30 a 58) con costo o deducci\u00f3n SI o NO", Egreso, o => o["cosdedren"] is "SI" or "NO" ? null : $"con cosdedren = {(Hay(o, "cosdedren") ? o["cosdedren"] : "vac\u00edo")}");
        Regla("R1125-04", "Egreso no deducible sin casillas 67 a 86", o => o["cosdedren"] == "NO", o => Algunos(o, Pt1125.De67A86) is { Count: > 0 } x ? $"con {string.Join(", ", x)}" : null);
        Regla("R1125-05", "Pr\u00e9stamos (13 y 42) con principal, saldo y tasa", o => Top(o) is 13 or 42 && o["cosdedren"] != "NO", o =>
        {
            var f = new[] { Pt1125.Numero(o["montoprin"]) > 0 ? null : "principal", Hay(o, "saldoprin") ? null : "saldo", Hay(o, "spos") || Hay(o, "sneg") ? null : "tasa" }.OfType<string>().ToList();
            return f.Count == 0 ? null : $"sin {string.Join(", ", f)}";
        });
        Regla("R1125-06", "Con PC el indicador va vac\u00edo", o => o["met"] == "PC", o => Hay(o, "indrent") ? $"con indicador {o["indrent"]}" : null);
        Regla("R1125-07", "Con PR, CA o TU el indicador es obligatorio", o => o["met"] is "PR" or "CA" or "TU", o => Hay(o, "indrent") ? null : "sin indicador");
        Regla("R1125-08", "Sin tipo de ajuste, el margen ajustado es igual al margen sin ajuste", o => !Hay(o, "tipajus") && Algunos(o, ["spos", "sneg", "apos", "aneg"]).Count > 0, o => o["spos"] != o["apos"] || o["sneg"] != o["aneg"] ? "con 73 y 74 distintas de 71 y 72" : null);
        Regla("R1125-09", "Valor del comparable sin rango", o => Hay(o, "vaco"), o => Algunos(o, ["tiprang", "liminp", "med", "limsup", "liminn", "medn", "limsun"]).Count > 0 ? "con valor del comparable y rango" : null);
        static decimal? Val(Pt1125Registro o, string pos, string neg) => Hay(o, pos) ? Pt1125.Numero(o[pos]) : Hay(o, neg) ? -Pt1125.Numero(o[neg]) : null;
        Regla("R1125-10", "Resultado por debajo del rango con su ajuste", o => Hay(o, "tiprang") && Val(o, "apos", "aneg") < Val(o, "liminp", "liminn"), o => Pt1125.Numero(o["ajuste"]) > 0 ? null : "sin ajuste");
        var serie = new Dictionary<string, string>();
        Regla("R1125-11", "Documento 43 con la serie 444444001; documento 42 con la identificaci\u00f3n real", o => o["tdoc"] is "42" or "43", o =>
        {
            var enSerie = int.TryParse(o["nid"], NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= Pt1125.SerieSinId and < Pt1125.SerieSinId + Pt1125.MaxRegistros;
            if (o["tdoc"] == "42") { return enSerie ? "documento 42 con un n\u00famero de la serie 444444" : null; }
            var quien = o["raz"] + o["apl1"] + o["nom1"];
            return !enSerie ? $"documento 43 con el n\u00famero {o["nid"]}" : serie.TryAdd(o["nid"], quien) || serie[o["nid"]] == quien ? null : $"el n\u00famero {o["nid"]} se repite en otro vinculado";
        });
        // Contra el codigo de Colombia de este sistema no se compara: otro archivo puede usar otra tabla. Basta el NIT.
        Regla("R1125-12", "Zona franca (vinculaci\u00f3n 6) con NIT (documento 31)", o => o["tipvinc"] == "6", o => o["tdoc"] == "31" ? null : $"con documento {o["tdoc"]}");
        var total = Pt1125.ValorTotal(items.Select(o => o["monto"]), items.Select(o => o["pais"]), totalPorPais);
        Put("R1125-14", "Totales del encabezado: registros y valor total", Tag("CantReg") == items.Count.ToString(CultureInfo.InvariantCulture) && Doble(Tag("ValorTotal")) == total,
            $"CantReg {Corto(Tag("CantReg"))} frente a {items.Count} registro(s); ValorTotal {Corto(Tag("ValorTotal"))} frente a {total.ToString("0", CultureInfo.InvariantCulture)}");
        Regla("X16", "Porcentajes sin signo y con 3 decimales; listas del anexo", _ => true, o => Pt1125.Porcentajes.FirstOrDefault(k => Hay(o, k) && !Decimal3().IsMatch(o[k])) is string p ? $"con {p} = {o[p]}"
            : Hay(o, "globseg") && o["globseg"] is not ("1" or "2") ? "con globseg fuera del anexo" : Hay(o, "tiprang") && o["tiprang"] is not ("1" or "2" or "3") ? "con tiprang fuera del anexo"
            : Hay(o, "paranlz") && o["paranlz"] is not ("1" or "2") ? "con paranlz fuera del anexo" : Hay(o, "met") && !PtEncargoTextos.Metodos.ContainsKey(o["met"]) ? $"con met = {o["met"]}" : null);

        // Chequeo propio: la especificacion del 1125 no trae un codigo para el orden del rango.
        Regla("X17", "Rango en orden: l\u00edmite inferior, mediana y l\u00edmite superior", o => Algunos(o, ["tiprang", "liminp", "med", "limsup", "liminn", "medn", "limsun"]).Count > 0, o =>
        {
            (string Nombre, decimal? Valor)[] l = [("inferior", Val(o, "liminp", "liminn")), ("mediana", Val(o, "med", "medn")), ("superior", Val(o, "limsup", "limsun"))];
            var faltan = l.Where(x => x.Valor is null).Select(x => x.Nombre).ToList();
            return faltan.Count > 0 ? $"sin {string.Join(", ", faltan)}"
                : l[0].Valor <= l[1].Valor && l[1].Valor <= l[2].Valor ? null : "con " + string.Join(", ", l.Select(x => $"{x.Nombre} {x.Valor!.Value.ToString("0.000", CultureInfo.InvariantCulture)}"));
        });

        // Registro por registro, sin importar el orden ni el espacio de mas.
        static string Clave(Pt1125Registro o) => string.Join('|', Pt1125.Columnas.Select(c => c.Atributo == "top" ? Top(o).ToString(CultureInfo.InvariantCulture) : o[c.Atributo].Trim()));
        var (suyos, nuestros) = (items.Select(Clave).Order(StringComparer.Ordinal).ToList(), vigentes.Select(Clave).Order(StringComparer.Ordinal).ToList());
        var dif = new List<string>();
        if (items.Count != vigentes.Count) { dif.Add($"la matriz tiene {vigentes.Count} operaci\u00f3n(es) y el archivo {items.Count}"); }
        var (ma, mx) = (vigentes.Sum(o => o.Monto), items.Sum(o => o.Monto));
        if (ma != mx) { dif.Add($"la matriz suma {PtEncargosService.Pesos(ma)} y el archivo {PtEncargosService.Pesos(mx)}"); }
        if (!Tag("FecFinal").StartsWith(anioGravable.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)) { dif.Add($"el archivo es del periodo {Corto(Tag("FecFinal"))} y el encargo del a\u00f1o {anioGravable}"); }
        if (dif.Count == 0 && !suyos.SequenceEqual(nuestros)) { dif.Add("cambian datos de alg\u00fan registro"); }
        Put("X15", "Coincide con la matriz vigente del encargo", dif.Count == 0, dif.Count > 0 ? string.Join("; ", dif) : $"{items.Count} operaci\u00f3n(es) por {PtEncargosService.Pesos(mx)}");
        return r;
    }

    private static decimal? Doble(string s) => decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
    private static string Corto(string s) => s.Length > 80 ? s[..80] : s;
}
