using System.Globalization;
using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Programacion de mantenimientos (ADR-0222, ola 2). Una programacion de un equipo, al llegar su fecha menos la
/// anticipacion, crea una ACTIVIDAD (TaskItem) del CONCEPTO de mantenimientos configurado en el modulo. El concepto
/// es quien arranca el flujo de proceso y deja la tarjeta en su tablero (puente Concepto->Tarea de
/// <see cref="ITaskItemService.CreateAsync"/>), asi que TODOS los mantenimientos caen al mismo tablero y se atienden
/// con el mismo flujo. Las fallas reportadas desde la hoja de vida usan el mismo camino.
/// </summary>
public interface IMttoProgramacionService
{
    Task<MttoAjustesDto> AjustesAsync(CancellationToken ct = default);
    /// <summary>Conceptos activos del tenant con su flujo y tablero, para elegir el de mantenimientos.</summary>
    Task<IReadOnlyList<MttoConceptoDto>> ConceptosAsync(CancellationToken ct = default);
    Task<MttoResult> GuardarAjustesAsync(Guid? subcategoriaId, CancellationToken ct = default);

    /// <summary>Programaciones (de un equipo, o de todos con null).</summary>
    Task<IReadOnlyList<MttoProgramacionDto>> ListAsync(Guid? equipoId, CancellationToken ct = default);
    /// <summary>Actividades creadas para el equipo, con el estado vivo de cada tarea.</summary>
    Task<IReadOnlyList<MttoActividadDto>> ActividadesAsync(Guid equipoId, CancellationToken ct = default);

    Task<MttoResult> GuardarAsync(GuardarProgramacionRequest req, CancellationToken ct = default);
    Task<MttoResult> CambiarActivaAsync(Guid programacionId, bool activa, CancellationToken ct = default);
    Task<MttoResult> EliminarAsync(Guid programacionId, CancellationToken ct = default);

    /// <summary>Crea YA la actividad de la proxima fecha y avanza la programacion. Codigo = numero de la tarea.</summary>
    Task<MttoResult> GenerarAhoraAsync(Guid programacionId, CancellationToken ct = default);
    /// <summary>Actividad suelta (falla o manual) en el tablero de mantenimientos. Codigo = numero de la tarea.</summary>
    Task<MttoResult> CrearActividadAsync(CrearActividadMttoRequest req, CancellationToken ct = default);

    /// <summary>Worker: crea las actividades vencidas del tenant activo. Devuelve cuantas creo.</summary>
    Task<int> GenerarVencidasAsync(CancellationToken ct = default);

    /// <summary>Las proximas <paramref name="n"/> fechas de una recurrencia (vista previa del modal).</summary>
    static IReadOnlyList<DateOnly> Proximas(DateOnly desde, int? cada, MttoRecurrenciaUnidad unidad, int n)
    {
        var res = new List<DateOnly> { desde };
        if (cada is not int c || c <= 0) { return res; }
        var f = desde;
        while (res.Count < n) { f = MantenimientoProgramacionService.Avanzar(f, c, unidad); res.Add(f); }
        return res;
    }
}

public sealed class MantenimientoProgramacionService : IMttoProgramacionService
{
    private const int MaxAnticipa = 365;
    private const int MaxCada = 999;
    private const int MaxPorPasada = 200;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ITaskItemService _tasks;
    private readonly TimeProvider _clock;
    private readonly ILogger<MantenimientoProgramacionService> _logger;

    public MantenimientoProgramacionService(
        IApplicationDbContext db, ITenantContext tenant, ITaskItemService tasks, TimeProvider clock,
        ILogger<MantenimientoProgramacionService> logger)
    {
        _db = db;
        _tenant = tenant;
        _tasks = tasks;
        _clock = clock;
        _logger = logger;
    }

    public static DateOnly Avanzar(DateOnly fecha, int cada, MttoRecurrenciaUnidad unidad) => unidad switch
    {
        MttoRecurrenciaUnidad.Dias => fecha.AddDays(cada),
        MttoRecurrenciaUnidad.Semanas => fecha.AddDays(7 * cada),
        _ => fecha.AddMonths(cada)
    };

    // ============================================== Ajustes ==============================================

    public async Task<MttoAjustesDto> AjustesAsync(CancellationToken ct = default)
    {
        var subId = await _db.MttoAjustes.AsNoTracking().Select(a => a.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (subId is not Guid id) { return new MttoAjustesDto(null); }
        var conceptos = await ConceptosInternoAsync(id, ct);
        return new MttoAjustesDto(conceptos.FirstOrDefault());
    }

    public Task<IReadOnlyList<MttoConceptoDto>> ConceptosAsync(CancellationToken ct = default) => ConceptosInternoAsync(null, ct);

    private async Task<IReadOnlyList<MttoConceptoDto>> ConceptosInternoAsync(Guid? soloId, CancellationToken ct)
    {
        var q = _db.ActividadSubcategorias.AsNoTracking().Where(s => !s.IsArchived);
        if (soloId is Guid id) { q = q.Where(s => s.Id == id); }
        var filas = await q
            .OrderBy(s => s.Categoria!.Nombre).ThenBy(s => s.SortOrder).ThenBy(s => s.Nombre)
            .Select(s => new
            {
                s.Id,
                s.Nombre,
                Categoria = s.Categoria != null ? s.Categoria.Nombre : string.Empty,
                Flujo = s.WorkflowDefinition != null ? s.WorkflowDefinition.Name : null,
                Tablero = s.TaskBoard != null ? s.TaskBoard.Name : null,
                Columna = s.TaskBoardColumn != null ? s.TaskBoardColumn.Name : null
            })
            .ToListAsync(ct);
        return filas.Select(f => new MttoConceptoDto(f.Id, f.Nombre, f.Categoria, f.Flujo, f.Tablero, f.Columna)).ToList();
    }

    public async Task<MttoResult> GuardarAjustesAsync(Guid? subcategoriaId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        if (subcategoriaId is Guid sid && !await _db.ActividadSubcategorias.AnyAsync(s => s.Id == sid && !s.IsArchived, ct))
        {
            return MttoResult.Mal("El concepto no existe o est\u00e1 archivado.");
        }
        var ajustes = await _db.MttoAjustes.FirstOrDefaultAsync(ct);
        if (ajustes is null)
        {
            ajustes = new MttoAjustes { TenantId = tenantId };
            _db.MttoAjustes.Add(ajustes);
        }
        ajustes.SubcategoriaId = subcategoriaId;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(ajustes.Id);
    }

    // ============================================== Lectura ==============================================

    public async Task<IReadOnlyList<MttoProgramacionDto>> ListAsync(Guid? equipoId, CancellationToken ct = default)
    {
        var q = _db.MttoProgramaciones.AsNoTracking().Where(p => _db.MttoEquipos.Any(e => e.Id == p.EquipoId));
        if (equipoId is Guid eid) { q = q.Where(p => p.EquipoId == eid); }
        var progs = await q.OrderBy(p => p.ProximaFecha).ThenBy(p => p.Nombre).ToListAsync(ct);
        if (progs.Count == 0) { return Array.Empty<MttoProgramacionDto>(); }

        var eqIds = progs.Select(p => p.EquipoId).Distinct().ToList();
        var equipos = await _db.MttoEquipos.AsNoTracking().Where(e => eqIds.Contains(e.Id))
            .Select(e => new { e.Id, e.Codigo, e.Nombre, e.ClienteId, e.ResponsableTenantUserId })
            .ToDictionaryAsync(e => e.Id, ct);
        var clienteIds = equipos.Values.Where(e => e.ClienteId != null).Select(e => e.ClienteId!.Value).Distinct().ToList();
        var clientes = await _db.Terceros.AsNoTracking().Where(t => clienteIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var empresa = await NombreEmpresaAsync(ct);
        var usuarios = await UsuariosAsync(ct);
        var progIds = progs.Select(p => p.Id).ToList();
        var generadas = await _db.MttoActividades.AsNoTracking()
            .Where(a => a.ProgramacionId != null && progIds.Contains(a.ProgramacionId.Value) && a.TaskItemId != null)
            .GroupBy(a => a.ProgramacionId!.Value).Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N, ct);

        return progs.Select(p =>
        {
            var e = equipos[p.EquipoId];
            var responsableId = p.Modo switch
            {
                MttoAsignacionModo.TecnicoFijo => p.TecnicoTenantUserId,
                MttoAsignacionModo.ResponsableEquipo => e.ResponsableTenantUserId,
                _ => null
            };
            return new MttoProgramacionDto(
                p.Id, p.EquipoId, e.Codigo, e.Nombre,
                e.ClienteId is Guid c ? clientes.GetValueOrDefault(c) ?? "\u2014" : empresa,
                p.Nombre, p.Tipo, p.Cada, p.Unidad, p.ProximaFecha, p.AnticipaDias, p.DisparoFecha, p.Modo,
                p.TecnicoTenantUserId,
                responsableId is Guid r ? usuarios.GetValueOrDefault(r) : null,
                p.Activa, p.UltimoError, generadas.GetValueOrDefault(p.Id), p.Version);
        }).ToList();
    }

    public async Task<IReadOnlyList<MttoActividadDto>> ActividadesAsync(Guid equipoId, CancellationToken ct = default)
    {
        var acts = await _db.MttoActividades.AsNoTracking()
            .Where(a => a.EquipoId == equipoId && a.TaskItemId != null)
            .OrderByDescending(a => a.Fecha).ThenByDescending(a => a.CreatedAt)
            .ToListAsync(ct);
        if (acts.Count == 0) { return Array.Empty<MttoActividadDto>(); }
        var taskIds = acts.Select(a => a.TaskItemId!.Value).ToList();
        var tareas = await _db.TaskItems.AsNoTracking().Where(t => taskIds.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                t.Number,
                t.Status,
                t.AssigneeTenantUserId,
                Columna = t.Column != null ? t.Column.Name : null
            })
            .ToDictionaryAsync(t => t.Id, ct);
        var progIds = acts.Where(a => a.ProgramacionId != null).Select(a => a.ProgramacionId!.Value).Distinct().ToList();
        var progs = await _db.MttoProgramaciones.AsNoTracking().IgnoreQueryFilters()
            .Where(p => progIds.Contains(p.Id) && p.TenantId == _tenant.TenantId)
            .ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);
        var usuarios = await UsuariosAsync(ct);

        return acts.Select(a =>
        {
            var t = tareas.GetValueOrDefault(a.TaskItemId!.Value);
            return new MttoActividadDto(
                a.Id, a.Fecha, a.Tipo, a.Origen, a.Titulo, a.TaskItemId, t?.Number ?? a.TaskNumber,
                t is null ? null : EstadoTexto(t.Status),
                t?.Columna,
                t?.AssigneeTenantUserId is Guid u ? usuarios.GetValueOrDefault(u) : null,
                a.ProgramacionId is Guid pid ? progs.GetValueOrDefault(pid) : null);
        }).ToList();
    }

    // ============================================== Escritura ==============================================

    public async Task<MttoResult> GuardarAsync(GuardarProgramacionRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0) { return MttoResult.Mal("Ponle un nombre a la programaci\u00f3n."); }
        if (nombre.Length > 150) { nombre = nombre[..150]; }
        if (!Enum.IsDefined(req.Tipo) || !Enum.IsDefined(req.Unidad) || !Enum.IsDefined(req.Modo)) { return MttoResult.Mal("Datos inv\u00e1lidos."); }
        if (req.Cada is int c && (c < 1 || c > MaxCada)) { return MttoResult.Mal("La frecuencia debe estar entre 1 y " + MaxCada + "."); }
        if (req.AnticipaDias < 0 || req.AnticipaDias > MaxAnticipa) { return MttoResult.Mal("La anticipaci\u00f3n debe estar entre 0 y " + MaxAnticipa + " d\u00edas."); }
        if (req.Modo == MttoAsignacionModo.TecnicoFijo)
        {
            if (req.TecnicoId is not Guid tid) { return MttoResult.Mal("Elige el t\u00e9cnico."); }
            if (!await _db.TenantUsers.AnyAsync(u => u.Id == tid, ct)) { return MttoResult.Mal("El t\u00e9cnico no existe."); }
        }
        var equipoIds = (req.EquipoIds ?? Array.Empty<Guid>()).Distinct().ToList();
        if (equipoIds.Count == 0) { return MttoResult.Mal("Agrega al menos un equipo."); }
        var existentes = await _db.MttoEquipos.Where(e => equipoIds.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
        if (existentes.Count != equipoIds.Count) { return MttoResult.Mal("Alguno de los equipos ya no existe."); }

        if (req.Id is Guid id)
        {
            var p = await _db.MttoProgramaciones.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) { return MttoResult.Mal("Programaci\u00f3n no encontrada."); }
            Aplicar(p, req, nombre);
            p.EquipoId = equipoIds[0];
            p.UltimoError = null;
            await _db.SaveChangesAsync(ct);
            return MttoResult.Bien(p.Id);
        }

        await using var tx = await _db.BeginTransactionAsync(ct);
        Guid? primera = null;
        foreach (var eid in equipoIds)
        {
            var p = new MttoProgramacion { TenantId = tenantId, EquipoId = eid };
            Aplicar(p, req, nombre);
            _db.MttoProgramaciones.Add(p);
            primera ??= p.Id;
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(primera, equipoIds.Count.ToString(CultureInfo.InvariantCulture));
    }

    private static void Aplicar(MttoProgramacion p, GuardarProgramacionRequest req, string nombre)
    {
        p.Nombre = nombre;
        p.Tipo = req.Tipo;
        p.Cada = req.Cada;
        p.Unidad = req.Unidad;
        p.ProximaFecha = req.ProximaFecha;
        p.AnticipaDias = req.AnticipaDias;
        p.DisparoFecha = req.ProximaFecha.AddDays(-req.AnticipaDias);
        p.Modo = req.Modo;
        p.TecnicoTenantUserId = req.Modo == MttoAsignacionModo.TecnicoFijo ? req.TecnicoId : null;
        p.Activa = true;
    }

    public async Task<MttoResult> CambiarActivaAsync(Guid programacionId, bool activa, CancellationToken ct = default)
    {
        var p = await _db.MttoProgramaciones.FirstOrDefaultAsync(x => x.Id == programacionId, ct);
        if (p is null) { return MttoResult.Mal("Programaci\u00f3n no encontrada."); }
        p.Activa = activa;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(p.Id);
    }

    public async Task<MttoResult> EliminarAsync(Guid programacionId, CancellationToken ct = default)
    {
        var p = await _db.MttoProgramaciones.FirstOrDefaultAsync(x => x.Id == programacionId, ct);
        if (p is null) { return MttoResult.Mal("Programaci\u00f3n no encontrada."); }
        p.IsDeleted = true;
        p.DeletedAt = _clock.GetUtcNow();
        p.DeletedByTenantUserId = _tenant.UserId;
        p.Activa = false;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(p.Id);
    }

    public async Task<MttoResult> GenerarAhoraAsync(Guid programacionId, CancellationToken ct = default)
    {
        var p = await _db.MttoProgramaciones.FirstOrDefaultAsync(x => x.Id == programacionId, ct);
        if (p is null) { return MttoResult.Mal("Programaci\u00f3n no encontrada."); }
        return await DispararAsync(p, p.ProximaFecha, ct);
    }

    public async Task<MttoResult> CrearActividadAsync(CrearActividadMttoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var titulo = (req.Titulo ?? string.Empty).Trim();
        if (titulo.Length == 0) { return MttoResult.Mal("Describe el mantenimiento."); }
        var equipo = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == req.EquipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }

        var act = new MttoActividad
        {
            TenantId = tenantId,
            EquipoId = equipo.Id,
            Fecha = req.Fecha,
            Tipo = req.Tipo,
            Origen = req.Origen,
            Titulo = Recortar(titulo, 250)
        };
        var (ok, error, numero) = await CrearTareaAsync(act, equipo, null, req.Descripcion, req.TecnicoId, ct);
        return ok ? MttoResult.Bien(act.Id, numero) : MttoResult.Mal(error!);
    }

    public async Task<int> GenerarVencidasAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return 0; }
        var hoy = await HoyAsync(tenantId, ct);
        var vencidas = await _db.MttoProgramaciones
            .Where(p => p.Activa && p.DisparoFecha <= hoy && _db.MttoEquipos.Any(e => e.Id == p.EquipoId))
            .OrderBy(p => p.DisparoFecha)
            .Take(MaxPorPasada)
            .ToListAsync(ct);
        var creadas = 0;
        foreach (var p in vencidas)
        {
            if (ct.IsCancellationRequested) { break; }
            // Si el worker estuvo detenido varias ventanas, se crea UNA actividad: la de la ultima ventana vencida
            // (no una avalancha de tareas atrasadas del mismo equipo).
            var ventana = p.ProximaFecha;
            if (p.Cada is int c && c > 0)
            {
                for (var guard = 0; guard < 1000; guard++)
                {
                    var sig = Avanzar(ventana, c, p.Unidad);
                    if (sig.AddDays(-p.AnticipaDias) > hoy) { break; }
                    ventana = sig;
                }
            }
            try
            {
                var r = await DispararAsync(p, ventana, ct);
                if (r.Ok) { creadas++; }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Mantenimientos: fallo la programacion {ProgramacionId}.", p.Id);
            }
        }
        return creadas;
    }

    // ============================================== Nucleo ==============================================

    /// <summary>
    /// Crea la actividad de la ventana <paramref name="ventana"/> y avanza la programacion. La ventana se RESERVA
    /// primero (fila MttoActividad con indice unico programacion+fecha) para que dos pasadas no creen dos tareas.
    /// </summary>
    private async Task<MttoResult> DispararAsync(MttoProgramacion p, DateOnly ventana, CancellationToken ct)
    {
        var equipo = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == p.EquipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }

        // Reserva huerfana (el proceso murio entre la reserva y la tarea): se libera pasado un margen.
        var margen = _clock.GetUtcNow().AddMinutes(-10);
        var huerfanas = await _db.MttoActividades
            .Where(a => a.ProgramacionId == p.Id && a.Fecha == ventana && a.TaskItemId == null && a.CreatedAt < margen)
            .ToListAsync(ct);
        if (huerfanas.Count > 0)
        {
            _db.MttoActividades.RemoveRange(huerfanas);
            await _db.SaveChangesAsync(ct);
        }
        var yaCreada = await _db.MttoActividades.AnyAsync(a => a.ProgramacionId == p.Id && a.Fecha == ventana && a.TaskItemId != null, ct);
        string? numero = null;
        if (!yaCreada)
        {
            var act = new MttoActividad
            {
                TenantId = p.TenantId,
                EquipoId = p.EquipoId,
                ProgramacionId = p.Id,
                Fecha = ventana,
                Tipo = p.Tipo,
                Origen = MttoActividadOrigen.Programacion,
                Titulo = Recortar(p.Nombre, 250)
            };
            var tecnico = p.Modo switch
            {
                MttoAsignacionModo.TecnicoFijo => p.TecnicoTenantUserId,
                MttoAsignacionModo.ResponsableEquipo => equipo.ResponsableTenantUserId,
                _ => null
            };
            var (ok, error, num) = await CrearTareaAsync(act, equipo, p, null, tecnico, ct);
            if (!ok)
            {
                p.UltimoError = Recortar(error ?? "No se pudo crear la actividad.", 600);
                await GuardarSilenciosoAsync(ct);
                return MttoResult.Mal(error!);
            }
            numero = num;
        }

        // Avance: la siguiente ventana se cuenta DESDE la ventana disparada; una sola vez -> se desactiva.
        if (p.Cada is int c && c > 0)
        {
            p.ProximaFecha = Avanzar(ventana, c, p.Unidad);
            p.DisparoFecha = p.ProximaFecha.AddDays(-p.AnticipaDias);
        }
        else
        {
            p.Activa = false;
        }
        p.UltimoError = null;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Alguien edito la programacion a la vez: la actividad ya quedo creada y reservada; la proxima pasada
            // recalcula sobre la version nueva sin duplicar (la reserva lo impide).
            _logger.LogWarning("Mantenimientos: la programacion {ProgramacionId} cambio mientras se disparaba.", p.Id);
        }
        return MttoResult.Bien(p.Id, numero);
    }

    /// <summary>
    /// Crea la tarea del concepto de mantenimientos para <paramref name="act"/> y deja el enlace. No va en una
    /// transaccion propia porque <see cref="ITaskItemService.CreateAsync"/> maneja la suya (tarea + flujo): si la
    /// tarea falla se retira la reserva (compensacion) y no queda nada a medias.
    /// </summary>
    private async Task<(bool Ok, string? Error, string? Numero)> CrearTareaAsync(
        MttoActividad act, MttoEquipo equipo, MttoProgramacion? prog, string? detalle, Guid? tecnico, CancellationToken ct)
    {
        var subId = await _db.MttoAjustes.AsNoTracking().Select(a => a.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (subId is not Guid subcategoriaId)
        {
            return (false, "Falta configurar el concepto de mantenimientos (Configuraci\u00f3n > Programaci\u00f3n): es el que define el flujo y el tablero.", null);
        }

        // 1) Reserva de la ventana (solo programaciones: el indice unico programacion+fecha la hace idempotente).
        _db.MttoActividades.Add(act);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.MttoActividades.Entry(act).State = EntityState.Detached;
            return (false, "Esta fecha ya tiene su actividad creada.", null);
        }

        // 2) La tarea: el concepto arranca el flujo y la deja en su tablero.
        var tz = await ZonaAsync(act.TenantId, ct);
        var cliente = equipo.ClienteId is Guid cid
            ? await _db.Terceros.AsNoTracking().Where(t => t.Id == cid).Select(t => t.Nombre).FirstOrDefaultAsync(ct)
            : null;
        var tipoEquipo = await _db.MttoTiposEquipo.AsNoTracking().IgnoreQueryFilters()
            .Where(t => t.Id == equipo.TipoEquipoId).Select(t => t.Nombre).FirstOrDefaultAsync(ct);
        var titulo = Recortar(TipoTexto(act.Tipo) + " \u00b7 " + equipo.Codigo + " " + equipo.Nombre + " \u00b7 " + act.Titulo, 200);
        var request = new CreateTaskItemRequest(
            Title: titulo,
            ActivityTypeId: null,
            Description: Descripcion(act, equipo, prog, cliente, tipoEquipo, detalle),
            Priority: equipo.Criticidad == MttoCriticidad.Alta || act.Origen == MttoActividadOrigen.Falla ? TaskPriority.High : TaskPriority.Medium,
            AssigneeTenantUserId: tecnico,
            DueDate: Local(act.Fecha, new TimeOnly(23, 59), tz),
            StartDate: Local(act.Fecha, new TimeOnly(8, 0), tz),
            SubcategoriaId: subcategoriaId,
            TerceroId: equipo.ClienteId);
        var actor = _tenant.UserId ?? prog?.CreatedBy ?? Guid.Empty;
        var actorName = _tenant.UserId is null ? "Mantenimientos (programaci\u00f3n)" : "Mantenimientos";
        TaskCoreResult<TaskItemDetailDto> result;
        try
        {
            result = await _tasks.CreateAsync(request, actor, actorName, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // El contexto se comparte en el barrido: lo que la tarea dejo a medias se descarta y se libera la reserva.
            _logger.LogError(ex, "Mantenimientos: fallo la creacion de la actividad del equipo {EquipoId}.", equipo.Id);
            _db.DescartarPendientes();
            _db.MttoActividades.Remove(act);
            await GuardarSilenciosoAsync(ct);
            return (false, "No se pudo crear la actividad: " + ex.GetBaseException().Message, null);
        }
        if (!result.IsOk || result.Value is null)
        {
            _db.MttoActividades.Remove(act);
            await GuardarSilenciosoAsync(ct);
            return (false, "No se pudo crear la actividad: " + result.Error, null);
        }

        // 3) Enlace equipo <-> tarea.
        act.TaskItemId = result.Value.Item.Id;
        act.TaskNumber = result.Value.Item.Number;
        await _db.SaveChangesAsync(ct);
        return (true, null, act.TaskNumber);
    }

    private static string Descripcion(MttoActividad act, MttoEquipo e, MttoProgramacion? prog, string? cliente, string? tipoEquipo, string? detalle)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(detalle)) { sb.AppendLine(detalle.Trim()).AppendLine(); }
        sb.AppendLine((prog is null ? "Mantenimiento: " : "Mantenimiento programado: ") + act.Titulo + " (" + TipoTexto(act.Tipo) + ")");
        sb.AppendLine("Equipo: " + e.Codigo + " " + e.Nombre + (string.IsNullOrWhiteSpace(tipoEquipo) ? string.Empty : " \u00b7 " + tipoEquipo));
        sb.AppendLine("Cliente: " + (cliente ?? "Equipo propio"));
        var donde = string.Join(" \u00b7 ", new[] { e.Sede, e.Ubicacion }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (donde.Length > 0) { sb.AppendLine("Ubicaci\u00f3n: " + donde); }
        var mm = string.Join(" ", new[] { e.Marca, e.Modelo }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (mm.Length > 0 || !string.IsNullOrWhiteSpace(e.Serial))
        {
            sb.AppendLine("Marca/modelo: " + (mm.Length > 0 ? mm : "\u2014") + (string.IsNullOrWhiteSpace(e.Serial) ? string.Empty : " \u00b7 Serie " + e.Serial));
        }
        sb.AppendLine("Fecha programada: " + act.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        if (prog?.Cada is int c) { sb.AppendLine("Frecuencia: cada " + c + " " + UnidadTexto(prog.Unidad, c)); }
        sb.Append("Hoja de vida: /mantenimientos?equipo=" + e.Id);
        return sb.ToString();
    }

    // ============================================== Utilidades ==============================================

    public static string TipoTexto(MttoIntervencionTipo t) => t switch
    {
        MttoIntervencionTipo.Preventivo => "Preventivo",
        MttoIntervencionTipo.Correctivo => "Correctivo",
        MttoIntervencionTipo.Inspeccion => "Inspecci\u00f3n",
        MttoIntervencionTipo.Instalacion => "Instalaci\u00f3n",
        MttoIntervencionTipo.Mejora => "Mejora",
        MttoIntervencionTipo.Calibracion => "Calibraci\u00f3n",
        _ => t.ToString()
    };

    public static string UnidadTexto(MttoRecurrenciaUnidad u, int n) => u switch
    {
        MttoRecurrenciaUnidad.Dias => n == 1 ? "d\u00eda" : "d\u00edas",
        MttoRecurrenciaUnidad.Semanas => n == 1 ? "semana" : "semanas",
        _ => n == 1 ? "mes" : "meses"
    };

    public static string EstadoTexto(TaskItemStatus s) => s switch
    {
        TaskItemStatus.Pending => "Pendiente",
        TaskItemStatus.Active => "Activa",
        TaskItemStatus.InProgress => "En curso",
        TaskItemStatus.Done => "Hecha",
        TaskItemStatus.Suspended => "Suspendida",
        TaskItemStatus.Closed => "Cerrada",
        _ => s.ToString()
    };

    private async Task<DateOnly> HoyAsync(Guid tenantId, CancellationToken ct)
    {
        var tz = await ZonaAsync(tenantId, ct);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), tz).DateTime);
    }

    private async Task<TimeZoneInfo> ZonaAsync(Guid tenantId, CancellationToken ct)
        => ScheduledJobRecurrence.ResolveTimeZone(await _db.Tenants.Where(t => t.Id == tenantId)
            .Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct));

    private static DateTimeOffset Local(DateOnly fecha, TimeOnly hora, TimeZoneInfo tz)
    {
        var local = fecha.ToDateTime(hora, DateTimeKind.Unspecified);
        // Npgsql solo acepta timestamptz en UTC: la hora local del tenant se lleva a UTC.
        return new DateTimeOffset(local, tz.GetUtcOffset(local)).ToUniversalTime();
    }

    private async Task<string> NombreEmpresaAsync(CancellationToken ct)
        => await _db.Tenants.Where(t => t.Id == _tenant.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct) ?? "Mi empresa";

    private async Task<IReadOnlyDictionary<Guid, string>> UsuariosAsync(CancellationToken ct)
    {
        var usuarios = await _db.TenantUsers.AsNoTracking()
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
            .ToListAsync(ct);
        return usuarios.ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre!);
    }

    private async Task GuardarSilenciosoAsync(CancellationToken ct)
    {
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) { _logger.LogWarning(ex, "Mantenimientos: no se pudo guardar el estado de error."); }
    }

    private static string Recortar(string s, int max) => s.Length <= max ? s : s[..max];
}

/// <summary>
/// Barrido de plataforma del worker de mantenimientos: SOLO ids de tenant con programaciones por disparar. La
/// ejecucion va acotada a cada tenant con su contexto (filtro global).
/// </summary>
public interface IMttoProgramacionDispatcher
{
    Task<IReadOnlyList<Guid>> TenantsConVencidasAsync(DateTimeOffset nowUtc, CancellationToken ct = default);
}

public sealed class MttoProgramacionDispatcher : IMttoProgramacionDispatcher
{
    private readonly IApplicationDbContext _db;

    public MttoProgramacionDispatcher(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> TenantsConVencidasAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        // Margen de un dia: ninguna zona horaria va mas de 14 h por delante de UTC; cada tenant re-filtra con SU "hoy".
        var limite = DateOnly.FromDateTime(nowUtc.UtcDateTime).AddDays(1);
        return await _db.MttoProgramaciones.IgnoreQueryFilters()
            .Where(p => p.Activa && !p.IsDeleted && p.DisparoFecha <= limite)
            .Select(p => p.TenantId)
            .Distinct()
            .ToListAsync(ct);
    }
}
