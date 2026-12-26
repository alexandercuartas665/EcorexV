using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>
/// Tareas del tablero que nacen de la conciliacion bancaria (ADR-0263): preguntar por un renglon, revisar, aprobar,
/// corregir y decidir una consignacion sin dueno. Usan el concepto elegido en la configuracion; sin concepto, la
/// conciliacion funciona igual y no crea tareas. Una falla del tablero nunca deshace la conciliacion.
/// </summary>
public interface ICbanTareasService
{
    Task<IReadOnlyList<CbanTareaDto>> DeAsync(Guid conciliacion, CancellationToken ct = default);
    /// <summary>Crea la tarea con la pregunta para otra persona y la deja ligada al renglon.</summary>
    Task<CbanResult> PedirInformacionAsync(Guid conciliacion, Guid renglon, Guid persona, string pregunta, CancellationToken ct = default);
    /// <summary>Devuelve al tablero una tarea que alguien archivo.</summary>
    Task<CbanResult> ReactivarAsync(Guid tarea, CancellationToken ct = default);
    /// <summary>Cierra la tarea del paso anterior y crea la del paso actual. Devuelve un aviso si el tablero no dejo.</summary>
    Task<string?> SincronizarAsync(Guid conciliacion, CancellationToken ct = default);
    Task<bool> PedirDecisionAsync(CbanSinDuenoDto consignacion, CancellationToken ct = default);
    Task CerrarDecisionAsync(Guid renglon, string motivo, CancellationToken ct = default);
    /// <summary>Tenants que usan tareas. Cross-tenant: solo lo llama el barrido.</summary>
    Task<IReadOnlyList<Guid>> TenantsConTareasAsync(CancellationToken ct = default);
}

public sealed class CbanTareasService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock, ITaskItemService tareas,
    IActivityBoardService tableros, ILogger<CbanTareasService> log) : ICbanTareasService
{
    private const string SinConcepto = "Falta elegir el concepto de las tareas en Configuraci\u00f3n, Tareas y PDF. Es el que dice en qu\u00e9 tablero caen.";
    private static readonly CbanTipoTarea[] DePaso = [CbanTipoTarea.Revisar, CbanTipoTarea.Aprobar, CbanTipoTarea.Corregir];

    private Guid Actor => tenant.UserId ?? Guid.Empty;

    public async Task<IReadOnlyList<CbanTareaDto>> DeAsync(Guid conciliacion, CancellationToken ct = default)
    {
        var ts = await db.CbanTareas.AsNoTracking().Where(t => t.ConciliacionId == conciliacion)
            .Join(db.TaskItems, t => t.TaskItemId, i => (Guid?)i.Id, (t, i) => new { t.Id, t.RenglonId, t.Tipo, t.CreatedAt, TareaId = i.Id, i.Number, i.Title, i.Status, i.IsArchived, Persona = i.AssigneeTenantUserId ?? t.TenantUserId })
            .OrderBy(t => t.CreatedAt).ToListAsync(ct);
        if (ts.Count == 0) { return []; }
        var ids = ts.Select(t => t.TareaId).ToList();
        var coms = (await db.TaskItemActivities.AsNoTracking().Where(a => ids.Contains(a.TaskItemId) && a.Type == TaskActivityType.Comment)
            .Select(a => new { a.TaskItemId, a.CreatedAt, a.Text, a.ActorName }).ToListAsync(ct)).GroupBy(a => a.TaskItemId).ToDictionary(g => g.Key, g => g.MaxBy(a => a.CreatedAt)!);
        var gente = await NombresAsync(ct);
        return ts.Select(t =>
        {
            var c = coms.GetValueOrDefault(t.TareaId);
            return new CbanTareaDto(t.Id, t.RenglonId, t.Tipo, t.Number, t.Title, gente.GetValueOrDefault(t.Persona) ?? "alguien que ya no est\u00e1", t.Status, t.IsArchived, c?.Text, c?.ActorName);
        }).ToList();
    }

    public async Task<CbanResult> PedirInformacionAsync(Guid conciliacion, Guid renglon, Guid persona, string pregunta, CancellationToken ct = default)
    {
        pregunta = pregunta.Trim();
        if (pregunta.Length is 0 or > 1000) { return CbanResult.Mal("Escriba la pregunta, hasta 1.000 letras."); }
        if (await CbanConfigService.YoAsync(db, tenant, ct) is not Guid yo) { return CbanResult.Mal("Su usuario no pertenece a esta empresa."); }
        if (persona == yo) { return CbanResult.Mal("Elija a otra persona: la tarea es para que alguien le conteste."); }
        if (!await db.TenantUsers.AnyAsync(u => u.Id == persona && u.Status == PlatformUserStatus.Active, ct)) { return CbanResult.Mal("Elija una persona activa."); }
        var r = await db.CbanRenglones.AsNoTracking().Include(z => z.Movimientos).FirstOrDefaultAsync(z => z.Id == renglon && z.ConciliacionId == conciliacion, ct);
        var c = await db.CbanConciliaciones.AsNoTracking().Include(z => z.Cuenta).FirstOrDefaultAsync(z => z.Id == conciliacion, ct);
        if (r is null || c is null) { return CbanResult.Mal("Ese rengl\u00f3n ya no existe. Actualice la p\u00e1gina."); }
        if (c.Estado is CbanEstado.Cerrada or CbanEstado.Anulada) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(c.Estado)} y no se puede cambiar."); }
        if ((await DeAsync(conciliacion, ct)).Any(t => t.RenglonId == renglon && t.Tipo == CbanTipoTarea.Pregunta && !t.Terminada)) { return CbanResult.Mal("Este rengl\u00f3n ya tiene una pregunta sin responder."); }
        var m = r.Movimientos.OrderBy(z => z.Lado).ThenBy(z => z.Fecha).ThenBy(z => z.Orden).First();
        var moneda = c.Cuenta!.Tipo == CbanTipoCuenta.Dolares ? "US$" : "$";
        var (t, error) = await CrearAsync(c, CbanTipoTarea.Pregunta, persona, renglon, $"Informaci\u00f3n de {m.Descripcion}, {Plata(m.Valor, moneda)}",
            $"{pregunta}\n\n{c.Codigo}, {c.Cuenta.Banco} {c.Cuenta.Numero}. Rengl\u00f3n {r.Numero} del {Dia(m.Fecha)}: {m.Descripcion}, {Plata(m.Valor, moneda)}.\nEscriba la respuesta como comentario de esta tarea y term\u00ednela.", TaskPriority.Medium, null, ct);
        if (t is null) { return CbanResult.Mal(error is null ? SinConcepto : $"No se cre\u00f3 la tarea: {error}"); }
        var nombre = (await NombresAsync(ct)).GetValueOrDefault(persona);
        db.CbanBitacoras.Add(new() { TenantId = c.TenantId, ConciliacionId = c.Id, RenglonId = renglon, TenantUserId = yo, Fecha = clock.GetUtcNow(), Texto = $"Pidi\u00f3 informaci\u00f3n a {nombre} con la tarea {t.TaskNumber}", Motivo = pregunta });
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien($"Tarea {t.TaskNumber} creada para {nombre}.", t.Id);
    }

    public async Task<CbanResult> ReactivarAsync(Guid tarea, CancellationToken ct = default)
    {
        var t = await db.CbanTareas.AsNoTracking().FirstOrDefaultAsync(z => z.Id == tarea, ct);
        if (t?.TaskItemId is not Guid id) { return CbanResult.Mal("Esa tarea ya no existe."); }
        var r = await tareas.RestoreAsync(id, Actor, await ActorNombreAsync(ct), ct);
        return r.IsOk ? CbanResult.Bien($"La tarea {t.TaskNumber} vuelve a verse en el tablero.") : CbanResult.Mal(r.Error ?? "La tarea no se pudo reactivar.");
    }

    public async Task<string?> SincronizarAsync(Guid conciliacion, CancellationToken ct = default)
    {
        try
        {
            var c = await db.CbanConciliaciones.AsNoTracking().Include(z => z.Cuenta).FirstAsync(z => z.Id == conciliacion, ct);
            if (c.Estado == CbanEstado.Suspendida) { return null; } // al reanudar vuelve al mismo paso
            (CbanTipoTarea Tipo, Guid? Persona, string Verbo)? pide = c.Estado switch
            {
                CbanEstado.EnRevision => (CbanTipoTarea.Revisar, c.RevisorTenantUserId, "Revisar"),
                CbanEstado.PorAprobar => (CbanTipoTarea.Aprobar, c.Cuenta!.AprobadorTenantUserId, "Aprobar"),
                CbanEstado.Devuelta => (CbanTipoTarea.Corregir, c.ResponsableTenantUserId, "Corregir"),
                _ => null
            };
            var abiertas = await db.CbanTareas.Where(t => t.ConciliacionId == conciliacion && t.CerradaEl == null && (DePaso.Contains(t.Tipo) || c.Estado == CbanEstado.Anulada)).ToListAsync(ct);
            var sigue = pide is null ? null : abiertas.FirstOrDefault(t => t.Tipo == pide.Value.Tipo && t.TenantUserId == pide.Value.Persona);
            foreach (var t in abiertas.Where(t => t != sigue)) { await CerrarAsync(t, $"La conciliaci\u00f3n {c.Codigo} pas\u00f3 a {Estado(c.Estado)}.", ct); }
            if (sigue is not null || pide?.Persona is not Guid persona) { return null; }
            var que = $"{c.Codigo}, {c.Cuenta!.Banco}, {Mes(c.Periodo)}";
            var (nueva, error) = await CrearAsync(c, pide.Value.Tipo, persona, null, $"{pide.Value.Verbo} {que}",
                string.IsNullOrWhiteSpace(c.Motivo) || c.Estado != CbanEstado.Devuelta ? $"Conciliaci\u00f3n bancaria {que}." : $"Conciliaci\u00f3n bancaria {que}.\nMotivo: {c.Motivo}", TaskPriority.High, c.Vence, ct);
            return nueva is null && error is not null ? "La tarea del tablero no se pudo crear: " + error : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // La conciliacion ya quedo guardada: el tablero solo avisa.
            log.LogError(ex, "Conciliacion bancaria: no se pudo actualizar el tablero de {Conciliacion}.", conciliacion);
            db.DescartarPendientes();
            return "El tablero de tareas no se pudo actualizar.";
        }
    }

    public async Task<bool> PedirDecisionAsync(CbanSinDuenoDto s, CancellationToken ct = default)
    {
        if (await db.CbanTareas.AnyAsync(t => t.RenglonId == s.RenglonId && t.Tipo == CbanTipoTarea.Decidir && t.CerradaEl == null, ct)) { return false; }
        var c = await db.CbanConciliaciones.AsNoTracking().Include(z => z.Cuenta).FirstAsync(z => z.Id == s.ConciliacionId, ct);
        if ((c.Cuenta!.RevisorTenantUserId ?? c.RevisorTenantUserId) is not Guid contador) { return false; }
        var moneda = c.Cuenta.Tipo == CbanTipoCuenta.Dolares ? "US$" : "$";
        var (t, error) = await CrearAsync(c, CbanTipoTarea.Decidir, contador, s.RenglonId, $"Decidir consignaci\u00f3n sin due\u00f1o de {Plata(s.Valor, moneda)}",
            $"Lleva {s.Dias} d\u00edas sin saberse de qui\u00e9n es: {s.Descripcion}, {Dia(s.Fecha)}, {s.Banco} ({s.Codigo}).\nSe decide en Conciliaci\u00f3n bancaria, consignaciones sin due\u00f1o.", TaskPriority.High, null, ct);
        if (t is null && error is not null) { log.LogWarning("Conciliacion bancaria: no se creo la tarea de la consignacion {Renglon}: {Error}", s.RenglonId, error); }
        return t is not null;
    }

    public async Task CerrarDecisionAsync(Guid renglon, string motivo, CancellationToken ct = default)
    {
        try
        {
            foreach (var t in await db.CbanTareas.Where(t => t.RenglonId == renglon && t.Tipo == CbanTipoTarea.Decidir && t.CerradaEl == null).ToListAsync(ct)) { await CerrarAsync(t, "Decidida: " + motivo.Trim(), ct); }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Conciliacion bancaria: no se pudo cerrar la tarea de la consignacion {Renglon}.", renglon);
            db.DescartarPendientes();
        }
    }

    public async Task<IReadOnlyList<Guid>> TenantsConTareasAsync(CancellationToken ct = default)
        => await db.CbanAjustes.IgnoreQueryFilters().Where(a => a.SubcategoriaTareasId != null).Select(a => a.TenantId).Distinct().ToListAsync(ct);

    /// <summary>
    /// Crea la tarea y su enlace. Primero se reserva el enlace y despues se crea la tarea, que maneja su propia
    /// transaccion: si falla, la reserva se quita. Sin concepto configurado devuelve (null, null).
    /// </summary>
    private async Task<(CbanTarea? Tarea, string? Error)> CrearAsync(CbanConciliacion c, CbanTipoTarea tipo, Guid persona, Guid? renglon, string titulo, string detalle, TaskPriority prioridad, DateOnly? vence, CancellationToken ct)
    {
        if (await db.CbanAjustes.AsNoTracking().Select(a => a.SubcategoriaTareasId).FirstOrDefaultAsync(ct) is not Guid concepto) { return (null, null); }
        DateTimeOffset? fin = null;
        if (vence is DateOnly v) { var tz = await ZonaAsync(ct); var local = v.ToDateTime(new TimeOnly(23, 59)); fin = new DateTimeOffset(local, tz.GetUtcOffset(local)).ToUniversalTime(); }
        var t = new CbanTarea { TenantId = c.TenantId, ConciliacionId = c.Id, RenglonId = renglon, Tipo = tipo, TenantUserId = persona };
        db.CbanTareas.Add(t);
        await db.SaveChangesAsync(ct);
        string error;
        try
        {
            var r = await tareas.CreateAsync(new CreateTaskItemRequest(titulo.Length > 200 ? titulo[..200] : titulo, null, detalle, prioridad, persona, fin, SubcategoriaId: concepto), Actor, await ActorNombreAsync(ct), ct);
            if (r.IsOk && r.Value is not null)
            {
                t.TaskItemId = r.Value.Item.Id; t.TaskNumber = r.Value.Item.Number;
                await db.SaveChangesAsync(ct);
                return (t, null);
            }
            error = r.Error ?? "el tablero no la acept\u00f3.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Conciliacion bancaria: fallo la tarea {Tipo} de {Conciliacion}.", tipo, c.Id);
            db.DescartarPendientes();
            error = "el tablero no respondi\u00f3.";
        }
        await db.CbanTareas.Where(z => z.Id == t.Id).ExecuteDeleteAsync(ct);
        db.CbanTareas.Entry(t).State = EntityState.Detached;
        return (null, error);
    }

    /// <summary>Termina la tarea y la pasa a la columna final de su tablero. Si alguien ya la termino, solo se marca.</summary>
    private async Task CerrarAsync(CbanTarea t, string nota, CancellationToken ct)
    {
        var i = t.TaskItemId is Guid id ? await db.TaskItems.AsNoTracking().Where(z => z.Id == id).Select(z => new { z.Id, z.Status, z.BoardId }).FirstOrDefaultAsync(ct) : null;
        if (i is not null && i.Status is not (TaskItemStatus.Done or TaskItemStatus.Closed))
        {
            var yo = await ActorNombreAsync(ct);
            await tareas.AddCommentAsync(i.Id, nota, Actor, yo, ct);
            // Sin encargado o en pausa no pasa directo a terminada.
            if (i.Status is TaskItemStatus.Pending or TaskItemStatus.Suspended) { await tareas.ChangeStatusAsync(i.Id, TaskItemStatus.InProgress, null, Actor, yo, ct); }
            var col = i.BoardId is Guid b ? await db.TaskBoardColumns.AsNoTracking().Where(k => k.BoardId == b && k.IsDone).OrderBy(k => k.SortOrder).Select(k => (Guid?)k.Id).FirstOrDefaultAsync(ct) : null;
            // Un tablero con conceptos de cierre no deja llegar a la columna final sin uno (ADR-0123).
            var conceptos = ActivityBoardService.ParseCloseReasons(await db.TaskBoards.AsNoTracking().Where(b2 => b2.Id == i.BoardId).Select(b2 => b2.CloseReasonsJson).FirstOrDefaultAsync(ct));
            var concepto = conceptos.FirstOrDefault(x => string.Equals(x, "Resuelto", StringComparison.OrdinalIgnoreCase)) ?? conceptos.FirstOrDefault();
            var movida = col is Guid k2 && (await tableros.MoveTaskAsync(i.Id, k2, 0, Actor, yo, concepto, cancellationToken: ct)).IsOk;
            if (!movida) { await tareas.ChangeStatusAsync(i.Id, TaskItemStatus.Done, null, Actor, yo, ct); }
        }
        t.CerradaEl = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    private async Task<string> ActorNombreAsync(CancellationToken ct)
        => tenant.UserId is Guid u && await db.PlatformUsers.AsNoTracking().Where(p => p.Id == u).Select(p => p.DisplayName).FirstOrDefaultAsync(ct) is { Length: > 0 } n ? n : "Conciliaci\u00f3n bancaria";

    private async Task<Dictionary<Guid, string>> NombresAsync(CancellationToken ct)
        => (await db.TenantUsers.AsNoTracking().Join(db.PlatformUsers, u => u.PlatformUserId, p => p.Id, (u, p) => new { u.Id, p.DisplayName, p.Email }).ToListAsync(ct))
            .ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.DisplayName) ? u.Email : u.DisplayName);

    private async Task<TimeZoneInfo> ZonaAsync(CancellationToken ct)
    {
        var id = await db.Tenants.AsNoTracking().Where(t => t.Id == tenant.TenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        try { return TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(id) ? "America/Bogota" : id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { return TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT"); }
    }
}
