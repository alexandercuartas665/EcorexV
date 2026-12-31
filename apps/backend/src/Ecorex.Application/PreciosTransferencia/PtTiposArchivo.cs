using System.IO.Compression;
using System.Text.RegularExpressions;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Que archivos puede cargar el cliente (ADR-0269). El requerimiento no da la lista: la fija la firma en los parametros del ano. Los
/// ejecutables y scripts no se admiten nunca, tampoco con otro nombre ni dentro de un .zip.
/// </summary>
public static class PtTiposArchivo
{
    public const string Base = "pdf, xlsx, xls, docx, doc, pptx, jpg, png, zip";
    public const int Largo = 200;

    private static readonly HashSet<string> Prohibidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "exe", "dll", "com", "scr", "pif", "cpl", "ocx", "sys", "drv", "msi", "msix", "msp", "appx", "gadget", "application", "bat", "cmd", "ps1", "psm1", "psd1", "vbs", "vbe",
        "vb", "js", "jse", "mjs", "wsf", "wsh", "wsc", "hta", "jar", "class", "lnk", "url", "scf", "reg", "inf", "chm", "hlp", "msc", "iso", "img", "vhd", "vhdx",
        "sh", "bash", "zsh", "csh", "ksh", "run", "bin", "elf", "so", "dylib", "app", "dmg", "pkg", "deb", "rpm", "apk", "command", "py", "pyc", "rb", "pl", "php", "asp", "aspx", "jsp",
    };

    public static IReadOnlyList<string> Lista(string? guardada) => (guardada ?? Base).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Lo que escribe la firma, en la forma en que se guarda.</summary>
    public static (string? Error, string Lista) Normalizar(string? texto)
    {
        var xs = (texto ?? "").Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Select(x => x.TrimStart('*').TrimStart('.').ToLowerInvariant())
            .Select(x => x == "jpeg" ? "jpg" : x).Distinct().ToList();
        if (xs.Count == 0) { return ("Escriba al menos un tipo de archivo", ""); }
        if (xs.FirstOrDefault(x => x.Length is 0 or > 10 || !x.All(char.IsAsciiLetterOrDigit)) is string malo) { return ($"\"{malo}\" no es un tipo de archivo: escriba solo la extensi\u00f3n, por ejemplo pdf", ""); }
        if (xs.Where(Prohibidos.Contains).ToList() is { Count: > 0 } no) { return ($"Nunca se admiten ejecutables ni scripts: quite {string.Join(", ", no)}", ""); }
        var r = string.Join(", ", xs);
        return r.Length > Largo ? ("La lista es demasiado larga", "") : (null, r);
    }

    /// <summary>Por que no se recibe un archivo con ese nombre, o null si se recibe.</summary>
    public static string? Rechazo(string nombre, IReadOnlyList<string> permitidos)
    {
        var ext = Path.GetExtension(nombre).TrimStart('.').ToLowerInvariant();
        if (ext == "jpeg") { ext = "jpg"; }
        if (Prohibidos.Contains(ext)) { return $"No se reciben ejecutables ni scripts (.{ext}). Puede cargar: {string.Join(", ", permitidos)}"; }
        return permitidos.Contains(ext) ? null : $"{(ext.Length == 0 ? "El archivo no tiene extensi\u00f3n" : $"No se reciben archivos .{ext}")}. Puede cargar: {string.Join(", ", permitidos)}";
    }

    /// <summary>Los primeros bytes son los de un programa (Windows, Linux o macOS) o de un script, se llame como se llame.</summary>
    public static bool EsPrograma(ReadOnlySpan<byte> inicio)
        => inicio.StartsWith("MZ"u8) || inicio.StartsWith("#!"u8) || inicio.StartsWith((ReadOnlySpan<byte>)[0x7F, (byte)'E', (byte)'L', (byte)'F'])
           || inicio.StartsWith((ReadOnlySpan<byte>)[0xCF, 0xFA, 0xED, 0xFE]) || inicio.StartsWith((ReadOnlySpan<byte>)[0xCA, 0xFE, 0xBA, 0xBE]);

    /// <summary>Programa o script que viene dentro de un .zip. Solo lee el indice; un .zip que no se puede abrir no trae ninguno.</summary>
    public static string? ProgramaEnZip(Stream zip)
    {
        try
        {
            using var z = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true);
            return z.Entries.Select(x => x.Name.TrimEnd('.', ' ')).FirstOrDefault(n => Prohibidos.Contains(Path.GetExtension(n).TrimStart('.')));
        }
        catch (InvalidDataException) { return null; }
    }
}

/// <summary>Lo que lee el cliente va sin los codigos internos de la firma: reglas del requerimiento y validaciones V1 a V3.</summary>
public static partial class PtTextoCliente
{
    [GeneratedRegex(@"\b(?:RN|RF)-[A-Z]+-\d+|\bKDM-\d+|\bV[1-3]\b")]
    private static partial Regex Codigo();
    [GeneratedRegex(@"\s*\(([^()]*)\)")]
    private static partial Regex Parentesis();
    [GeneratedRegex(@"\s*[:\u00b7]\s*(?:RN|RF)-[A-Z]+-\d+")]
    private static partial Regex AlFinal();
    [GeneratedRegex(@"(?:RN|RF)-[A-Z]+-\d+:\s*(\p{L})")]
    private static partial Regex AlInicio();
    [GeneratedRegex(@"\bV[1-3] lo (?=\p{L})")]
    private static partial Regex VLo();
    [GeneratedRegex(@"\bV[1-3] (?=\p{L})")]
    private static partial Regex V();

    [GeneratedRegex(@"^\s*Mejora \d+(?:\.\d+)* del requerimiento\b.*$", RegexOptions.Singleline)]
    private static partial Regex Nota();
    [GeneratedRegex(@"\s*\[[^\[\]]*\]")]
    private static partial Regex Corchetes();

    /// <summary>Que se busquen nombres de otros clientes es una revision interna de la firma.</summary>
    [GeneratedRegex(@", ([^,]+?) y nombres de otros clientes")]
    private static partial Regex OtrosClientes();

    /// <summary>Ayuda de un campo. La instalada en el constructor puede traer notas de trabajo de la firma: no son para el cliente.</summary>
    public static string? Ayuda(string? s) => s is null || Nota().IsMatch(s) || SinCodigos(OtrosClientes().Replace(Corchetes().Replace(s, ""), " y $1")).Trim() is not { Length: > 0 } t ? null : t;

    public static string SinCodigos(string s)
    {
        if (!Codigo().IsMatch(s)) { return s; }
        s = Parentesis().Replace(s, m =>
        {
            if (!Codigo().IsMatch(m.Value)) { return m.Value; }
            var queda = m.Groups[1].Value.Split(';', StringSplitOptions.TrimEntries).Where(p => !Codigo().IsMatch(p)).ToList();
            return queda.Count == 0 ? "" : $" ({string.Join("; ", queda)})";
        });
        s = AlInicio().Replace(s, m => m.Index == 0 ? m.Groups[1].Value.ToUpperInvariant() : m.Groups[1].Value);
        return V().Replace(VLo().Replace(AlFinal().Replace(s, ""), "Se "), "");
    }

    public static PtFormDef SinCodigos(PtFormDef d) => d with
    {
        Descripcion = SinCodigos(d.Descripcion),
        Campos = d.Campos.Select(c => c with { Ayuda = Ayuda(c.Ayuda) }).ToList(),
    };

    public static IReadOnlyDictionary<string, string> SinCodigos(IReadOnlyDictionary<string, string> d) => d.ToDictionary(x => x.Key, x => SinCodigos(x.Value));
}
