using System.Globalization;
using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Programacion de mantenimientos (ADR-0225, ola 2). Una programacion de un equipo, al llegar su fecha menos la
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
    /// <summary>Concepto de las tareas "Recoger equipo" (G3). Null = sin recogidas.</summary>
    Task<MttoResult> GuardarRecogidaAsync(Guid? subcategoriaId, CancellationToken ct = default);
    /// <summary>
    /// Codigos de la convencion de cierre (<see cref="MttoCampos.Cierre"/>) y de las actas (<see cref="MttoCampos.Actas"/>)
    /// que NO estan en los formularios del flujo del concepto elegido o en los formularios de las actas. Un codigo que
    /// falta deja de llenar la hoja de vida en silencio: la configuracion lo avisa (no bloquea). Vacio = todo en orden
    /// (o sin concepto elegido).
    /// </summary>
    Task<IReadOnlyList<MttoCodigoFaltanteDto>> RevisarCodigosAsync(CancellationToken ct = default);

    /// <summary>Programaciones (de un equipo, o de todos con null).</summary>
    Task<IReadOnlyList<MttoProgramacionDto>> ListAsync(Guid? equipoId, CancellationToken ct = default);
    /// <summary>Actividades creadas para el equipo, con el estado vivo de cada tarea.</summary>
    Task<IReadOnlyList<MttoActividadDto>> ActividadesAsync(Guid equipoId, CancellationToken ct = default);
    /// <summary>Planeador (hallazgo 7): fechas de mantenimiento de TODOS los equipos entre dos dias: las proyectadas
    /// de las programaciones activas (con su recurrencia) y las actividades ya creadas.</summary>
    Task<IReadOnlyList<MttoPlanItemDto>> PlaneadorAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    Task<MttoResult> GuardarAsync(GuardarProgramacionRequest req, CancellationToken ct = default);
    Task<MttoResult> CambiarActivaAsync(Guid programacionId, bool activa, CancellationToken ct = default);
    Task<MttoResult> EliminarAsync(Guid programacionId, CancellationToken ct = default);

    /// <summary>Crea YA la actividad de la proxima fecha y avanza la programacion. Codigo = numero de la tarea.</summary>
    Task<MttoResult> GenerarAhoraAsync(Guid programacionId, CancellationToken ct = default);
    /// <summary>Actividad suelta (falla o manual) en el tablero de mantenimientos. Codigo = numero de la tarea.</summary>
    Task<MttoResult> CrearActividadAsync(CrearActividadMttoRequest req, CancellationToken ct = default);

    /// <summary>Worker: crea las actividades vencidas del tenant activo. Devuelve cuantas creo.</summary>
    Task<int> GenerarVencidasAsync(CancellationToken ct = default);

    /// <summary>
    /// Cierre -> hoja de vida: las actividades cuya tarea quedo Hecha/Cerrada y aun no se pasaron completan su
    /// intervencion (o la crean, en los preventivos) con lo ENVIADO en los formularios de la tarea (trabajo,
    /// horas, costo, tecnico; ver <see cref="MttoCampos.Cierre"/>) y dejan el equipo en el estado final. Una sola
    /// vez por actividad. Con <paramref name="equipoId"/> solo las de ese equipo. Devuelve cuantas aplico.
    /// </summary>
    Task<int> SincronizarCierresAsync(Guid? equipoId = null, CancellationToken ct = default);

    // ---- G3: custodia ----
    /// <summary>Donde esta el equipo, su bitacora de movimientos (los ultimos 100; con <paramref name="todos"/>, todos)
    /// y los formularios de las actas.</summary>
    Task<MttoCustodiaDto?> CustodiaAsync(Guid equipoId, bool todos = false, CancellationToken ct = default);
    /// <summary>Recibe el equipo en el taller: actividad de reparacion al coordinador + intervencion + En taller.
    /// Id = movimiento (para ligar el acta), Codigo = numero de la tarea (referencia del acta).</summary>
    Task<MttoResult> RecibirAsync(RecibirEquipoRequest req, CancellationToken ct = default);
    /// <summary>Liga el acta (respuesta ENVIADA de MTTO-REC / MTTO-ENT) a un movimiento sin acta.</summary>
    Task<MttoResult> RegistrarActaAsync(Guid movimientoId, Guid formResponseId, CancellationToken ct = default);
    /// <summary>Programa la recogida: tarea "Recoger equipo" (concepto de recogida) y el equipo queda Por recoger.</summary>
    Task<MttoResult> ProgramarRecogidaAsync(ProgramarRecogidaRequest req, CancellationToken ct = default);
    /// <summary>Entrega el equipo con su acta ya enviada (MTTO-ENT): vuelve a En sitio.</summary>
    Task<MttoResult> EntregarAsync(Guid equipoId, Guid formResponseId, CancellationToken ct = default);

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
    private readonly IWorkflowStartService? _start;
    private readonly IFormResponseService? _forms;

    public MantenimientoProgramacionService(
        IApplicationDbContext db, ITenantContext tenant, ITaskItemService tasks, TimeProvider clock,
        ILogger<MantenimientoProgramacionService> logger,
        IWorkflowStartService? start = null, IFormResponseService? forms = null)
    {
        _db = db;
        _tenant = tenant;
        _tasks = tasks;
        _clock = clock;
        _logger = logger;
        _start = start;
        _forms = forms;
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
        var aj = await _db.MttoAjustes.AsNoTracking()
            .Select(a => new { a.SubcategoriaId, a.RecogidaSubcategoriaId }).FirstOrDefaultAsync(ct);
        var concepto = aj?.SubcategoriaId is Guid id ? (await ConceptosInternoAsync(id, ct)).FirstOrDefault() : null;
        var recogida = aj?.RecogidaSubcategoriaId is Guid rid ? (await ConceptosInternoAsync(rid, ct)).FirstOrDefault() : null;
        return new MttoAjustesDto(concepto, recogida);
    }

    public Task<IReadOnlyList<MttoConceptoDto>> ConceptosAsync(CancellationToken ct = default) => ConceptosInternoAsync(null, ct);

    public async Task<IReadOnlyList<MttoCodigoFaltanteDto>> RevisarCodigosAsync(CancellationToken ct = default)
    {
        var subId = await _db.MttoAjustes.AsNoTracking().Select(a => a.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (subId is not Guid sid) { return Array.Empty<MttoCodigoFaltanteDto>(); }
        var concepto = await _db.ActividadSubcategorias.AsNoTracking().Where(s => s.Id == sid)
            .Select(s => new { s.WorkflowDefinitionId, s.FormDefinitionId }).FirstOrDefaultAsync(ct);
        if (concepto is null) { return Array.Empty<MttoCodigoFaltanteDto>(); }

        var formIds = new List<Guid>();
        if (concepto.WorkflowDefinitionId is Guid wf)
        {
            formIds.AddRange(await _db.WorkflowNodeForms.AsNoTracking().Where(nf => nf.Node!.DefinitionId == wf)
                .Select(nf => nf.DefinitionId).Distinct().ToListAsync(ct));
        }
        if (concepto.FormDefinitionId is Guid cf) { formIds.Add(cf); }
        var actas = await FormulariosActaAsync(ct);
        var ids = formIds.Concat(new[] { actas.Recepcion, actas.Entrega }.OfType<Guid>()).Distinct().ToList();
        var codigos = (await _db.FormQuestions.AsNoTracking().Where(q => ids.Contains(q.DefinitionId))
                .Select(q => new { q.DefinitionId, q.FieldCode }).ToListAsync(ct))
            .Where(q => !string.IsNullOrWhiteSpace(q.FieldCode))
            .ToList();
        bool En(IEnumerable<Guid> forms, string code)
        {
            var set = forms.ToHashSet();
            return codigos.Any(q => set.Contains(q.DefinitionId) && string.Equals(q.FieldCode, code, StringComparison.OrdinalIgnoreCase));
        }

        var faltan = new List<MttoCodigoFaltanteDto>();
        const string flujo = "formularios del flujo del concepto";
        void Cierre(string code, string dato) { if (!En(formIds, code)) { faltan.Add(new(code, dato, flujo)); } }
        Cierre(MttoCampos.Cierre.Trabajo, "Trabajo realizado (historial)");
        Cierre(MttoCampos.Cierre.Horas, "Horas t\u00e9cnicas (historial)");
        Cierre(MttoCampos.Cierre.Costo, "Costo de la intervenci\u00f3n (historial)");
        Cierre(MttoCampos.Cierre.Tecnico, "T\u00e9cnico de la intervenci\u00f3n");
        Cierre(MttoCampos.Cierre.EstadoFinal, "Estado del equipo al cerrar");

        void Acta(Guid? form, string formCode, string code, string dato)
        {
            if (form is Guid f && !En(new[] { f }, code)) { faltan.Add(new(code, dato, "formulario " + formCode)); }
        }
        if (actas.Recepcion is null) { faltan.Add(new(MttoCampos.Actas.FormRecepcion, "Acta de recepci\u00f3n (recibir y recoger equipos)", "formularios del tenant")); }
        if (actas.Entrega is null) { faltan.Add(new(MttoCampos.Actas.FormEntrega, "Acta de entrega del equipo", "formularios del tenant")); }
        Acta(actas.Recepcion, MttoCampos.Actas.FormRecepcion, MttoCampos.Actas.QuienEntrega, "Qui\u00e9n entrega el equipo (custodia)");
        Acta(actas.Recepcion, MttoCampos.Actas.FormRecepcion, MttoCampos.Actas.EstadoFisico, "Estado f\u00edsico al recibir (custodia)");
        Acta(actas.Recepcion, MttoCampos.Actas.FormRecepcion, MttoCampos.Actas.Accesorios, "Accesorios recibidos (custodia)");
        Acta(actas.Entrega, MttoCampos.Actas.FormEntrega, MttoCampos.Actas.QuienRecibe, "Qui\u00e9n recibe el equipo (custodia)");
        Acta(actas.Entrega, MttoCampos.Actas.FormEntrega, MttoCampos.Actas.ObservacionEntrega, "Observaciones de la entrega (custodia)");
        Acta(actas.Entrega, MttoCampos.Actas.FormEntrega, MttoCampos.Cierre.ResultadoEntrega, "Resultado de la entrega (reparado / dado de baja)");
        return faltan;
    }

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

    public Task<MttoResult> GuardarAjustesAsync(Guid? subcategoriaId, CancellationToken ct = default)
        => GuardarConceptoAsync(subcategoriaId, recogida: false, ct);

    public Task<MttoResult> GuardarRecogidaAsync(Guid? subcategoriaId, CancellationToken ct = default)
        => GuardarConceptoAsync(subcategoriaId, recogida: true, ct);

    private async Task<MttoResult> GuardarConceptoAsync(Guid? subcategoriaId, bool recogida, CancellationToken ct)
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
        if (recogida) { ajustes.RecogidaSubcategoriaId = subcategoriaId; }
        else { ajustes.SubcategoriaId = subcategoriaId; }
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

    public async Task<IReadOnlyList<MttoPlanItemDto>> PlaneadorAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId || hasta < desde) { return Array.Empty<MttoPlanItemDto>(); }
        if (hasta.DayNumber - desde.DayNumber > 400) { hasta = desde.AddDays(400); }
        var hoy = await HoyAsync(tenantId, ct);

        var progs = await _db.MttoProgramaciones.AsNoTracking()
            .Where(p => p.Activa && p.ProximaFecha <= hasta
                && _db.MttoEquipos.Any(e => e.Id == p.EquipoId && e.Estado != MttoEquipoEstado.FueraDeServicio))
            .ToListAsync(ct);
        var acts = await _db.MttoActividades.AsNoTracking()
            .Where(a => a.Fecha >= desde && a.Fecha <= hasta && a.TaskItemId != null && _db.MttoEquipos.Any(e => e.Id == a.EquipoId))
            .ToListAsync(ct);
        var eqIds = progs.Select(p => p.EquipoId).Concat(acts.Select(a => a.EquipoId)).Distinct().ToList();
        if (eqIds.Count == 0) { return Array.Empty<MttoPlanItemDto>(); }
        var equipos = await _db.MttoEquipos.AsNoTracking().Where(e => eqIds.Contains(e.Id))
            .Select(e => new { e.Id, e.Codigo, e.Nombre, e.ClienteId }).ToDictionaryAsync(e => e.Id, ct);
        var clienteIds = equipos.Values.Where(e => e.ClienteId != null).Select(e => e.ClienteId!.Value).Distinct().ToList();
        var clientes = await _db.Terceros.AsNoTracking().Where(t => clienteIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var empresa = await NombreEmpresaAsync(ct);
        string Cliente(Guid eq) => equipos[eq].ClienteId is Guid c ? clientes.GetValueOrDefault(c) ?? "\u2014" : empresa;

        var items = new List<MttoPlanItemDto>();
        foreach (var p in progs)
        {
            var e = equipos[p.EquipoId];
            var fecha = p.ProximaFecha;
            for (var n = 0; n < 500 && fecha <= hasta; n++)
            {
                if (fecha >= desde)
                {
                    items.Add(new MttoPlanItemDto(fecha, e.Id, e.Codigo, e.Nombre, Cliente(e.Id), p.Nombre, p.Tipo,
                        fecha < hoy ? MttoPlanEstado.Vencido : MttoPlanEstado.Programado, p.Id, null, null));
                }
                if (p.Cada is not int cada || cada <= 0) { break; }
                fecha = Avanzar(fecha, cada, p.Unidad);
            }
        }
        foreach (var a in acts)
        {
            var e = equipos[a.EquipoId];
            items.Add(new MttoPlanItemDto(a.Fecha, e.Id, e.Codigo, e.Nombre, Cliente(e.Id), a.Titulo, a.Tipo,
                a.CerradaEn is null ? MttoPlanEstado.EnCurso : MttoPlanEstado.Cerrado, a.ProgramacionId, a.TaskNumber, a.TaskItemId));
        }
        return items.OrderBy(i => i.Fecha).ThenBy(i => i.EquipoCodigo).ToList();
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
        // Paso vigente del flujo de cada tarea y su encargado (el coordinador o el tecnico que la tiene).
        var pasos = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.TaskItemId != null && taskIds.Contains(i.TaskItemId.Value))
            .Join(_db.WorkflowStepHistories.AsNoTracking().Where(st => st.IsCurrent && st.Status == WorkflowStepStatus.Pending),
                i => i.Id, st => st.InstanceId,
                (i, st) => new { TaskId = i.TaskItemId!.Value, st.NodeId, st.AssignedToTenantUserId, st.CreatedAt })
            .Join(_db.WorkflowNodes.AsNoTracking(), x => x.NodeId, n => n.Id,
                (x, n) => new { x.TaskId, n.Name, x.AssignedToTenantUserId, x.CreatedAt })
            .ToListAsync(ct);
        var pasoPorTarea = pasos.GroupBy(x => x.TaskId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());
        var progIds = acts.Where(a => a.ProgramacionId != null).Select(a => a.ProgramacionId!.Value).Distinct().ToList();
        var progs = await _db.MttoProgramaciones.AsNoTracking().IgnoreQueryFilters()
            .Where(p => progIds.Contains(p.Id) && p.TenantId == _tenant.TenantId)
            .ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);
        var usuarios = await UsuariosAsync(ct);

        return acts.Select(a =>
        {
            var t = tareas.GetValueOrDefault(a.TaskItemId!.Value);
            var paso = pasoPorTarea.GetValueOrDefault(a.TaskItemId!.Value);
            return new MttoActividadDto(
                a.Id, a.Fecha, a.Tipo, a.Origen, a.Titulo, a.TaskItemId, t?.Number ?? a.TaskNumber,
                t is null ? null : EstadoTexto(t.Status),
                t?.Columna,
                t?.AssigneeTenantUserId is Guid u ? usuarios.GetValueOrDefault(u) : null,
                a.ProgramacionId is Guid pid ? progs.GetValueOrDefault(pid) : null,
                paso?.Name,
                paso?.AssignedToTenantUserId is Guid pu ? usuarios.GetValueOrDefault(pu) : null,
                a.CerradaEn is not null);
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
            // Editar NO reactiva una programacion pausada. Excepcion: una "una vez" que ya genero su actividad y
            // recibe otra fecha se vuelve a programar (es la forma natural de repetirla).
            var activa = p.Activa;
            var reprograma = !p.Activa && req.Cada is null && req.ProximaFecha != p.ProximaFecha
                && await _db.MttoActividades.AnyAsync(a => a.ProgramacionId == p.Id && a.TaskItemId != null, ct);
            Aplicar(p, req, nombre);
            p.Activa = activa || reprograma;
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
            .Where(p => p.Activa && p.DisparoFecha <= hoy
                && _db.MttoEquipos.Any(e => e.Id == p.EquipoId && e.Estado != MttoEquipoEstado.FueraDeServicio))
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
        var esRecogida = act.Origen == MttoActividadOrigen.Recogida;
        var subId = await _db.MttoAjustes.AsNoTracking()
            .Select(a => esRecogida ? a.RecogidaSubcategoriaId : a.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (subId is not Guid subcategoriaId)
        {
            if (esRecogida)
            {
                return (false, "Falta configurar el concepto de recogida (Configuraci\u00f3n > Programaci\u00f3n): define el flujo de la tarea Recoger equipo.", null);
            }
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
        // El cliente del equipo queda como SOLICITANTE de la tarea (ademas del tercero): asi los formularios del
        // flujo se prellenan con {tareas.cliente}/{tareas.contacto}/{tareas.nit} y el Resumen muestra el contacto.
        var tercero = equipo.ClienteId is Guid cid
            ? await _db.Terceros.AsNoTracking().Where(t => t.Id == cid)
                .Select(t => new { t.Nombre, t.Email, t.Telefono, t.IdValor }).FirstOrDefaultAsync(ct)
            : null;
        var cliente = tercero?.Nombre;
        var tipoEquipo = await _db.MttoTiposEquipo.AsNoTracking().IgnoreQueryFilters()
            .Where(t => t.Id == equipo.TipoEquipoId).Select(t => t.Nombre).FirstOrDefaultAsync(ct);
        // Tecnico SUGERIDO: si el primer paso del flujo exige un cargo que el tecnico no ocupa (p.ej. "Asignar
        // tecnico" del coordinador), la actividad nace para ese cargo y el tecnico queda sugerido (descripcion +
        // campo del formulario del paso prellenado). Asi la programacion no falla y el coordinador solo confirma.
        Guid? sugerido = null;
        FirstStepDto? paso = null;
        if (tecnico is Guid tec && _start is not null)
        {
            paso = await _start.ResolveFirstStepAsync(subcategoriaId, ct);
            if (paso.Cargos.Count > 0 && !paso.CandidateUserIds.Contains(tec))
            {
                sugerido = tec;
                tecnico = null;
            }
        }
        if (sugerido is Guid sid)
        {
            var nombreSug = await _db.TenantUsers.AsNoTracking().Where(u => u.Id == sid)
                .Select(u => u.PlatformUser != null && u.PlatformUser.DisplayName != null && u.PlatformUser.DisplayName != ""
                    ? u.PlatformUser.DisplayName : u.Email)
                .FirstOrDefaultAsync(ct);
            var nota = "T\u00e9cnico sugerido: " + (nombreSug ?? "\u2014") + " (el coordinador lo confirma en el paso "
                + (paso?.NodeName ?? "de asignaci\u00f3n") + ").";
            detalle = string.IsNullOrWhiteSpace(detalle) ? nota : detalle.Trim() + "\n" + nota;
        }
        var titulo = Recortar((esRecogida ? "Recoger equipo" : TipoTexto(act.Tipo)) + " \u00b7 " + equipo.Codigo + " " + equipo.Nombre + " \u00b7 " + act.Titulo, 200);
        var request = new CreateTaskItemRequest(
            Title: titulo,
            ActivityTypeId: null,
            Description: Descripcion(act, equipo, prog, cliente, tipoEquipo, detalle),
            Priority: equipo.Criticidad == MttoCriticidad.Alta || act.Origen == MttoActividadOrigen.Falla ? TaskPriority.High : TaskPriority.Medium,
            AssigneeTenantUserId: tecnico,
            DueDate: Local(act.Fecha, new TimeOnly(23, 59), tz),
            StartDate: Local(act.Fecha, new TimeOnly(8, 0), tz),
            SubcategoriaId: subcategoriaId,
            TerceroId: equipo.ClienteId,
            RequesterName: Vacio(tercero?.Nombre),
            RequesterEmail: Vacio(tercero?.Email),
            RequesterPhone: Vacio(tercero?.Telefono),
            RequesterDocument: Vacio(tercero?.IdValor));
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
        if (sugerido is Guid s && paso?.NodeId is Guid nodo && !string.IsNullOrEmpty(act.TaskNumber))
        {
            await PrellenarSugeridoAsync(nodo, paso.WorkflowDefinitionId, act.TaskNumber, s, ct);
        }
        return (true, null, act.TaskNumber);
    }

    /// <summary>Deja el tecnico sugerido en el formulario del primer paso (el campo de usuario que el flujo usa
    /// para asignar: AssigneeFormFieldCode de algun nodo, o mt_tecnico del kit). Best-effort: si falla, la
    /// actividad ya existe y la descripcion conserva la sugerencia.</summary>
    private async Task PrellenarSugeridoAsync(Guid nodo, Guid? definicion, string numero, Guid tecnico, CancellationToken ct)
    {
        if (_forms is null) { return; }
        try
        {
            var codigos = await _db.WorkflowNodeForms.AsNoTracking().Where(f => f.NodeId == nodo)
                .OrderBy(f => f.SortOrder).Select(f => f.Definition!.Code).ToListAsync(ct);
            if (codigos.Count == 0) { return; }
            var campos = definicion is Guid def
                ? await _db.WorkflowNodes.AsNoTracking()
                    .Where(n => n.DefinitionId == def && n.AssigneeFormFieldCode != null && n.AssigneeFormFieldCode != "")
                    .Select(n => n.AssigneeFormFieldCode!).Distinct().ToListAsync(ct)
                : new List<string>();
            if (!campos.Contains("mt_tecnico")) { campos.Add("mt_tecnico"); }
            var valores = campos.ToDictionary(c => c, _ => (string?)tecnico.ToString());
            foreach (var codigo in codigos)
            {
                await _forms.PrefillDraftAsync(codigo, numero, valores, null, null, ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Mantenimientos: no se pudo prellenar el tecnico sugerido en la actividad {Numero}.", numero);
            _db.DescartarPendientes();
        }
    }

    private static string? Vacio(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static string Descripcion(MttoActividad act, MttoEquipo e, MttoProgramacion? prog, string? cliente, string? tipoEquipo, string? detalle)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(detalle)) { sb.AppendLine(detalle.Trim()).AppendLine(); }
        sb.AppendLine(act.Origen switch
        {
            MttoActividadOrigen.Recogida => "Recoger el equipo en la sede del cliente y llenar el acta de recepci\u00f3n. Motivo: " + act.Titulo,
            MttoActividadOrigen.Recepcion => "Equipo recibido en el taller: " + act.Titulo + " (" + TipoTexto(act.Tipo) + ")",
            _ => (prog is null ? "Mantenimiento: " : "Mantenimiento programado: ") + act.Titulo + " (" + TipoTexto(act.Tipo) + ")"
        });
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

    // ============================================== Cierre -> hoja de vida ==============================================

    public async Task<int> SincronizarCierresAsync(Guid? equipoId = null, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return 0; }
        var q = from a in _db.MttoActividades
                where a.TaskItemId != null && a.CerradaEn == null
                join t in _db.TaskItems on a.TaskItemId equals (Guid?)t.Id
                where t.Status == TaskItemStatus.Done || t.Status == TaskItemStatus.Closed
                select new { Act = a, TaskId = t.Id, t.Number, t.AssigneeTenantUserId };
        if (equipoId is Guid eid) { q = q.Where(x => x.Act.EquipoId == eid); }
        var pendientes = await q.Take(MaxPorPasada).ToListAsync(ct);
        if (pendientes.Count == 0) { return 0; }

        var hoy = await HoyAsync(tenantId, ct);
        var usuarios = await UsuariosAsync(ct);
        var (formRec, formEnt) = await FormulariosActaAsync(ct);
        var aplicadas = 0;
        foreach (var p in pendientes)
        {
            MttoEquipo? recogido = null;
            try
            {
                var envios = await EnviosDeTareaAsync(p.TaskId, p.Number, ct);
                var datos = Fusionar(envios);
                await using var tx = await _db.BeginTransactionAsync(ct);
                var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == p.Act.EquipoId, ct);
                if (equipo is not null && p.Act.Origen == MttoActividadOrigen.Recogida)
                {
                    // Recogida: no es una intervencion. Con acta de recepcion el equipo llega al taller (y abajo nace
                    // la actividad de reparacion); sin acta la recogida se dio por cancelada y vuelve a En sitio.
                    if (equipo.Custodia == MttoCustodia.PorRecoger)
                    {
                        var acta = Acta(envios, formRec);
                        if (acta is not null)
                        {
                            var (persona, obs) = DatosActa(acta.Data, entrega: false);
                            Mover(equipo, MttoMovimientoTipo.Recogida, MttoCustodia.EnTaller, p.Number, acta.Id, persona, obs, PorFlujo);
                            recogido = equipo;
                        }
                        else
                        {
                            Mover(equipo, MttoMovimientoTipo.RecogidaCancelada, MttoCustodia.EnSitio, p.Number, null, null,
                                "La tarea de recogida termin\u00f3 sin acta de recepci\u00f3n.", PorFlujo);
                        }
                    }
                }
                else if (equipo is not null)
                {
                    var numero = p.Act.TaskNumber ?? p.Number;
                    var iv = numero is null ? null : await _db.MttoIntervenciones
                        .FirstOrDefaultAsync(i => i.EquipoId == equipo.Id && i.TaskNumber == numero, ct);
                    if (iv is null)
                    {
                        // Preventivos / actividades sin registro previo: la intervencion nace con el cierre.
                        iv = new MttoIntervencion
                        {
                            TenantId = tenantId,
                            EquipoId = equipo.Id,
                            Fecha = hoy,
                            Tipo = p.Act.Tipo,
                            Titulo = Recortar(p.Act.Titulo, 200),
                            TaskNumber = numero
                        };
                        _db.MttoIntervenciones.Add(iv);
                    }
                    if (datos.TryGetValue(MttoCampos.Cierre.Trabajo, out var trabajo))
                    {
                        iv.Descripcion = Unir(iv.Descripcion, "Trabajo realizado: " + trabajo);
                    }
                    if (Numero(datos, MttoCampos.Cierre.Horas) is decimal horas) { iv.Horas = horas; }
                    if (Numero(datos, MttoCampos.Cierre.Costo) is decimal costo) { iv.Costo = costo; }
                    Guid? tecnico = datos.TryGetValue(MttoCampos.Cierre.Tecnico, out var tv)
                        && Guid.TryParse(tv, out var tg) && usuarios.ContainsKey(tg)
                        ? tg
                        : iv.TecnicoTenantUserId ?? p.AssigneeTenantUserId;
                    if (tecnico is Guid tu && usuarios.TryGetValue(tu, out var tn))
                    {
                        iv.TecnicoTenantUserId = tu;
                        iv.TecnicoNombre = Recortar(tn, 150);
                    }
                    if (EstadoDeCierre(datos.GetValueOrDefault(MttoCampos.Cierre.EstadoFinal),
                            datos.GetValueOrDefault(MttoCampos.Cierre.ResultadoEntrega)) is MttoEquipoEstado estado)
                    {
                        equipo.Estado = estado;
                    }
                    // Custodia (G3): si el flujo trae el acta de entrega, el equipo sale del taller; si no, queda listo
                    // para entregar (la entrega se hace luego desde la hoja de vida).
                    if (equipo.Custodia is MttoCustodia.EnTaller or MttoCustodia.ListoParaEntregar)
                    {
                        var entrega = Acta(envios, formEnt);
                        if (entrega is not null)
                        {
                            var (persona, obs) = DatosActa(entrega.Data, entrega: true);
                            Mover(equipo, MttoMovimientoTipo.Entrega, MttoCustodia.EnSitio, p.Number, entrega.Id, persona, obs, PorFlujo);
                        }
                        else if (equipo.Custodia == MttoCustodia.EnTaller)
                        {
                            Mover(equipo, MttoMovimientoTipo.ListoParaEntregar, MttoCustodia.ListoParaEntregar, p.Number, null, null, null, PorFlujo);
                        }
                    }
                }
                p.Act.CerradaEn = _clock.GetUtcNow();
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                aplicadas++;
            }
            catch (DbUpdateException ex)
            {
                // Choque de concurrencia (alguien editaba el equipo): se descarta y lo retoma la siguiente pasada.
                _logger.LogWarning(ex, "Mantenimientos: no se pudo pasar el cierre de la actividad {ActividadId}; se reintenta.", p.Act.Id);
                _db.DescartarPendientes();
                recogido = null;
            }

            if (recogido is not null)
            {
                // Fuera de la transaccion: crear la tarea abre la suya. Si falla, el equipo ya esta En taller y la
                // bitacora lo dice; la reparacion se crea a mano con "Reportar falla".
                var r = await CrearReparacionAsync(recogido, p.Act.Tipo, p.Act.Titulo,
                    "Equipo recogido con la tarea " + p.Number + ".", ct);
                if (!r.Ok)
                {
                    _logger.LogWarning("Mantenimientos: el equipo {EquipoId} llego al taller pero no se creo su reparacion: {Error}", recogido.Id, r.Error);
                }
            }
        }
        return aplicadas;
    }

    /// <summary>Respuestas ENVIADAS de los formularios de la tarea: las del flujo y las ancladas por numero.</summary>
    private async Task<List<EnvioCierre>> EnviosDeTareaAsync(Guid taskId, string? number, CancellationToken ct)
    {
        var instancias = _db.WorkflowInstances.AsNoTracking().Where(i => i.TaskItemId == taskId).Select(i => i.Id);
        var envios = await _db.FormFlowLinks.AsNoTracking()
            .Where(l => instancias.Contains(l.WorkflowInstanceId) && l.Status == FormFlowLinkStatus.Completed)
            .Join(_db.FormResponses.AsNoTracking(), l => l.FormResponseId, r => r.Id, (l, r) => r)
            .Where(r => r.Status == FormResponseStatus.Submitted)
            .Select(r => new EnvioCierre(r.Id, r.DefinitionId, r.Data, r.SubmittedAt))
            .ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(number))
        {
            envios.AddRange(await _db.FormResponses.AsNoTracking()
                .Where(r => r.Reference == number && r.Status == FormResponseStatus.Submitted)
                .Select(r => new EnvioCierre(r.Id, r.DefinitionId, r.Data, r.SubmittedAt))
                .ToListAsync(ct));
        }
        return envios.DistinctBy(x => x.Id).OrderByDescending(x => x.At).ToList();
    }

    /// <summary>Valores de los envios (el mas reciente primero): por codigo gana el primer valor no vacio.</summary>
    private static Dictionary<string, string> Fusionar(IEnumerable<EnvioCierre> envios)
    {
        var res = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in envios)
        {
            foreach (var (k, v) in FormResponseService.ParseDocument(e.Data))
            {
                if (!string.IsNullOrWhiteSpace(v.Value) && !res.ContainsKey(k)) { res[k] = v.Value!.Trim(); }
            }
        }
        return res;
    }

    private static EnvioCierre? Acta(IEnumerable<EnvioCierre> envios, Guid? formId)
        => formId is Guid f ? envios.FirstOrDefault(e => e.DefinitionId == f) : null;

    private sealed record EnvioCierre(Guid Id, Guid DefinitionId, string Data, DateTimeOffset? At);

    // ============================================== G3: custodia ==============================================

    public async Task<MttoCustodiaDto?> CustodiaAsync(Guid equipoId, bool todos = false, CancellationToken ct = default)
    {
        var e = await _db.MttoEquipos.AsNoTracking().Where(x => x.Id == equipoId)
            .Select(x => new { x.Custodia, x.CustodiaDesde, x.Codigo }).FirstOrDefaultAsync(ct);
        if (e is null) { return null; }
        var qMovs = _db.MttoMovimientos.AsNoTracking().Where(m => m.EquipoId == equipoId);
        var totalMovs = await qMovs.CountAsync(ct);
        var movs = await (todos ? qMovs.OrderByDescending(m => m.Fecha) : qMovs.OrderByDescending(m => m.Fecha).Take(100)).ToListAsync(ct);
        var acts = await _db.MttoActividades.AsNoTracking().Where(a => a.EquipoId == equipoId && a.TaskNumber != null)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new { a.TaskNumber, a.TaskItemId, a.Origen, a.CerradaEn })
            .ToListAsync(ct);
        var numeros = movs.Select(m => m.TaskNumber).Where(n => n != null).Distinct().ToList();
        var tareas = numeros.Count == 0
            ? new Dictionary<string, Guid>()
            : await _db.TaskItems.AsNoTracking().Where(t => numeros.Contains(t.Number))
                .Select(t => new { t.Number, t.Id }).ToDictionaryAsync(t => t.Number!, t => t.Id, ct);
        var recogida = e.Custodia == MttoCustodia.PorRecoger
            ? acts.FirstOrDefault(a => a.Origen == MttoActividadOrigen.Recogida && a.CerradaEn == null)
            : null;
        var referencia = acts.FirstOrDefault(a => a.Origen != MttoActividadOrigen.Recogida)?.TaskNumber ?? e.Codigo;
        var (formRec, formEnt) = await FormulariosActaAsync(ct);
        var recogidaConfig = await _db.MttoAjustes.AsNoTracking().AnyAsync(a => a.RecogidaSubcategoriaId != null, ct);
        return new MttoCustodiaDto(
            e.Custodia,
            e.CustodiaDesde,
            movs.Select(m => new MttoMovimientoDto(m.Id, m.Fecha, m.Tipo, m.Desde, m.Hacia, m.Persona, m.Observacion, m.TaskNumber,
                m.TaskNumber is string n && tareas.TryGetValue(n, out var tid) ? tid : null, m.FormResponseId, m.RegistradoPor)).ToList(),
            referencia,
            formRec,
            formEnt,
            recogida?.TaskNumber,
            recogida?.TaskItemId,
            recogidaConfig,
            totalMovs);
    }

    public async Task<MttoResult> RecibirAsync(RecibirEquipoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return MttoResult.Mal("No hay tenant activo."); }
        var motivo = (req.Motivo ?? string.Empty).Trim();
        if (motivo.Length == 0) { return MttoResult.Mal("Escribe el motivo: qu\u00e9 falla o qu\u00e9 trabajo pide el cliente."); }
        var equipo = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == req.EquipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        if (equipo.Custodia is MttoCustodia.EnTaller or MttoCustodia.ListoParaEntregar)
        {
            return MttoResult.Mal("El equipo ya est\u00e1 en el taller.");
        }

        var rep = await CrearReparacionAsync(equipo, req.Tipo, motivo, req.Detalle, ct);
        if (!rep.Ok) { return rep; }

        var actor = await ActorAsync(ct);
        await using var tx = await _db.BeginTransactionAsync(ct);
        var tracked = await _db.MttoEquipos.FirstAsync(e => e.Id == equipo.Id, ct);
        var mov = Mover(tracked, MttoMovimientoTipo.Recepcion, MttoCustodia.EnTaller, rep.Codigo, null, null, null, actor);
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.DescartarPendientes();
            return MttoResult.Mal("Se cre\u00f3 la actividad " + rep.Codigo + " pero otro usuario modific\u00f3 el equipo; vuelve a intentar recibirlo.");
        }
        return MttoResult.Bien(mov.Id, rep.Codigo);
    }

    public async Task<MttoResult> RegistrarActaAsync(Guid movimientoId, Guid formResponseId, CancellationToken ct = default)
    {
        var mov = await _db.MttoMovimientos.FirstOrDefaultAsync(m => m.Id == movimientoId, ct);
        if (mov is null) { return MttoResult.Mal("Movimiento no encontrado."); }
        var (formRec, formEnt) = await FormulariosActaAsync(ct);
        var esperado = mov.Tipo == MttoMovimientoTipo.Entrega ? formEnt : formRec;
        var r = await _db.FormResponses.AsNoTracking()
            .Where(x => x.Id == formResponseId && x.Status == FormResponseStatus.Submitted)
            .Select(x => new { x.DefinitionId, x.Data }).FirstOrDefaultAsync(ct);
        if (r is null || esperado is null || r.DefinitionId != esperado)
        {
            return MttoResult.Mal("El acta no est\u00e1 enviada o no es del formulario esperado.");
        }
        var (persona, obs) = DatosActa(r.Data, mov.Tipo == MttoMovimientoTipo.Entrega);
        mov.FormResponseId = formResponseId;
        mov.Persona = persona ?? mov.Persona;
        mov.Observacion = obs ?? mov.Observacion;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(mov.Id);
    }

    public async Task<MttoResult> ProgramarRecogidaAsync(ProgramarRecogidaRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var motivo = (req.Motivo ?? string.Empty).Trim();
        if (motivo.Length == 0) { return MttoResult.Mal("Escribe el motivo de la recogida."); }
        var equipo = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == req.EquipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        if (equipo.Custodia != MttoCustodia.EnSitio)
        {
            return MttoResult.Mal(equipo.Custodia == MttoCustodia.PorRecoger
                ? "El equipo ya tiene una recogida programada."
                : "El equipo ya est\u00e1 en el taller.");
        }
        if (req.TecnicoId is Guid tid && !await _db.TenantUsers.AnyAsync(u => u.Id == tid, ct))
        {
            return MttoResult.Mal("El responsable de la recogida no existe.");
        }

        var act = new MttoActividad
        {
            TenantId = tenantId,
            EquipoId = equipo.Id,
            Fecha = req.Fecha,
            Tipo = req.Tipo,
            Origen = MttoActividadOrigen.Recogida,
            Titulo = Recortar(motivo, 250)
        };
        var (ok, error, numero) = await CrearTareaAsync(act, equipo, null, req.Detalle, req.TecnicoId, ct);
        if (!ok) { return MttoResult.Mal(error!); }

        var actor = await ActorAsync(ct);
        await using var tx = await _db.BeginTransactionAsync(ct);
        var tracked = await _db.MttoEquipos.FirstAsync(e => e.Id == equipo.Id, ct);
        var mov = Mover(tracked, MttoMovimientoTipo.RecogidaProgramada, MttoCustodia.PorRecoger, numero, null, null,
            "Recogida para el " + req.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ": " + motivo, actor);
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.DescartarPendientes();
            return MttoResult.Mal("Se cre\u00f3 la tarea " + numero + " pero otro usuario modific\u00f3 el equipo; vuelve a intentarlo.");
        }
        return MttoResult.Bien(mov.Id, numero);
    }

    public async Task<MttoResult> EntregarAsync(Guid equipoId, Guid formResponseId, CancellationToken ct = default)
    {
        var (_, formEnt) = await FormulariosActaAsync(ct);
        if (formEnt is null) { return MttoResult.Mal("Falta el formulario de entrega (" + MttoCampos.Actas.FormEntrega + ")."); }
        var r = await _db.FormResponses.AsNoTracking()
            .Where(x => x.Id == formResponseId && x.Status == FormResponseStatus.Submitted && x.DefinitionId == formEnt)
            .Select(x => new { x.Data, x.Reference }).FirstOrDefaultAsync(ct);
        if (r is null) { return MttoResult.Mal("El acta de entrega no est\u00e1 enviada."); }
        var actor = await ActorAsync(ct);
        await using var tx = await _db.BeginTransactionAsync(ct);
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        if (equipo.Custodia is not (MttoCustodia.EnTaller or MttoCustodia.ListoParaEntregar))
        {
            return MttoResult.Mal("El equipo no est\u00e1 en el taller.");
        }
        var (persona, obs) = DatosActa(r.Data, entrega: true);
        var mov = Mover(equipo, MttoMovimientoTipo.Entrega, MttoCustodia.EnSitio, r.Reference, formResponseId, persona, obs, actor);
        var datos = FormResponseService.ParseDocument(r.Data);
        if (EstadoDeCierre(null, datos.GetValueOrDefault(MttoCampos.Cierre.ResultadoEntrega)?.Value) is MttoEquipoEstado estado)
        {
            equipo.Estado = estado;
        }
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.DescartarPendientes();
            return MttoResult.Mal("Otro usuario modific\u00f3 el equipo; vuelve a intentar la entrega.");
        }
        return MttoResult.Bien(mov.Id);
    }

    /// <summary>Actividad de reparacion (concepto de mantenimientos -> flujo del coordinador) con su intervencion
    /// ligada por numero, para que el cierre (G2) la complete.</summary>
    private async Task<MttoResult> CrearReparacionAsync(MttoEquipo equipo, MttoIntervencionTipo tipo, string titulo, string? detalle, CancellationToken ct)
    {
        var hoy = await HoyAsync(equipo.TenantId, ct);
        var act = new MttoActividad
        {
            TenantId = equipo.TenantId,
            EquipoId = equipo.Id,
            Fecha = hoy,
            Tipo = tipo,
            Origen = MttoActividadOrigen.Recepcion,
            Titulo = Recortar(titulo, 250)
        };
        var (ok, error, numero) = await CrearTareaAsync(act, equipo, null, detalle, null, ct);
        if (!ok) { return MttoResult.Mal(error!); }
        _db.MttoIntervenciones.Add(new MttoIntervencion
        {
            TenantId = equipo.TenantId,
            EquipoId = equipo.Id,
            Fecha = hoy,
            Tipo = tipo,
            Titulo = Recortar(titulo, 200),
            Descripcion = string.IsNullOrWhiteSpace(detalle) ? "Recibido en el taller." : Recortar("Recibido en el taller. " + detalle.Trim(), 2000),
            TaskNumber = numero
        });
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(act.Id, numero);
    }

    private const string PorFlujo = "Flujo de la tarea";

    /// <summary>Nombre de quien opera: el contexto trae el usuario de plataforma (claim) o, en pruebas, el del tenant.</summary>
    private async Task<string> ActorAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid u) { return "Sistema"; }
        var nombre = await _db.TenantUsers.AsNoTracking()
            .Where(x => x.PlatformUserId == u || x.Id == u)
            .Select(x => x.PlatformUser != null && x.PlatformUser.DisplayName != null && x.PlatformUser.DisplayName != ""
                ? x.PlatformUser.DisplayName : x.Email)
            .FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(nombre) ? "Sistema" : nombre;
    }

    /// <summary>Cambia la custodia y deja el movimiento (lo guarda quien llama, dentro de su transaccion).</summary>
    private MttoMovimiento Mover(MttoEquipo e, MttoMovimientoTipo tipo, MttoCustodia hacia, string? taskNumber, Guid? actaId,
        string? persona, string? observacion, string registradoPor)
    {
        var ahora = _clock.GetUtcNow();
        var mov = new MttoMovimiento
        {
            TenantId = e.TenantId,
            EquipoId = e.Id,
            Fecha = ahora,
            Tipo = tipo,
            Desde = e.Custodia,
            Hacia = hacia,
            Persona = persona is null ? null : Recortar(persona, 150),
            Observacion = observacion is null ? null : Recortar(observacion, 1000),
            TaskNumber = taskNumber,
            FormResponseId = actaId,
            RegistradoPor = Recortar(registradoPor, 150)
        };
        _db.MttoMovimientos.Add(mov);
        e.Custodia = hacia;
        e.CustodiaDesde = ahora;
        return mov;
    }

    /// <summary>Quien entrega / recibe y la observacion, leidos del acta por codigo de campo.</summary>
    private static (string? Persona, string? Observacion) DatosActa(string data, bool entrega)
    {
        var d = FormResponseService.ParseDocument(data);
        string? V(string k) => d.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v.Value) ? v.Value!.Trim() : null;
        if (entrega) { return (V(MttoCampos.Actas.QuienRecibe), V(MttoCampos.Actas.ObservacionEntrega)); }
        var estado = V(MttoCampos.Actas.EstadoFisico) is string ef ? "Estado: " + Etiqueta(ef) : null;
        var accesorios = V(MttoCampos.Actas.Accesorios) is string ac ? "Accesorios: " + ac : null;
        var obs = string.Join(" \u00b7 ", new[] { estado, accesorios }.Where(x => x is not null));
        return (V(MttoCampos.Actas.QuienEntrega), obs.Length == 0 ? null : obs);
    }

    /// <summary>Etiqueta legible de una opcion guardada por id ("con_golpes" -> "Con golpes"); el texto libre queda igual.</summary>
    public static string Etiqueta(string valor)
    {
        var v = valor.Trim();
        if (v.Length == 0 || v.Contains(' ', StringComparison.Ordinal) || v.Any(char.IsUpper)) { return v; }
        v = v.Replace('_', ' ').Replace(" (", "(", StringComparison.Ordinal).Replace("(", " (", StringComparison.Ordinal);
        return char.ToUpperInvariant(v[0]) + v[1..];
    }

    /// <summary>Formularios de las actas por codigo (activos).</summary>
    private async Task<(Guid? Recepcion, Guid? Entrega)> FormulariosActaAsync(CancellationToken ct)
    {
        var forms = await _db.FormDefinitions.AsNoTracking()
            .Where(f => (f.Code == MttoCampos.Actas.FormRecepcion || f.Code == MttoCampos.Actas.FormEntrega) && f.Status == FormStatus.Active)
            .Select(f => new { f.Id, f.Code }).ToListAsync(ct);
        return (forms.FirstOrDefault(f => f.Code == MttoCampos.Actas.FormRecepcion)?.Id,
                forms.FirstOrDefault(f => f.Code == MttoCampos.Actas.FormEntrega)?.Id);
    }

    /// <summary>Estado del equipo segun el cierre: el acta "Dado de baja" manda; si no, el estado final del
    /// informe (acepta el id o la etiqueta de la opcion, con o sin tildes). Null = no cambia.</summary>
    public static MttoEquipoEstado? EstadoDeCierre(string? estadoFinal, string? resultadoEntrega)
    {
        if (Normal(resultadoEntrega).Contains("baja", StringComparison.Ordinal)) { return MttoEquipoEstado.FueraDeServicio; }
        return Normal(estadoFinal) switch
        {
            "operativo" => MttoEquipoEstado.Operativo,
            "enobservacion" => MttoEquipoEstado.EnObservacion,
            "enmantenimiento" => MttoEquipoEstado.EnMantenimiento,
            "fueradeservicio" => MttoEquipoEstado.FueraDeServicio,
            _ => null
        };
    }

    private static string Normal(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) { return string.Empty; }
        var sb = new StringBuilder();
        foreach (var ch in v.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) { continue; }
            if (char.IsLetterOrDigit(ch)) { sb.Append(char.ToLowerInvariant(ch)); }
        }
        return sb.ToString();
    }

    private static decimal? Numero(IReadOnlyDictionary<string, string> datos, string codigo)
        => datos.TryGetValue(codigo, out var v)
            && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d >= 0
            ? d : null;

    private static string Unir(string? actual, string nuevo)
    {
        var texto = string.IsNullOrWhiteSpace(actual) ? nuevo
            : actual.Contains(nuevo, StringComparison.Ordinal) ? actual
            : actual.TrimEnd() + "\n\n" + nuevo;
        return Recortar(texto, 2000);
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

    /// <summary>Tenants con actividades cuya tarea ya termino y aun no paso a la hoja de vida.</summary>
    Task<IReadOnlyList<Guid>> TenantsConCierresPendientesAsync(CancellationToken ct = default);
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

    public async Task<IReadOnlyList<Guid>> TenantsConCierresPendientesAsync(CancellationToken ct = default)
        => await (from a in _db.MttoActividades.IgnoreQueryFilters()
                  where a.TaskItemId != null && a.CerradaEn == null
                  join t in _db.TaskItems.IgnoreQueryFilters() on a.TaskItemId equals (Guid?)t.Id
                  where t.TenantId == a.TenantId && (t.Status == TaskItemStatus.Done || t.Status == TaskItemStatus.Closed)
                  select a.TenantId)
            .Distinct()
            .ToListAsync(ct);
}
