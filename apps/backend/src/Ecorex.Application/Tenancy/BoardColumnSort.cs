using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ecorex.Application.Tenancy;

/// <summary>Un nivel del orden en cascada de una columna del tablero: campo + direccion.</summary>
public sealed record BoardSortLevel(string Field, bool Desc);

/// <summary>
/// Orden en cascada de las tarjetas por columna del tablero, guardado POR USUARIO (UserTablePreference, clave
/// <see cref="PrefKey"/>). Es solo de vista: no cambia el orden manual (BoardSortOrder) que ven los demas.
/// Los vacios (sin fecha, sin encargado...) van siempre al final, sea ascendente o descendente.
/// </summary>
public static class BoardColumnSort
{
    public const int MaxLevels = 3;

    /// <summary>Campos ordenables: clave estable (la que se guarda) -> etiqueta visible.</summary>
    public static readonly IReadOnlyList<(string Key, string Label)> Fields = new[]
    {
        ("due", "Fecha limite"),
        ("priority", "Prioridad"),
        ("entered", "Llegada a la columna"),
        ("created", "Fecha de creacion"),
        ("start", "Fecha de inicio"),
        ("number", "Numero"),
        ("title", "Titulo / cliente"),
        ("assignee", "Encargado"),
        ("progress", "Progreso"),
    };

    public static string PrefKey(Guid boardId) => $"tablero-orden:{boardId:N}";

    public static string LabelOf(string field)
        => Fields.FirstOrDefault(f => f.Key == field).Label ?? field;

    /// <summary>Texto corto del orden (ej. "Fecha limite asc, Prioridad desc") para el tooltip.</summary>
    public static string Describe(IReadOnlyList<BoardSortLevel> levels)
        => string.Join(", ", levels.Select(l => $"{LabelOf(l.Field)} {(l.Desc ? "desc" : "asc")}"));

    /// <summary>Lee las preferencias (columna -> niveles). JSON vacio o invalido = sin orden.</summary>
    public static Dictionary<Guid, IReadOnlyList<BoardSortLevel>> Parse(string? json)
    {
        var result = new Dictionary<Guid, IReadOnlyList<BoardSortLevel>>();
        if (string.IsNullOrWhiteSpace(json)) { return result; }
        try
        {
            var dto = JsonSerializer.Deserialize<PrefsDto>(json);
            if (dto?.Columns is null) { return result; }
            foreach (var (key, levels) in dto.Columns)
            {
                if (!Guid.TryParse(key, out var colId) || levels is null) { continue; }
                var clean = Normalize(levels.Select(l => new BoardSortLevel(l.F ?? "", l.D)));
                if (clean.Count > 0) { result[colId] = clean; }
            }
        }
        catch (JsonException)
        {
            // Preferencia corrupta: se ignora (el tablero queda en su orden manual).
        }

        return result;
    }

    public static string Serialize(IReadOnlyDictionary<Guid, IReadOnlyList<BoardSortLevel>> byColumn)
    {
        var dto = new PrefsDto
        {
            Columns = byColumn
                .Where(kv => kv.Value.Count > 0)
                .ToDictionary(kv => kv.Key.ToString("N"), kv => kv.Value.Select(l => new LevelDto { F = l.Field, D = l.Desc }).ToList()),
        };
        return JsonSerializer.Serialize(dto);
    }

    /// <summary>Quita campos desconocidos y repetidos, y recorta a <see cref="MaxLevels"/>.</summary>
    public static IReadOnlyList<BoardSortLevel> Normalize(IEnumerable<BoardSortLevel> levels)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return levels
            .Where(l => Fields.Any(f => f.Key == l.Field) && seen.Add(l.Field))
            .Take(MaxLevels)
            .ToList();
    }

    /// <summary>
    /// Ordena las tarjetas por los niveles en cascada. Sin niveles devuelve la lista tal cual (orden manual).
    /// <paramref name="primaryContact"/>: el titulo visible de la tarjeta es el contacto (como en el tablero).
    /// </summary>
    public static IReadOnlyList<ActivityCardDto> Apply(
        IReadOnlyList<ActivityCardDto> cards, IReadOnlyList<BoardSortLevel>? levels, bool primaryContact = false)
    {
        if (levels is null || levels.Count == 0 || cards.Count < 2) { return cards; }
        var indexed = cards.Select((c, i) => (Card: c, Index: i)).ToList();
        indexed.Sort((a, b) =>
        {
            foreach (var level in levels)
            {
                var cmp = Compare(a.Card, b.Card, level, primaryContact);
                if (cmp != 0) { return cmp; }
            }

            return a.Index.CompareTo(b.Index); // estable: empata -> orden manual
        });
        return indexed.Select(x => x.Card).ToList();
    }

    private static int Compare(ActivityCardDto a, ActivityCardDto b, BoardSortLevel level, bool primaryContact)
        => level.Field switch
        {
            "due" => NullsLast(a.DueDate, b.DueDate, level.Desc),
            "priority" => Directed(((int)a.Priority).CompareTo((int)b.Priority), level.Desc),
            "entered" => NullsLast(a.ColumnEnteredAt ?? Created(a), b.ColumnEnteredAt ?? Created(b), level.Desc),
            "created" => NullsLast(Created(a), Created(b), level.Desc),
            "start" => NullsLast(a.StartDate, b.StartDate, level.Desc),
            "number" => Directed(NaturalCompare(a.Number, b.Number), level.Desc),
            "title" => NullsLast(TitleOf(a, primaryContact), TitleOf(b, primaryContact), level.Desc),
            "assignee" => NullsLast(a.Assignee?.DisplayName, b.Assignee?.DisplayName, level.Desc),
            "progress" => Directed(Progress(a).CompareTo(Progress(b)), level.Desc),
            _ => 0,
        };

    private static DateTimeOffset? Created(ActivityCardDto c) => c.CreatedAt == default ? null : c.CreatedAt;

    private static string? TitleOf(ActivityCardDto c, bool primaryContact)
        => primaryContact && !string.IsNullOrWhiteSpace(c.RequesterName) ? c.RequesterName : c.Title;

    private static int Progress(ActivityCardDto c)
    {
        var total = c.ChecklistTotal + c.SubtaskTotal;
        return total == 0 ? 0 : (c.ChecklistDone + c.SubtaskDone) * 100 / total;
    }

    private static int Directed(int cmp, bool desc) => desc ? -cmp : cmp;

    private static int NullsLast<T>(T? a, T? b, bool desc) where T : struct, IComparable<T>
    {
        if (a is null && b is null) { return 0; }
        if (a is null) { return 1; }
        if (b is null) { return -1; }
        return Directed(a.Value.CompareTo(b.Value), desc);
    }

    private static int NullsLast(string? a, string? b, bool desc)
    {
        var ea = string.IsNullOrWhiteSpace(a);
        var eb = string.IsNullOrWhiteSpace(b);
        if (ea && eb) { return 0; }
        if (ea) { return 1; }
        if (eb) { return -1; }
        return Directed(string.Compare(a!.Trim(), b!.Trim(), StringComparison.CurrentCultureIgnoreCase), desc);
    }

    /// <summary>Compara "T00017" vs "T00123" por la parte numerica (y luego como texto).</summary>
    private static int NaturalCompare(string? a, string? b)
    {
        static (string Prefix, long Num) Split(string? s)
        {
            s ??= "";
            var i = s.Length;
            while (i > 0 && char.IsDigit(s[i - 1])) { i--; }
            return (s[..i], i < s.Length && long.TryParse(s[i..], out var n) ? n : -1);
        }

        var (pa, na) = Split(a);
        var (pb, nb) = Split(b);
        var cmp = string.Compare(pa, pb, StringComparison.OrdinalIgnoreCase);
        return cmp != 0 ? cmp : na.CompareTo(nb);
    }

    private sealed class PrefsDto
    {
        [JsonPropertyName("columns")]
        public Dictionary<string, List<LevelDto>?>? Columns { get; set; }
    }

    private sealed class LevelDto
    {
        [JsonPropertyName("f")]
        public string? F { get; set; }

        [JsonPropertyName("d")]
        public bool D { get; set; }
    }
}
