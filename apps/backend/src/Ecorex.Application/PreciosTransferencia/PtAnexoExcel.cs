using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Revision de un Excel adjunto (RN-PT-44): macros, vinculos a otros libros, hojas ocultas, #REF! y nombres de otros clientes. Solo avisa.
/// Lee el paquete por dentro sin abrir el libro ni evaluar formulas, y con topes: el archivo viene de afuera.
/// </summary>
public static partial class PtAnexoExcel
{
    public const long MaxBytes = 30L * 1024 * 1024;
    private const long MaxTexto = 40_000_000;
    private const int MaxHojas = 60;

    private const string Macros = "Trae macros";
    private const string Ocultas = "Hojas ocultas: ";
    private const string Vinculos = " v\u00ednculo(s) externo(s) a otros libros: ";

    /// <summary>
    /// Lo que ve el cliente: solo lo tecnico. Que el libro nombre a otra empresa lo ve unicamente la firma; decirselo, aun sin el
    /// nombre, seria revelarle que tiene otro cliente. Null si no hay nada tecnico que avisar.
    /// </summary>
    public static string? ParaCliente(IReadOnlyCollection<string> alertas)
    {
        List<string> r = [];
        if (alertas.Contains(Macros)) { r.Add("macros"); }
        if (alertas.Any(a => a.Contains(Vinculos, StringComparison.Ordinal))) { r.Add("v\u00ednculos a otros libros"); }
        if (alertas.Any(a => a.StartsWith(Ocultas, StringComparison.Ordinal))) { r.Add("hojas ocultas"); }
        return r.Count == 0 ? null : $"El libro trae {(r.Count == 3 ? $"{r[0]}, {r[1]} y {r[2]}" : string.Join(" y ", r))}. Rev\u00edselo antes de enviarlo (RN-PT-44).";
    }

    public static bool EsExcel(string nombre) => Path.GetExtension(nombre).ToLowerInvariant() is ".xlsx" or ".xlsm" or ".xltx" or ".xltm" or ".xlsb" or ".xls";

    /// <param name="otros">Nombres de los otros clientes de la firma.</param>
    public static IReadOnlyList<string> Revisar(Stream excel, IReadOnlyCollection<string> otros)
    {
        var r = new List<string>();
        try
        {
            using var zip = new ZipArchive(excel, ZipArchiveMode.Read, leaveOpen: true);
            var claves = otros.Select(n => (Nombre: n, Clave: Clave(n))).Where(x => x.Clave.Length >= 5).DistinctBy(x => x.Clave).ToList();
            IEnumerable<string> En(string texto) => $" {Plano(texto)} " is var t ? claves.Where(c => t.Contains($" {c.Clave} ", StringComparison.Ordinal)).Select(c => c.Nombre) : [];

            if (zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))) { r.Add(Macros); }

            var hojas = new List<(string Nombre, bool Oculta)>();
            Recorrer(zip.GetEntry("xl/workbook.xml"), x =>
            {
                if (x is { NodeType: XmlNodeType.Element, LocalName: "sheet" }) { hojas.Add((x.GetAttribute("name") ?? "?", x.GetAttribute("state") is "hidden" or "veryHidden")); }
            });
            if (hojas.Where(h => h.Oculta).Select(h => $"\"{h.Nombre}\"").ToList() is { Count: > 0 } ocultas) { r.Add(Ocultas + Lista(ocultas)); }
            foreach (var h in hojas) { foreach (var n in En(h.Nombre)) { r.Add($"La hoja \"{h.Nombre}\" lleva el nombre de otro cliente de la firma: {n}"); } }

            var vinculos = new List<string>();
            foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("xl/externalLinks/_rels/", StringComparison.OrdinalIgnoreCase)).Take(MaxHojas))
            {
                Recorrer(e, x => { if (x is { NodeType: XmlNodeType.Element, LocalName: "Relationship" }) { vinculos.Add(Libro(x.GetAttribute("Target"))); } });
            }
            if (vinculos.Count > 0) { r.Add(vinculos.Count + Vinculos + Lista(vinculos.Distinct().ToList())); }

            var dentro = new HashSet<string>();
            var refs = false;
            void Texto(XmlReader x)
            {
                if (x.NodeType is not (XmlNodeType.Text or XmlNodeType.CDATA)) { return; }
                refs |= x.Value.Contains("#REF!", StringComparison.Ordinal);
                if (claves.Count > 0) { dentro.UnionWith(En(x.Value)); }
            }
            Recorrer(zip.GetEntry("xl/sharedStrings.xml"), Texto);
            foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase)).Take(MaxHojas)) { Recorrer(e, Texto); }
            if (dentro.Where(n => !r.Any(a => a.EndsWith(": " + n, StringComparison.Ordinal))).ToList() is { Count: > 0 } nombres) { r.Add($"Las celdas nombran a otro cliente de la firma: {Lista(nombres)}"); }
            if (refs) { r.Add("Tiene f\u00f3rmulas rotas (#REF!)"); }
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or NotSupportedException or IOException)
        {
            r.Add("No se pudo revisar por dentro (formato antiguo, con clave, da\u00f1ado o demasiado grande): \u00e1bralo con cuidado");
        }
        return r;
    }

    private static void Recorrer(ZipArchiveEntry? e, Action<XmlReader> nodo)
    {
        if (e is null) { return; }
        using var s = e.Open();
        using var x = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxTexto });
        while (x.Read()) { nodo(x); }
    }

    private static string Libro(string? destino)
    {
        var t = Uri.UnescapeDataString(destino ?? "?").Replace('\\', '/');
        return t[(t.LastIndexOf('/') + 1)..];
    }

    private static string Lista(IReadOnlyList<string> x) => string.Join(", ", x.Take(5)) + (x.Count > 5 ? $" y {x.Count - 5} m\u00e1s" : "");

    /// <summary>Nombre sin la forma societaria: la hoja suele decir "DEMO LOGISTICA", no "Demo Logistica S.A.S.".</summary>
    private static string Clave(string nombre) => Sociedad().Replace(Plano(nombre), "").Trim();

    /// <summary>Mayusculas, sin tildes ni signos.</summary>
    public static string Plano(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == '.') { continue; }
            if (char.IsLetterOrDigit(c)) { b.Append(char.ToUpperInvariant(c)); }
            else if (b.Length > 0 && b[^1] != ' ') { b.Append(' '); }
        }
        return b.ToString().Trim();
    }

    [GeneratedRegex(@" (SAS|SA|LTDA|SCA|EU|S EN C|SA ESP)$")]
    private static partial Regex Sociedad();
}
