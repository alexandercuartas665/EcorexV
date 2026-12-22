using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Requerimientos;

/// <summary>Un producto que ya se pidio alguna vez, con la unidad en que mas se pide.</summary>
public sealed record ProductoUsado(string Clave, string Nombre, Guid? ItemId, string Unidad, int Veces)
{
    internal IReadOnlySet<string> Palabras { get; } = ProductoParecidos.Palabras(Nombre).ToHashSet();
}

/// <summary>Una sugerencia: MismoProducto = se escribe distinto (tildes, abreviaturas, espacios) pero dice lo mismo.</summary>
public sealed record ProductoSugerido(ProductoUsado Producto, bool MismoProducto);

/// <summary>Busca productos ya usados que se parezcan a lo que se escribe, para no crear el mismo producto con otro
/// nombre. Ignora mayusculas, tildes, espacios, plurales y abreviaturas comunes. Solo sugiere: nunca cambia ni une los
/// productos existentes. Puro, sin IO.</summary>
public static partial class ProductoParecidos
{
    private const double MinimoPalabras = 0.6;

    private static readonly HashSet<string> Vacias = ["de", "del", "la", "el", "los", "las", "para", "con", "en", "y", "por", "x"];

    // Las abreviaturas van a la palabra completa para que tambien calce lo que esta a medio escribir ("calib").
    private static readonly Dictionary<string, string> Abreviaturas = new()
    {
        ["pulg"] = "pulgada",
        ["cal"] = "calibre",
        ["mm"] = "milimetro",
        ["cm"] = "centimetro",
        ["m"] = "metro",
        ["mt"] = "metro",
        ["mts"] = "metro",
        ["kg"] = "kilogramo",
        ["kgs"] = "kilogramo",
        ["kilo"] = "kilogramo",
        ["lb"] = "libra",
        ["lbs"] = "libra",
        ["und"] = "unidad",
        ["unid"] = "unidad",
        ["lam"] = "lamina",
        ["galv"] = "galvanizada",
        ["galvanizado"] = "galvanizada",
        ["torn"] = "tornillo",
        ["hex"] = "hexagonal",
        ["inox"] = "inoxidable",
        ["diam"] = "diametro",
    };

    /// <summary>Productos distintos de las necesidades ya registradas (misma clave con que se agrupan).</summary>
    public static IReadOnlyList<ProductoUsado> Catalogo(IEnumerable<RequerimientoDto> necesidades)
        => necesidades
            .GroupBy(r => RequerimientoClave.Of(r.ItemId, r.Descripcion))
            .Select(g => new ProductoUsado(g.Key, g.First().ItemNombre ?? g.First().Descripcion, g.First().ItemId,
                g.Where(r => !string.IsNullOrWhiteSpace(r.UnidadMedida)).GroupBy(r => RequerimientoUnidades.Clave(r.UnidadMedida))
                    .OrderByDescending(u => u.Count()).Select(u => u.First().UnidadMedida.Trim()).FirstOrDefault() ?? "",
                g.Count()))
            .ToList();

    public static IReadOnlyList<ProductoSugerido> Sugerir(string? texto, IEnumerable<ProductoUsado> catalogo, int maximo = 5)
    {
        var busca = Palabras(texto);
        var nombres = busca.Where(p => !EsNumero(p)).ToList();
        if (nombres.Count == 0 || (texto ?? "").Trim().Length < 3) { return []; }
        // Lo ultimo puede estar a medio escribir: un numero solo calza parcial ahi.
        var ultimo = char.IsWhiteSpace(texto![^1]) ? null : busca[^1];

        return catalogo
            .Select(p =>
            {
                // Una medida que el otro no tiene es otro producto (calibre 16 no es calibre 18).
                var medidas = busca.Where(EsNumero).All(n => p.Palabras.Contains(n)
                    || (n == ultimo && p.Palabras.Any(x => EsNumero(x) && x.StartsWith(n, StringComparison.Ordinal))));
                var calzan = nombres.Count(n => p.Palabras.Any(x => x.StartsWith(n, StringComparison.Ordinal)));
                return (Producto: p, Parecido: medidas ? (double)calzan / nombres.Count : 0, Sobran: p.Palabras.Count - calzan);
            })
            .Where(x => x.Parecido >= MinimoPalabras)
            .OrderByDescending(x => x.Parecido).ThenBy(x => x.Sobran).ThenByDescending(x => x.Producto.Veces)
            .ThenBy(x => x.Producto.Nombre, StringComparer.OrdinalIgnoreCase)
            .Take(maximo)
            .Select(x => new ProductoSugerido(x.Producto, x.Producto.Palabras.SetEquals(busca)))
            .ToList();
    }

    internal static IReadOnlyList<string> Palabras(string? texto)
    {
        var t = SinTildes(texto);
        t = Pulgadas().Replace(t, " pulgada ");
        t = ComaDecimal().Replace(t, ".");
        t = Por().Replace(t, " ");
        t = NumeroPegado().Replace(t, " ");
        t = CalibrePegado().Replace(t, "calibre ");
        return Separadores().Split(t)
            .Select(p => p.Trim('.', '/'))
            .Where(p => p.Length > 0 && !Vacias.Contains(p))
            .Select(Canonica)
            .ToList();
    }

    /// <summary>Minusculas y sin tildes.</summary>
    internal static string SinTildes(string? texto)
    {
        var sb = new StringBuilder();
        foreach (var c in (texto ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) { sb.Append(c); }
        }
        return sb.ToString();
    }

    private static string Canonica(string palabra)
    {
        if (Abreviaturas.TryGetValue(palabra, out var directa)) { return directa; }
        var singular = palabra.Length > 3 && palabra[^1] == 's' ? palabra[..^1] : palabra;
        return Abreviaturas.GetValueOrDefault(singular, singular);
    }

    private static bool EsNumero(string palabra) => char.IsDigit(palabra[0]);

    [GeneratedRegex("""(?<=\d)\s*(?:"|''|\u2033|\u201d)""")]
    private static partial Regex Pulgadas();

    [GeneratedRegex(@"(?<=\d),(?=\d)")]
    private static partial Regex ComaDecimal();

    // 4x8, 4 X 8 y 4*8 son la misma medida.
    [GeneratedRegex(@"(?<=\d)\s*[x*\u00d7]\s*(?=\d)")]
    private static partial Regex Por();

    // 3mm -> 3 mm. Las referencias que empiezan por letra (a36, e7018) quedan enteras.
    [GeneratedRegex(@"(?<=(?:^|[^a-z0-9.])[\d./]*\d)(?=[a-z])")]
    private static partial Regex NumeroPegado();

    [GeneratedRegex(@"\bcal(?:ibre)?\.?(?=\d)")]
    private static partial Regex CalibrePegado();

    [GeneratedRegex(@"[^a-z0-9./]+")]
    private static partial Regex Separadores();
}
