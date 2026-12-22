using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Automatizaciones.ConciliacionDian;

/// <summary>Un paso del flujo de aprobacion de la factura: a quien se asigno, quien lo ejecuto y con que resultado.</summary>
public sealed record AprobadaPasoDto(
    string Paso, string? AsignadoA, string? EjecutadoPor, WorkflowStepStatus Estado,
    string? Resultado, string? Comentario, DateTimeOffset Inicio, DateTimeOffset? Fin);

/// <summary>Una entrada del historial de la actividad (accion o comentario), con su autor.</summary>
public sealed record AprobadaEventoDto(DateTimeOffset Fecha, string Actor, string Texto, bool EsComentario);

/// <summary>Un usuario que intervino en el proceso y en que papel(es) (solicito, paso del flujo, aprobo...).</summary>
public sealed record AprobadaParticipanteDto(string Nombre, IReadOnlyList<string> Roles);

/// <summary>
/// Factura ya autorizada: su renglon del conciliador + la actividad que la porto (terminada o cerrada) con los
/// usuarios que intervinieron. Es la fila de la pestana "Aprobados" del modulo de autorizacion.
/// </summary>
public sealed record AutorizacionAprobadaDto(
    ConciliacionDianRenglonDto Factura,
    string Actividad, Guid TaskId, TaskItemStatus EstadoTarea, string? Resultado, DateTimeOffset? FechaCierre,
    string? SolicitadoPor, string? AsignadoA, string? CerradoPor,
    IReadOnlyList<AprobadaParticipanteDto> Participantes,
    IReadOnlyList<AprobadaPasoDto> Pasos,
    IReadOnlyList<AprobadaEventoDto> Historial);

/// <summary>Facturas del modulo de autorizacion cuya actividad ya termino (pestana "Aprobados").</summary>
public interface IAutorizacionAprobadasService
{
    /// <summary>Facturas con actividad terminada o cerrada, con los usuarios del proceso. Respeta el filtro de
    /// proveedor/NIT y fechas de emision. Ordenadas por fecha de cierre (la mas reciente primero).</summary>
    Task<IReadOnlyList<AutorizacionAprobadaDto>> ListAsync(ConciliacionDianFiltro filtro, CancellationToken ct = default);
}

public sealed class AutorizacionAprobadasService : IAutorizacionAprobadasService
{
    private static readonly TaskItemStatus[] EstadosTerminados = { TaskItemStatus.Done, TaskItemStatus.Closed };

    // Solo LECTURA con contexto EFIMERO (ADR-0157): la pagina comparte su DbContext con el formulario que se
    // autoguarda; con contexto propio esta consulta nunca choca con el.
    private readonly IApplicationDbContextFactory _dbFactory;
    private readonly IConciliacionDianService _svc;

    public AutorizacionAprobadasService(IApplicationDbContextFactory dbFactory, IConciliacionDianService svc)
    {
        _dbFactory = dbFactory;
        _svc = svc;
    }

    public async Task<IReadOnlyList<AutorizacionAprobadaDto>> ListAsync(ConciliacionDianFiltro filtro, CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();

        // 1. Factura -> numero de actividad (el mismo mapa que usan el buzon y el conciliador).
        var raw = await db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == AutorizacionComprasConfigService.SolicKey)
            .Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        var renglonPorNumero = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var kv in AutorizacionComprasConfigService.ParseMap(raw))
        {
            if (Guid.TryParse(kv.Key, out var rid) && !string.IsNullOrWhiteSpace(kv.Value)) { renglonPorNumero[kv.Value.Trim()] = rid; }
        }
        if (renglonPorNumero.Count == 0) { return Array.Empty<AutorizacionAprobadaDto>(); }

        // 2. Actividades terminadas o cerradas.
        var numeros = renglonPorNumero.Keys.ToList();
        var tareas = await db.TaskItems.AsNoTracking()
            .Where(t => numeros.Contains(t.Number) && EstadosTerminados.Contains(t.Status))
            .Select(t => new { t.Id, t.Number, t.Status, t.CloseReason, t.ClosedAt, t.UpdatedAt, t.AssigneeTenantUserId, t.WorkflowInstanceId })
            .ToListAsync(ct);
        if (tareas.Count == 0) { return Array.Empty<AutorizacionAprobadaDto>(); }

        // 3. Sus facturas, con el filtro de la pantalla (proveedor/NIT y fechas de emision).
        var facturas = (await _svc.ListRenglonesPorIdsAsync(tareas.Select(t => renglonPorNumero[t.Number]).ToList(), filtro, ct))
            .ToDictionary(f => f.Id);
        tareas = tareas.Where(t => facturas.ContainsKey(renglonPorNumero[t.Number])).ToList();
        if (tareas.Count == 0) { return Array.Empty<AutorizacionAprobadaDto>(); }

        // 4. Historial de cada actividad.
        var taskIds = tareas.Select(t => t.Id).ToList();
        var eventos = (await db.TaskItemActivities.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .Select(a => new { a.TaskItemId, a.CreatedAt, a.ActorName, a.Text, a.Type })
                .ToListAsync(ct))
            .GroupBy(a => a.TaskItemId)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.CreatedAt)
                .Select(a => new AprobadaEventoDto(a.CreatedAt, (a.ActorName ?? string.Empty).Trim(), a.Text ?? string.Empty, a.Type == TaskActivityType.Comment))
                .ToList());

        // 5. Pasos del flujo con persona (asignada o ejecutora); los nodos automaticos no aportan usuarios.
        var instIds = tareas.Where(t => t.WorkflowInstanceId is not null).Select(t => t.WorkflowInstanceId!.Value).Distinct().ToList();
        var pasosRaw = instIds.Count == 0
            ? new List<PasoRaw>()
            : await (from s in db.WorkflowStepHistories.AsNoTracking()
                     join n in db.WorkflowNodes.AsNoTracking() on s.NodeId equals n.Id
                     where instIds.Contains(s.InstanceId) && (s.AssignedToTenantUserId != null || s.ExecutedByTenantUserId != null)
                     select new PasoRaw(s.InstanceId, n.Name, n.BpmnElementId, s.AssignedToTenantUserId, s.ExecutedByTenantUserId,
                         s.Status, s.ApprovalResult, s.ApprovalComment, s.CreatedAt, s.CompletedAt))
                .ToListAsync(ct);

        // 6. Nombres de los usuarios (TenantUser -> nombre del PlatformUser, o el correo).
        var userIds = pasosRaw.SelectMany(p => new[] { p.AsignadoA, p.EjecutadoPor })
            .Concat(tareas.Select(t => t.AssigneeTenantUserId))
            .Where(g => g is not null).Select(g => g!.Value).Distinct().ToList();
        var nombres = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await (from tu in db.TenantUsers.AsNoTracking()
                      join pu in db.PlatformUsers.AsNoTracking() on tu.PlatformUserId equals pu.Id into pj
                      from pu in pj.DefaultIfEmpty()
                      where userIds.Contains(tu.Id)
                      select new { tu.Id, tu.Email, Nombre = pu != null ? pu.DisplayName : null })
                    .ToListAsync(ct))
                .ToDictionary(u => u.Id, u => !string.IsNullOrWhiteSpace(u.Nombre) ? u.Nombre!.Trim() : u.Email);
        string? Nombre(Guid? id) => id is Guid g ? (nombres.TryGetValue(g, out var n) ? n : null) : null;

        var pasosPorInst = pasosRaw.GroupBy(p => p.InstanceId).ToDictionary(g => g.Key, g => g
            .OrderBy(p => p.Inicio)
            .Select(p => new AprobadaPasoDto(
                string.IsNullOrWhiteSpace(p.Nombre) ? p.BpmnId : p.Nombre!.Trim(),
                Nombre(p.AsignadoA), Nombre(p.EjecutadoPor), p.Estado, p.Resultado, p.Comentario, p.Inicio, p.Fin))
            .ToList());

        var lista = new List<AutorizacionAprobadaDto>(tareas.Count);
        foreach (var t in tareas)
        {
            var hist = eventos.TryGetValue(t.Id, out var ev) ? ev : new List<AprobadaEventoDto>();
            var pasos = t.WorkflowInstanceId is Guid wi && pasosPorInst.TryGetValue(wi, out var ps) ? ps : new List<AprobadaPasoDto>();
            var cierre = t.ClosedAt ?? t.UpdatedAt;
            var solicito = Solicitante(hist);
            var cerro = QuienCerro(hist, pasos, cierre);
            var asignado = Nombre(t.AssigneeTenantUserId);
            lista.Add(new AutorizacionAprobadaDto(
                facturas[renglonPorNumero[t.Number]], t.Number, t.Id, t.Status, t.CloseReason, cierre,
                solicito, asignado, cerro,
                Participantes(solicito, pasos, cerro, asignado),
                pasos, hist));
        }
        return lista.OrderByDescending(x => x.FechaCierre).ThenBy(x => x.Factura.NombreProveedor).ToList();
    }

    private sealed record PasoRaw(Guid InstanceId, string? Nombre, string BpmnId, Guid? AsignadoA, Guid? EjecutadoPor,
        WorkflowStepStatus Estado, string? Resultado, string? Comentario, DateTimeOffset Inicio, DateTimeOffset? Fin);

    // Autores genericos que graban el motor de flujo y las reglas: no son personas, no cuentan como usuarios.
    private static readonly HashSet<string> AutoresGenericos = new(StringComparer.OrdinalIgnoreCase) { "Sistema", "Usuario", "System" };

    /// <summary>True si el nombre es de una persona (no vacio ni un autor generico del sistema).</summary>
    public static bool EsPersona(string? nombre)
    {
        var n = (nombre ?? string.Empty).Trim();
        return n.Length > 0 && !AutoresGenericos.Contains(n);
    }

    /// <summary>Quien pidio la autorizacion: el autor de "creo la tarea"; si no esta, la primera persona del historial.</summary>
    public static string? Solicitante(IReadOnlyList<AprobadaEventoDto> historial)
    {
        var creo = historial.FirstOrDefault(e => e.Texto.StartsWith("creo la tarea", StringComparison.OrdinalIgnoreCase) && EsPersona(e.Actor));
        return creo?.Actor ?? historial.FirstOrDefault(e => EsPersona(e.Actor))?.Actor;
    }

    /// <summary>
    /// Quien termino la actividad (hasta el cierre, con 1 minuto de holgura porque el cierre y su historial se graban
    /// casi a la vez). Compite la ultima accion de una persona en el historial (p. ej. mover la tarjeta a la columna
    /// final) con el ultimo paso del flujo ejecutado por una persona (cuando el flujo cierra solo, el historial dice
    /// "Sistema"); gana la mas reciente. Sin fecha de cierre se toma lo ultimo.
    /// </summary>
    public static string? QuienCerro(IReadOnlyList<AprobadaEventoDto> historial, IReadOnlyList<AprobadaPasoDto> pasos, DateTimeOffset? cierre)
    {
        var hasta = cierre?.AddMinutes(1) ?? DateTimeOffset.MaxValue;
        var ev = historial.LastOrDefault(e => !e.EsComentario && EsPersona(e.Actor) && e.Fecha <= hasta);
        var paso = pasos
            .Where(p => EsPersona(p.EjecutadoPor) && (p.Fin ?? p.Inicio) <= hasta)
            .OrderBy(p => p.Fin ?? p.Inicio)
            .LastOrDefault();
        if (ev is null) { return paso?.EjecutadoPor; }
        if (paso is null) { return ev.Actor; }
        return (paso.Fin ?? paso.Inicio) > ev.Fecha ? paso.EjecutadoPor : ev.Actor;
    }

    /// <summary>
    /// Usuarios que intervinieron, sin repetir (por nombre, sin distinguir mayusculas) y en orden de aparicion:
    /// quien solicito, los responsables y ejecutores de cada paso del flujo, quien la termino y el responsable final.
    /// </summary>
    public static IReadOnlyList<AprobadaParticipanteDto> Participantes(
        string? solicito, IReadOnlyList<AprobadaPasoDto> pasos, string? cerro, string? asignado)
    {
        var orden = new List<string>();
        var roles = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        void Add(string? nombre, string rol)
        {
            var n = (nombre ?? string.Empty).Trim().TrimEnd('.').Trim();
            if (!EsPersona(n)) { return; }
            if (!roles.TryGetValue(n, out var rs)) { rs = new List<string>(); roles[n] = rs; orden.Add(n); }
            if (!rs.Contains(rol, StringComparer.OrdinalIgnoreCase)) { rs.Add(rol); }
        }
        Add(solicito, "Solicito");
        foreach (var p in pasos)
        {
            // El ejecutor manda; el responsable asignado se anota aparte solo si fue otra persona.
            if (p.EjecutadoPor is { Length: > 0 } ej) { Add(ej, "Ejecuto: " + p.Paso); }
            if (!string.Equals(p.AsignadoA, p.EjecutadoPor, StringComparison.OrdinalIgnoreCase)) { Add(p.AsignadoA, "Responsable: " + p.Paso); }
        }
        Add(cerro, "Aprobo / cerro");
        Add(asignado, "Responsable de la actividad");
        return orden.Select(n => new AprobadaParticipanteDto(n, roles[n])).ToList();
    }
}
