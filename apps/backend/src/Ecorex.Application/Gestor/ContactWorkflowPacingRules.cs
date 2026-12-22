using Ecorex.Domain.Enums;

namespace Ecorex.Application.Gestor;

/// <summary>
/// Reglas puras del ritmo de una accion del motor de acciones por filtro (ADR-0256): tope por dia y a quien le toca
/// cuando la accion no debe repetirle a los mismos contactos (goteo "una sola vez" o rotacion "cada N dias").
/// Sin BD: el dispatcher les pasa el segmento y el historial del paso. Asi un tope de 500/dia sobre un filtro de
/// 8.000 avanza cada dia con los 500 siguientes en vez de volver a los mismos 500.
/// </summary>
public static class ContactWorkflowPacingRules
{
    /// <summary>Una ejecucion del historial del paso (cualquier ventana, cualquier dia).</summary>
    public sealed record HistoryRun(
        Guid RunId, Guid TerceroId, ContactWorkflowRunStatus Status, int Attempts, DateTimeOffset DispatchedAtUtc);

    /// <summary>Lo que toca en esta pasada: reintentos sobre filas existentes y contactos que reciben fila nueva.</summary>
    public sealed record Plan(IReadOnlyList<Guid> RetryRunIds, IReadOnlyList<Guid> NewContactIds)
    {
        public static readonly Plan Empty = new(Array.Empty<Guid>(), Array.Empty<Guid>());

        public int Count => RetryRunIds.Count + NewContactIds.Count;
    }

    /// <summary>
    /// Cupo de esta pasada: el tope por pasada (paquete) acotado por lo que le queda al dia.
    /// <paramref name="usedToday"/> = contactos ya alcanzados hoy por la accion (enviados o fallidos).
    /// </summary>
    public static int Room(int batchCap, int? dailyCap, int usedToday)
    {
        if (batchCap <= 0) { return 0; }
        if (dailyCap is not int cap) { return batchCap; }
        return Math.Max(0, Math.Min(batchCap, cap - usedToday));
    }

    /// <summary>Cuenta para el tope del dia: se intento entregar (o la accion corrio). Los saltados no gastan cupo.</summary>
    public static bool ConsumesQuota(ContactWorkflowRunStatus status) => status != ContactWorkflowRunStatus.Skipped;

    /// <summary>Inicio y fin (UTC) del dia local <paramref name="localDate"/> en la zona <paramref name="tz"/>.</summary>
    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) DayBoundsUtc(DateOnly localDate, TimeZoneInfo tz)
    {
        static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo zone)
        {
            // Una medianoche inexistente (cambio de hora) se corre una hora; la ambigua toma el primer instante.
            while (zone.IsInvalidTime(local)) { local = local.AddHours(1); }
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
        }
        var start = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return (ToUtc(start, tz), ToUtc(start.AddDays(1), tz));
    }

    /// <summary>
    /// A quien le toca en esta pasada en los modos que no repiten cada dia. Orden, todo bajo <paramref name="room"/>:
    /// <list type="number">
    ///   <item>Fallidos que aun pueden reintentarse (los mas viejos primero): ya se les intento entregar.</item>
    ///   <item>Contactos del segmento que nunca recibieron la accion, en el orden del segmento.</item>
    ///   <item>Solo en <see cref="ContactRepeatMode.AfterDays"/>: los que ya cumplieron la espera, los mas antiguos primero.</item>
    ///   <item>Saltados (sin dato o sin configuracion) que toca revisar otra vez: al final, para que no frenen a los nuevos.</item>
    /// </list>
    /// Manda la ULTIMA fila de cada contacto. Una vez cubierto el segmento, "una sola vez" ya no devuelve a nadie.
    /// </summary>
    public static Plan PlanNext(
        IReadOnlyList<Guid> segment, IEnumerable<HistoryRun> history, ContactRepeatMode mode, int? repeatAfterDays,
        int room, DateTimeOffset nowUtc)
    {
        if (room <= 0 || segment.Count == 0 || mode == ContactRepeatMode.Daily) { return Plan.Empty; }

        var latest = new Dictionary<Guid, HistoryRun>();
        foreach (var r in history)
        {
            if (!latest.TryGetValue(r.TerceroId, out var cur) || r.DispatchedAtUtc > cur.DispatchedAtUtc)
            {
                latest[r.TerceroId] = r;
            }
        }

        var failed = new List<HistoryRun>();
        var fresh = new List<Guid>();
        var again = new List<HistoryRun>();
        var skipped = new List<HistoryRun>();
        var waitUntil = mode == ContactRepeatMode.AfterDays && repeatAfterDays is int d && d > 0
            ? nowUtc.AddDays(-d)
            : (DateTimeOffset?)null;
        var seen = new HashSet<Guid>();
        foreach (var id in segment)
        {
            if (!seen.Add(id)) { continue; }
            if (!latest.TryGetValue(id, out var last))
            {
                fresh.Add(id);
                continue;
            }
            var retry = ContactWorkflowRetryPolicy.ShouldRetry(last.Status, last.Attempts, last.DispatchedAtUtc, nowUtc);
            if (retry && last.Status == ContactWorkflowRunStatus.Failed)
            {
                failed.Add(last);
            }
            else if (retry && last.Status == ContactWorkflowRunStatus.Skipped)
            {
                skipped.Add(last);
            }
            else if (last.Status is not (ContactWorkflowRunStatus.Pending or ContactWorkflowRunStatus.Processing
                         or ContactWorkflowRunStatus.Skipped)
                     && waitUntil is DateTimeOffset limit && last.DispatchedAtUtc <= limit)
            {
                again.Add(last);
            }
        }

        var retryIds = new List<Guid>();
        var newIds = new List<Guid>();
        var left = room;
        foreach (var r in failed.OrderBy(r => r.DispatchedAtUtc))
        {
            if (left == 0) { break; }
            retryIds.Add(r.RunId);
            left--;
        }
        foreach (var id in fresh)
        {
            if (left == 0) { break; }
            newIds.Add(id);
            left--;
        }
        foreach (var r in again.OrderBy(r => r.DispatchedAtUtc))
        {
            if (left == 0) { break; }
            newIds.Add(r.TerceroId);
            left--;
        }
        foreach (var r in skipped.OrderBy(r => r.DispatchedAtUtc))
        {
            if (left == 0) { break; }
            retryIds.Add(r.RunId);
            left--;
        }
        return new Plan(retryIds, newIds);
    }

    /// <summary>
    /// Contactos distintos alcanzados (fila que gasta cupo) en la vuelta actual: "una sola vez" desde siempre; "cada N
    /// dias" en los ultimos N dias; "cada dia" desde el inicio del dia local (<paramref name="dayStartUtc"/>).
    /// </summary>
    public static int Reached(
        IEnumerable<HistoryRun> history, ContactRepeatMode mode, int? repeatAfterDays, DateTimeOffset nowUtc,
        DateTimeOffset dayStartUtc)
    {
        DateTimeOffset? from = mode switch
        {
            ContactRepeatMode.Once => null,
            ContactRepeatMode.AfterDays when repeatAfterDays is int d && d > 0 => nowUtc.AddDays(-d),
            _ => dayStartUtc
        };
        return history
            .Where(r => ConsumesQuota(r.Status) && (from is null || r.DispatchedAtUtc >= from))
            .Select(r => r.TerceroId)
            .Distinct()
            .Count();
    }
}
