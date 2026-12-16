using System.Text.RegularExpressions;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Reconstruye los estados por los que paso una tarjeta a partir de la bitacora (movimientos a mano) y de los pasos
/// del flujo. Sirve para las tareas movidas ANTES de que se guardara TaskItem.PreviousColumnId y para saber quien
/// hizo el ultimo movimiento. Puro.
/// </summary>
public static partial class TaskStageTimeline
{
    public sealed record Move(DateTimeOffset At, string Stage, string? Actor);

    // Textos que escribe ActivityBoardService: mover de columna, agregar al tablero y mover de tablero.
    [GeneratedRegex(@"^movio la tarea a la columna '(?<s>.+?)'(\. Motivo: .*)?$", RegexOptions.Singleline)]
    private static partial Regex MovedColumn();

    [GeneratedRegex(@"^(agrego la tarea al tablero|movio la tarea del tablero) '.*\(columna '(?<s>.+?)'\)", RegexOptions.Singleline)]
    private static partial Regex MovedBoard();

    /// <summary>Estado al que llego la tarjeta segun un texto de la bitacora; null si el texto no es un movimiento.</summary>
    public static string? StageFromActivity(string? text)
    {
        if (string.IsNullOrEmpty(text)) { return null; }
        var m = MovedColumn().Match(text);
        if (!m.Success) { m = MovedBoard().Match(text); }
        return m.Success ? m.Groups["s"].Value : null;
    }

    /// <summary>
    /// Ultimo movimiento que dejo la tarjeta en <paramref name="current"/> y el estado anterior. Null si la bitacora
    /// no cuadra con el estado actual (hubo un cambio sin registro): mejor no decir nada que decir algo falso.
    /// </summary>
    public static (string? Previous, Move Last)? Resolve(IEnumerable<Move> moves, string current)
    {
        var path = new List<Move>();
        foreach (var move in moves.OrderBy(m => m.At))
        {
            if (path.Count > 0 && Same(path[^1].Stage, move.Stage)) { continue; }
            path.Add(move);
        }
        if (path.Count == 0 || !Same(path[^1].Stage, current)) { return null; }
        return (path.Count > 1 ? path[^2].Stage : null, path[^1]);
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}
