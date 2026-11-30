using System.Globalization;

namespace Ecorex.SuperAdmin.Components.Pages.Conciliacion;

/// <summary>
/// Valor de UN filtro rapido de la barra (lo que el usuario escribio/marco para un campo anclado).
/// Segun el tipo del campo se usan unas propiedades u otras:
///   Text            -> Sel (valores marcados, OR) o Text ("contiene")
///   Number / Date   -> V1 (desde/minimo) y V2 (hasta/maximo), inclusivos
///   Bool/Estado/... -> Op (operador del catalogo: istrue/isfalse, sin/con/ev30..., solo_dian...)
/// Se persiste por usuario dentro de las preferencias de la grilla (UserTablePreference).
/// </summary>
public sealed class QuickVal
{
    public string? Text { get; set; }
    public List<string>? Sel { get; set; }
    public string? V1 { get; set; }
    public string? V2 { get; set; }
    public string? Op { get; set; }
}

/// <summary>
/// Filtros rapidos: campos del constructor que el usuario "ancla" a la barra. Se traducen a un FilterNode
/// (grupo AND) y se evaluan con el MISMO evaluador del constructor (ConciliacionFilter.Evaluate).
/// </summary>
public static class ConciliacionQuickFilters
{
    /// <summary>Marcador del valor vacio en la seleccion multiple de texto (renglones sin dato).</summary>
    public const string EmptyToken = "__vacio__";

    public static bool IsActive(QuickVal? v, FilterField f)
    {
        if (v is null) { return false; }
        return f.Type switch
        {
            FilterFieldType.Text => v.Sel is { Count: > 0 } || !string.IsNullOrWhiteSpace(v.Text),
            FilterFieldType.Number or FilterFieldType.Date => !string.IsNullOrWhiteSpace(v.V1) || !string.IsNullOrWhiteSpace(v.V2),
            _ => !string.IsNullOrWhiteSpace(v.Op),
        };
    }

    /// <summary>Construye el arbol AND de los campos anclados que tienen valor.</summary>
    public static FilterNode Build(IEnumerable<string> pinned, IReadOnlyDictionary<string, QuickVal> vals,
        IReadOnlyList<FilterField>? extra)
    {
        var root = FilterNode.NewGroup("and");
        foreach (var key in pinned)
        {
            var f = ConciliacionFilter.FieldByKey(key, extra);
            if (f is null || !vals.TryGetValue(key, out var v) || !IsActive(v, f)) { continue; }
            switch (f.Type)
            {
                case FilterFieldType.Text:
                    if (v.Sel is { Count: > 0 })
                    {
                        var or = FilterNode.NewGroup("or");
                        foreach (var s in v.Sel)
                        {
                            or.Children.Add(s == EmptyToken
                                ? Cond(key, "empty", null)
                                : Cond(key, "eq", s));
                        }
                        root.Children.Add(or);
                    }
                    else
                    {
                        root.Children.Add(Cond(key, "contains", v.Text!.Trim()));
                    }
                    break;
                case FilterFieldType.Number:
                    if (!string.IsNullOrWhiteSpace(v.V1)) { root.Children.Add(Cond(key, "gte", v.V1)); }
                    if (!string.IsNullOrWhiteSpace(v.V2)) { root.Children.Add(Cond(key, "lte", v.V2)); }
                    break;
                case FilterFieldType.Date:
                    if (!string.IsNullOrWhiteSpace(v.V1)) { root.Children.Add(Cond(key, "dfrom", v.V1)); }
                    if (!string.IsNullOrWhiteSpace(v.V2)) { root.Children.Add(Cond(key, "dto", v.V2)); }
                    break;
                default:
                    root.Children.Add(Cond(key, v.Op!, null));
                    break;
            }
        }
        return root;
    }

    /// <summary>Cantidad de campos anclados con valor (para el badge y el "Limpiar").</summary>
    public static int CountActive(IEnumerable<string> pinned, IReadOnlyDictionary<string, QuickVal> vals,
        IReadOnlyList<FilterField>? extra)
        => pinned.Count(k => ConciliacionFilter.FieldByKey(k, extra) is { } f && vals.TryGetValue(k, out var v) && IsActive(v, f));

    /// <summary>Texto corto del valor para el chip ("Proveedor: ACME +2", "Total: 1.000 - 5.000").</summary>
    public static string Summary(QuickVal v, FilterField f)
    {
        switch (f.Type)
        {
            case FilterFieldType.Text:
                if (v.Sel is { Count: > 0 })
                {
                    var first = v.Sel[0] == EmptyToken ? "(vac\u00edo)" : v.Sel[0];
                    return v.Sel.Count == 1 ? Trunc(first) : $"{Trunc(first)} +{v.Sel.Count - 1}";
                }
                return $"\u201c{Trunc(v.Text ?? "")}\u201d";
            case FilterFieldType.Number:
                return Range(Num(v.V1), Num(v.V2));
            case FilterFieldType.Date:
                return Range(Fecha(v.V1), Fecha(v.V2));
            default:
                return ConciliacionFilter.OperatorsFor(f.Type).FirstOrDefault(o => o.Key == v.Op).Label ?? v.Op ?? "";
        }
    }

    private static string Range(string? a, string? b)
        => !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) ? $"{a} \u2013 {b}"
         : !string.IsNullOrEmpty(a) ? $"\u2265 {a}"
         : $"\u2264 {b}";

    private static string? Num(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        return decimal.TryParse(s.Trim().Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var n)
            ? n.ToString("#,0.##", CultureInfo.GetCultureInfo("es-CO")) : s;
    }

    private static string? Fecha(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("dd/MM/yyyy") : s;
    }

    private static string Trunc(string s) => s.Length <= 22 ? s : s[..21] + "\u2026";

    private static FilterNode Cond(string field, string op, string? value)
        => new() { Kind = "cond", Field = field, Operator = op, Value = value };
}
