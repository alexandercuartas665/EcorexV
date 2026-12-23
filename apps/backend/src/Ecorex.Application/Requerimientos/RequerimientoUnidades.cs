namespace Ecorex.Application.Requerimientos;

/// <summary>
/// Catalogo por defecto de las unidades de medida mas comunes para los requerimientos de compra.
/// Es la FUENTE UNICA: sirve de fallback cuando el tenant no ha personalizado su lista
/// (TenantConfiguration clave "requerimientos.unidades") y alimenta las opciones estaticas del verbo
/// GENERAR_REQUERIMIENTOS_DESDE_TABLA. Texto en ASCII (convencion del proyecto).
/// </summary>
public static class RequerimientoUnidades
{
    /// <summary>Unidades mas comunes (orden de presentacion). El usuario puede ampliar/recortar por tenant.</summary>
    public static readonly IReadOnlyList<string> Comunes = new[]
    {
        "Unidad",
        "Caja",
        "Paquete",
        "Bulto",
        "Docena",
        "Par",
        "Juego",
        "Kit",
        "Rollo",
        "Resma",
        "Metro",
        "Metro cuadrado",
        "Metro cubico",
        "Centimetro",
        "Pulgada",
        "Kilogramo",
        "Gramo",
        "Libra",
        "Tonelada",
        "Litro",
        "Mililitro",
        "Galon",
        "Caneca",
        "Hora",
        "Dia",
        "Servicio",
        "Global",
    };

    private static readonly Dictionary<string, string> Equivalentes = new()
    {
        ["un"] = "unidad",
        ["und"] = "unidad",
        ["uni"] = "unidad",
        ["unid"] = "unidad",
        ["unidade"] = "unidad",
        ["kg"] = "kilogramo",
        ["kgs"] = "kilogramo",
        ["kilo"] = "kilogramo",
        ["m"] = "metro",
        ["mt"] = "metro",
        ["mts"] = "metro",
        ["lb"] = "libra",
        ["lbs"] = "libra",
        ["l"] = "litro",
        ["lt"] = "litro",
        ["lts"] = "litro",
        ["gl"] = "galon",
        ["gal"] = "galon",
        ["galone"] = "galon",
        ["ton"] = "tonelada",
        ["tn"] = "tonelada",
        ["paq"] = "paquete",
        ["pqt"] = "paquete",
        ["cm"] = "centimetro",
        ["pulg"] = "pulgada",
        ["pare"] = "par",
    };

    /// <summary>Clave para comparar unidades: "Und", "unid." y "Unidades" son la misma; "Und" y "Paquete" no.</summary>
    public static string Clave(string? unidad)
    {
        var t = string.Join(' ', ProductoParecidos.SinTildes(unidad).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('.');
        if (t.Length > 3 && t[^1] == 's') { t = t[..^1]; }
        return Equivalentes.GetValueOrDefault(t, t);
    }

    /// <summary>Cantidad por cada unidad distinta (las vacias no cuentan como otra unidad). Con mas de una, sumarlas no
    /// dice nada: se muestran por separado.</summary>
    public static IReadOnlyList<(string Unidad, decimal Cantidad)> PorUnidad(IEnumerable<RequerimientoDto> filas)
        => filas.Where(r => !string.IsNullOrWhiteSpace(r.UnidadMedida))
            .GroupBy(r => Clave(r.UnidadMedida))
            .Select(g => (g.First().UnidadMedida.Trim(), g.Sum(r => r.Cantidad)))
            .ToList();

    /// <summary>"20 Und + 10 Paquete": suma por unidad, en el orden en que aparecen y con el primer nombre visto. Las que
    /// quedan en cero no se nombran; lo que no tiene unidad se dice, para que las cuentas cuadren.</summary>
    public static string Texto(IEnumerable<(string? Unidad, decimal Cantidad)> cantidades, Func<decimal, string> formato)
    {
        var partes = cantidades.GroupBy(x => Clave(x.Unidad))
            .Select(g => (Unidad: string.IsNullOrWhiteSpace(g.First().Unidad) ? "sin unidad" : g.First().Unidad!.Trim(), Cantidad: g.Sum(x => x.Cantidad)))
            .Where(x => x.Cantidad != 0m)
            .Select(x => $"{formato(x.Cantidad)} {x.Unidad}")
            .ToList();
        return partes.Count == 0 ? formato(0m) : string.Join(" + ", partes);
    }
}
