namespace Ecorex.Application.Integraciones.Maqueta;

/// <summary>Carpeta del cerebro con cuantas notas activas tiene directamente (sin contar subcarpetas).</summary>
public sealed record BrainFolderDto(Guid Id, string Path, string Name, string? Parent, int Notes);

/// <summary>
/// Reglas PURAS de las rutas de carpeta de un cerebro (v0.16.450). Una ruta es "A/B/C" (como un vault de Obsidian):
/// segmentos sin espacios sobrantes, sin '.' ni '..', sin caracteres de enlace ([ ] | # ^) ni de ruta de Windows.
/// La raiz del cerebro es null. La comparacion no distingue mayusculas (<see cref="Key"/>).
/// </summary>
public static class BrainFolderPaths
{
    public const int MaxPathLength = 400;
    public const int MaxSegmentLength = 120;
    public const int MaxDepth = 12;
    public const int MaxFoldersPerBrain = 2_000;

    private static readonly char[] Forbidden = { '[', ']', '|', '#', '^', ':', '*', '?', '"', '<', '>' };

    /// <summary>
    /// Normaliza lo que escribe el usuario: "/ Docs \\ Capa 1/" -> "Docs/Capa 1". Null/vacio -> (null, null) = raiz.
    /// Devuelve error si un segmento es invalido, la ruta es muy larga o muy profunda.
    /// </summary>
    public static (string? Path, string? Error) Normalize(string? input)
    {
        var raw = (input ?? string.Empty).Replace('\\', '/');
        var segments = raw.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => CollapseSpaces(s))
            .Where(s => s.Length > 0)
            .ToList();
        if (segments.Count == 0) { return (null, null); }
        if (segments.Count > MaxDepth) { return (null, $"La carpeta tiene mas de {MaxDepth} niveles."); }
        foreach (var s in segments)
        {
            if (s is "." or "..") { return (null, "Una carpeta no puede llamarse '.' ni '..'."); }
            if (s.Length > MaxSegmentLength) { return (null, $"Un nombre de carpeta supera {MaxSegmentLength} caracteres."); }
            if (s.IndexOfAny(Forbidden) >= 0 || s.Any(char.IsControl))
            {
                return (null, "El nombre de la carpeta no admite [ ] | # ^ : * ? \" < >.");
            }
        }
        var path = string.Join('/', segments);
        return path.Length > MaxPathLength ? (null, $"La ruta de la carpeta supera {MaxPathLength} caracteres.") : (path, null);
    }

    /// <summary>
    /// Version tolerante para importar: limpia los caracteres no admitidos (los cambia por '-') en vez de rechazar,
    /// y recorta lo que sobre de largo/profundidad. Nunca falla: lo inutilizable queda en la raiz (null).
    /// </summary>
    public static string? Sanitize(string? input)
    {
        var segments = (input ?? string.Empty).Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => new string(CollapseSpaces(s).Select(c => Array.IndexOf(Forbidden, c) >= 0 || char.IsControl(c) ? '-' : c).ToArray()).Trim())
            .Where(s => s.Length > 0 && s is not "." and not "..")
            .Select(s => s.Length > MaxSegmentLength ? s[..MaxSegmentLength].TrimEnd() : s)
            .Take(MaxDepth)
            .ToList();
        while (segments.Count > 0 && string.Join('/', segments).Length > MaxPathLength) { segments.RemoveAt(segments.Count - 1); }
        return segments.Count == 0 ? null : string.Join('/', segments);
    }

    /// <summary>Llave de comparacion (minusculas). La raiz es cadena vacia.</summary>
    public static string Key(string? path) => (path ?? string.Empty).ToLowerInvariant();

    /// <summary>Ultimo segmento ("A/B/C" -> "C").</summary>
    public static string Name(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>Carpeta padre ("A/B/C" -> "A/B"; "A" -> null).</summary>
    public static string? Parent(string? path)
    {
        if (string.IsNullOrEmpty(path)) { return null; }
        var i = path.LastIndexOf('/');
        return i < 0 ? null : path[..i];
    }

    /// <summary>La ruta y todos sus ancestros, del mas alto al mas profundo ("A/B/C" -> A, A/B, A/B/C).</summary>
    public static IReadOnlyList<string> WithAncestors(string? path)
    {
        if (string.IsNullOrEmpty(path)) { return Array.Empty<string>(); }
        var parts = path.Split('/');
        var list = new List<string>(parts.Length);
        for (var i = 1; i <= parts.Length; i++) { list.Add(string.Join('/', parts.Take(i))); }
        return list;
    }

    /// <summary>True si <paramref name="path"/> es <paramref name="folder"/> o esta dentro de ella (sin mayusculas).</summary>
    public static bool IsSameOrUnder(string? path, string folder)
    {
        var p = Key(path);
        var f = Key(folder);
        return p == f || p.StartsWith(f + "/", StringComparison.Ordinal);
    }

    /// <summary>
    /// Cambia el prefijo: si <paramref name="path"/> es o esta dentro de <paramref name="from"/>, lo pasa a
    /// <paramref name="to"/> (null = raiz). Si no, lo devuelve igual. "A/B/x" con A/B -> Z queda "Z/x".
    /// </summary>
    public static string? Rebase(string? path, string from, string? to)
    {
        if (!IsSameOrUnder(path, from)) { return path; }
        var rest = path!.Length == from.Length ? string.Empty : path[(from.Length + 1)..];
        if (string.IsNullOrEmpty(to)) { return rest.Length == 0 ? null : rest; }
        return rest.Length == 0 ? to : to + "/" + rest;
    }

    /// <summary>
    /// Raiz comun de un ZIP de vault: el primer segmento que comparten TODAS las rutas cuando todas estan dentro de el
    /// (lo normal al comprimir la carpeta del vault: "MiVault/..."). Null si no hay una raiz comun.
    /// </summary>
    public static string? CommonRoot(IEnumerable<string> paths)
    {
        string? root = null;
        var any = false;
        foreach (var p in paths)
        {
            var clean = p.Trim('/');
            if (clean.Length == 0) { continue; }
            var slash = clean.IndexOf('/');
            if (slash < 0) { return null; }
            var first = clean[..slash];
            if (root is null) { root = first; }
            else if (!string.Equals(root, first, StringComparison.Ordinal)) { return null; }
            any = true;
        }
        return any ? root : null;
    }

    /// <summary>Carpeta de un archivo del vault ya sin la raiz comun ("MiVault/Docs/a.md" con raiz MiVault -> "Docs").</summary>
    public static string? FolderOf(string filePath, string? commonRoot)
    {
        var p = filePath.Trim('/');
        if (commonRoot is not null && p.StartsWith(commonRoot + "/", StringComparison.Ordinal)) { p = p[(commonRoot.Length + 1)..]; }
        var i = p.LastIndexOf('/');
        return i < 0 ? null : Sanitize(p[..i]);
    }

    /// <summary>Ruta de una carpeta (entrada de directorio del ZIP) ya sin la raiz comun.</summary>
    public static string? DirectoryOf(string dirPath, string? commonRoot)
    {
        var p = dirPath.Trim('/');
        if (commonRoot is not null)
        {
            if (p == commonRoot) { return null; }
            if (p.StartsWith(commonRoot + "/", StringComparison.Ordinal)) { p = p[(commonRoot.Length + 1)..]; }
        }
        return Sanitize(p);
    }

    private static string CollapseSpaces(string s)
        => System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
}
