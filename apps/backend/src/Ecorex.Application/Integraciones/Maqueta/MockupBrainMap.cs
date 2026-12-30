using System.Text.Encodings.Web;
using System.Text.Json;

namespace Ecorex.Application.Integraciones.Maqueta;

/// <summary>
/// Mapa del cerebro POR PARTES (ADR-0274, portado de VISAL): una linea JSON por lote, para que el navegador lo pinte a
/// medida que llega. Orden: los nodos mas conectados primero (la estructura se ve desde el primer lote). Lineas:
/// - meta: totales, grupos de la leyenda [nombre, color, total, hueco] y carpetas (rutas).
/// - lote: "n" = nodos [titulo, tipo, grupo, carpeta, id] (tipo segun <see cref="KindIndex"/>; carpeta -1 = ninguna;
///   id = id de la nota o llave del resto) y "e" = enlaces como pares de posiciones ya enviadas.
/// - fin.
/// El grupo de una nota es su carpeta principal; si una sola carpeta tiene mas de la mitad de las notas, sus subcarpetas
/// salen como grupos propios (si no, todo el mapa seria una nube de un color).
/// Puro (sin EF). Lleva titulos y carpetas, nunca el cuerpo de las notas.
/// </summary>
public static class MockupBrainMap
{
    public const string NeutralColor = "#A1A1AA";

    /// <summary>El primer lote es corto para que algo se vea enseguida.</summary>
    public const int FirstBatch = 120;
    public const int BatchSize = 400;

    /// <summary>Tonos de ECOREX en el tema oscuro (--t-* de app.css) y cinco mas de la misma familia. Despues: neutro.</summary>
    private static readonly string[] FolderColors =
    {
        "#B79CFF", "#7FB0FF", "#5FD897", "#F0C46A", "#FF8DA3", "#5CD0D6", "#FFA36B", "#E58BE0", "#B8DB6E", "#9FB0C4",
    };

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Grupos que no son una carpeta ('|' no se admite en el nombre de una carpeta).
    private const string Pages = "|1";
    private const string Tasks = "|2";
    private const string Tags = "|3";
    private const string Missing = "|4";

    public static IEnumerable<string> Lines(MockupBrainGraphDto graph)
    {
        var nodes = graph.Nodes.OrderByDescending(n => n.Degree).ThenBy(n => n.Label, StringComparer.Ordinal)
            .ThenBy(n => n.Id, StringComparer.Ordinal).ToList();

        var split = FolderToSplit(nodes);
        string GroupOf(MockupBrainNodeDto n) => GroupKey(n, split);
        var totals = nodes.GroupBy(GroupOf, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => Order(g.Key)).ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, Count: g.Count())).ToList();
        var groupIndex = totals.Select((g, i) => (g.Key, i)).ToDictionary(x => x.Key, x => x.i, StringComparer.OrdinalIgnoreCase);
        var hasFolders = totals.Any(g => Order(g.Key) == 0);

        var folders = nodes.Where(n => n.Folder is not null).Select(n => n.Folder!)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        var folderIndex = folders.Select((f, i) => (f, i)).ToDictionary(x => x.f, x => x.i, StringComparer.OrdinalIgnoreCase);

        // Cada enlace viaja con el lote de su extremo mas tardio: al llegar, los dos nodos ya estan.
        var position = nodes.Select((n, i) => (n.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        var seen = new HashSet<(int, int)>();
        var byNode = new Dictionary<int, List<int>>();
        foreach (var edge in graph.Edges)
        {
            if (!position.TryGetValue(edge.Source, out var a) || !position.TryGetValue(edge.Target, out var b) || a == b) { continue; }
            var (first, last) = a < b ? (a, b) : (b, a);
            if (!seen.Add((first, last))) { continue; }
            if (!byNode.TryGetValue(last, out var list)) { byNode[last] = list = new List<int>(); }
            list.Add(first);
        }

        yield return JsonSerializer.Serialize(new
        {
            t = "meta",
            nodos = nodes.Count,
            enlaces = seen.Count,
            notas = nodes.Count(n => n.Kind == MockupBrainLinkKinds.Note),
            grupos = totals.Select((g, i) => Legend(g.Key, g.Count, i, hasFolders)),
            carpetas = folders,
        }, Json);

        for (var start = 0; start < nodes.Count;)
        {
            var end = Math.Min(nodes.Count, start + (start == 0 ? FirstBatch : BatchSize));
            var n = new List<object[]>(end - start);
            var e = new List<int>();
            for (var i = start; i < end; i++)
            {
                var node = nodes[i];
                n.Add(new object[]
                {
                    node.Label, KindIndex(node.Kind), groupIndex[GroupOf(node)],
                    node.Folder is null ? -1 : folderIndex[node.Folder], node.NoteId?.ToString("D") ?? node.Key ?? string.Empty,
                });
                if (!byNode.TryGetValue(i, out var others)) { continue; }
                foreach (var j in others) { e.Add(j); e.Add(i); }
            }
            yield return JsonSerializer.Serialize(new { t = "lote", n, e }, Json);
            start = end;
        }
        yield return "{\"t\":\"fin\"}";
    }

    /// <summary>Posicion del tipo en KINDS de cerebro-mapa.js (0 nota, 1 etiqueta, 2 pendiente, 4 pantalla, 5 tarjeta).</summary>
    public static int KindIndex(string kind) => kind switch
    {
        MockupBrainLinkKinds.Note => 0,
        MockupBrainLinkKinds.Tag => 1,
        "missing" => 2,
        MockupBrainLinkKinds.Page => 4,
        MockupBrainLinkKinds.Task => 5,
        _ => 3,
    };

    /// <summary>Carpeta principal con mas de la mitad de las notas y al menos dos subcarpetas; null si no hay.</summary>
    private static string? FolderToSplit(IReadOnlyList<MockupBrainNodeDto> nodes)
    {
        var notes = nodes.Where(n => n.Kind == MockupBrainLinkKinds.Note).ToList();
        var biggest = notes.Where(n => n.Folder is not null).GroupBy(n => Segment(n.Folder!, 0)!, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count()).FirstOrDefault();
        if (biggest is null || biggest.Count() * 2 <= notes.Count) { return null; }
        var children = biggest.Select(n => Segment(n.Folder!, 1)).Where(s => s is not null).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        return children >= 2 ? biggest.Key : null;
    }

    private static string? Segment(string folder, int level)
    {
        var parts = folder.Split('/');
        return level < parts.Length ? parts[level] : null;
    }

    private static string GroupKey(MockupBrainNodeDto n, string? split)
    {
        switch (n.Kind)
        {
            case MockupBrainLinkKinds.Page: return Pages;
            case MockupBrainLinkKinds.Task: return Tasks;
            case MockupBrainLinkKinds.Tag: return Tags;
            case "missing": return Missing;
        }
        if (n.Folder is null) { return string.Empty; }
        var root = Segment(n.Folder, 0)!;
        return string.Equals(root, split, StringComparison.OrdinalIgnoreCase) && Segment(n.Folder, 1) is { } child ? root + "/" + child : root;
    }

    /// <summary>Primero las carpetas, luego las notas sin carpeta y al final lo que no es una nota.</summary>
    private static int Order(string key) => key.Length == 0 ? 1 : key[0] == '|' ? 1 + (key[1] - '0') : 0;

    private static object[] Legend(string key, int count, int index, bool hasFolders) => key switch
    {
        Pages => new object[] { "Pantallas", "#C9DAF7", count, 0 },
        Tasks => new object[] { "Tarjetas", "#F3E2BD", count, 0 },
        Tags => new object[] { "Etiquetas", "#C4E8D2", count, 0 },
        Missing => new object[] { "Pendientes de crear", "#8A8A94", count, 1 },
        // Sin carpetas en todo el cerebro, las notas llevan el violeta de siempre y no "Sin carpeta".
        "" => hasFolders ? new object[] { "Sin carpeta", NeutralColor, count, 0 } : new object[] { "Notas", FolderColors[0], count, 0 },
        _ => new object[] { key[(key.LastIndexOf('/') + 1)..], index < FolderColors.Length ? FolderColors[index] : NeutralColor, count, 0 },
    };
}
