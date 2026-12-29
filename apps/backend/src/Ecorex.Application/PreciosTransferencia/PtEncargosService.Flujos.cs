using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

// Activacion, fecha limite de insumos, programaciones y copia a otro ano (ADR-0268).
public sealed partial class PtEncargosService
{
    // ============================================== Lectura ==============================================

    public async Task<IReadOnlyList<PtProgramaRowDto>> ProgramadorAsync(CancellationToken ct = default)
    {
        var personas = (await parametros.MiembrosAsync(ct)).ToDictionary(m => m.TenantUserId, m => m.Nombre);
        var filas = await (from p in db.PtEncargoProgramaciones.AsNoTracking()
                           join o in db.PtEncargoObligaciones.AsNoTracking() on new { p.EncargoId, p.Obligacion } equals new { o.EncargoId, o.Obligacion }
                           where o.Exigida || o.Contratada
                           select new { P = p, o.Vence, p.Encargo!.Codigo, p.Encargo.Estado, p.Encargo.Version, Cliente = p.Encargo.Cliente!.Tercero!.Nombre, p.Encargo.Cliente.Nit }).ToListAsync(ct);
        var cerradas = await CerradasAsync(filas.Select(f => f.P.TaskItemId), ct);
        return filas.Select(f => new PtProgramaRowDto(f.P.EncargoId, f.Version, f.Codigo, f.Cliente, f.Nit, f.Estado,
                ToDto(f.P, f.Vence, f.Estado, f.P.ResponsableId is Guid g ? personas.GetValueOrDefault(g, "Usuario inactivo") : null, cerradas, []), f.Vence))
            .OrderBy(f => f.Programacion.Dispara ?? DateOnly.MaxValue).ThenBy(f => f.Codigo, StringComparer.Ordinal).ToList();
    }

    private async Task<HashSet<Guid>> CerradasAsync(IEnumerable<Guid?> tareas, CancellationToken ct)
    {
        var ids = tareas.OfType<Guid>().ToList();
        return ids.Count == 0 ? [] : (await db.TaskItems.AsNoTracking().Where(t => ids.Contains(t.Id) && (t.Status == TaskItemStatus.Done || t.Status == TaskItemStatus.Closed)).Select(t => t.Id).ToListAsync(ct)).ToHashSet();
    }

    private static PtProgramacionDto ToDto(PtEncargoProgramacion p, DateOnly? vence, PtEncargoEstado encargo, string? responsable, HashSet<Guid> cerradas, IReadOnlyList<PtPasoDto> pasos)
    {
        var estado = p.TaskItemId is Guid t ? cerradas.Contains(t) ? PtProgramaEstado.Cumplida : PtProgramaEstado.Disparada
            : p.OmitidaEn is not null ? PtProgramaEstado.Omitida
            : encargo is PtEncargoEstado.Entregado or PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado ? PtProgramaEstado.Cumplida
            : p.PorRevisarEn is not null ? PtProgramaEstado.PorRevisar
            : p.Activa ? PtProgramaEstado.Programada : PtProgramaEstado.Pausada;
        return new PtProgramacionDto(p.Id, p.Obligacion, p.DiasAntes, p.ResponsableId, responsable, p.Activa, vence?.AddDays(-p.DiasAntes), estado,
            p.TaskItemId, p.TaskNumber, p.LeTocaba, p.MotivoOmision, pasos);
    }

    /// <summary>Pasos del flujo de cada tarea, con el que esta en curso. Salen de la version del flujo con que arranco la tarea.</summary>
    private async Task<ILookup<Guid, PtPasoDto>> PasosAsync(IEnumerable<PtEncargoProgramacion> progs, CancellationToken ct)
    {
        var ids = progs.Select(p => p.TaskItemId).OfType<Guid>().ToList();
        if (ids.Count == 0) { return Enumerable.Empty<PtPasoDto>().ToLookup(_ => Guid.Empty); }
        var corridas = await db.TaskItems.AsNoTracking().Where(t => ids.Contains(t.Id) && t.WorkflowInstanceId != null)
            .Join(db.WorkflowInstances.AsNoTracking(), t => t.WorkflowInstanceId, i => (Guid?)i.Id, (t, i) => new { TareaId = t.Id, InstanciaId = i.Id, i.DefinitionId, t.Status }).ToListAsync(ct);
        var defs = corridas.Select(c => c.DefinitionId).Distinct().ToList();
        var insts = corridas.Select(c => c.InstanciaId).ToList();
        var nodos = (await db.WorkflowNodes.AsNoTracking().Where(n => defs.Contains(n.DefinitionId) && n.RestartNodeId == null
                && (n.NodeType == WorkflowNodeType.Task || n.NodeType == WorkflowNodeType.ExclusiveGateway))
            .Select(n => new { n.Id, n.DefinitionId, n.Name, n.NodeType, n.StepNumber }).ToListAsync(ct)).ToLookup(n => n.DefinitionId);
        var vigentes = (await db.WorkflowStepHistories.AsNoTracking().Where(s => insts.Contains(s.InstanceId) && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
            .Select(s => new { s.InstanceId, s.NodeId }).ToListAsync(ct)).ToLookup(s => s.InstanceId, s => s.NodeId);
        return corridas.SelectMany(c =>
        {
            var cadena = nodos[c.DefinitionId].OrderBy(n => n.StepNumber).ToList();
            var actual = cadena.FindIndex(n => vigentes[c.InstanciaId].Contains(n.Id));
            return cadena.Select((n, i) => (c.TareaId, Paso: new PtPasoDto(n.Name ?? "Paso", n.NodeType == WorkflowNodeType.ExclusiveGateway, i == actual,
                actual >= 0 ? i < actual : c.Status == TaskItemStatus.Done)));
        }).ToLookup(x => x.TareaId, x => x.Paso);
    }

    public async Task<IReadOnlyList<PtPasoDto>> PasosAsync(Guid programacionId, CancellationToken ct = default)
    {
        if (await db.PtEncargoProgramaciones.AsNoTracking().FirstOrDefaultAsync(p => p.Id == programacionId, ct) is not { } p) { return []; }
        if (p.TaskItemId is Guid t) { return (await PasosAsync([p], ct))[t].ToList(); }
        var clave = p.Obligacion.ToString();
        if (await db.PtConceptos.AsNoTracking().Where(c => c.Clave == clave).Select(c => c.Subcategoria!.WorkflowDefinitionId).FirstOrDefaultAsync(ct) is not Guid def) { return []; }
        return await db.WorkflowNodes.AsNoTracking().Where(n => n.DefinitionId == def && n.RestartNodeId == null && (n.NodeType == WorkflowNodeType.Task || n.NodeType == WorkflowNodeType.ExclusiveGateway))
            .OrderBy(n => n.StepNumber).Select(n => new PtPasoDto(n.Name ?? "Paso", n.NodeType == WorkflowNodeType.ExclusiveGateway, false, false)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PtEventoDto>> CalendarioAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var hoy = reloj.Hoy();
        var encargos = await db.PtEncargos.AsNoTracking().Where(e => e.Estado != PtEncargoEstado.Cancelado)
            .Select(e => new { e.Id, e.AnioGravable, e.Estado, e.LimiteInsumos, Cliente = e.Cliente!.Tercero!.Nombre }).ToListAsync(ct);
        var obligaciones = (await db.PtEncargoObligaciones.AsNoTracking().Where(o => (o.Exigida || o.Contratada) && o.Vence != null).ToListAsync(ct)).ToLookup(o => o.EncargoId);
        var progs = (await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.Activa && p.TaskItemId == null && p.OmitidaEn == null).ToListAsync(ct)).ToLookup(p => p.EncargoId);
        var enviados = (await db.PtEncargoAvisos.AsNoTracking().Select(a => new { a.EncargoId, a.Tipo, a.Referencia, a.Dias }).ToListAsync(ct)).Select(a => (a.EncargoId, a.Tipo, a.Referencia, a.Dias)).ToHashSet();
        var reglas = (await ReglasAsync(ct)).ToDictionary(r => r.AnioGravable);
        var r = new List<PtEventoDto>();
        void Agrega(DateOnly f, PtEventoTipo tipo, string texto, Guid id, bool listo) { if (f >= desde && f <= hasta) { r.Add(new PtEventoDto(f, tipo, texto, id, listo, !listo && f < hoy)); } }

        foreach (var e in encargos)
        {
            var os = obligaciones[e.Id].ToList();
            foreach (var g in os.Where(o => o.Obligacion != PtObligacion.CBC).GroupBy(o => o.Vence!.Value))
            {
                Agrega(g.Key, PtEventoTipo.Vencimiento, $"Vence {string.Join("+", g.OrderBy(o => o.Obligacion).Select(o => PtObligaciones.Corto(o.Obligacion)))} \u00b7 {e.Cliente}", e.Id, g.All(o => o.Estado != PtObligacionEstado.Pendiente));
            }
            if (os.FirstOrDefault(o => o.Obligacion == PtObligacion.CBC) is { } cbc)
            {
                Agrega(cbc.Vence!.Value, PtEventoTipo.Cbc, $"{(cbc.Presenta ? "CbC" : "Notificaci\u00f3n CbC")} \u00b7 {e.Cliente}", e.Id, cbc.Estado != PtObligacionEstado.Pendiente);
            }
            if (PtEncargoTextos.SoloLectura(e.Estado)) { continue; }
            foreach (var p in progs[e.Id])
            {
                if (os.FirstOrDefault(o => o.Obligacion == p.Obligacion)?.Vence is DateOnly v) { Agrega(v.AddDays(-p.DiasAntes), PtEventoTipo.Disparo, $"{(p.PorRevisarEn is null ? "Dispara" : "Por revisar")} {PtObligaciones.Flujo(p.Obligacion)} \u00b7 {e.Cliente}", e.Id, false); }
            }
            if (e.Estado == PtEncargoEstado.Borrador || !reglas.TryGetValue(e.AnioGravable, out var regla)) { continue; }
            // Pasada la recoleccion, el cliente ya entrego. En el calendario del cliente no va: alli ve solo fechas de ley.
            if (e.LimiteInsumos is DateOnly lim) { Agrega(lim, PtEventoTipo.Aviso, $"Insumos \u00b7 {e.Cliente}", e.Id, e.Estado > PtEncargoEstado.EnRecoleccion); }
            if (os.Where(o => o.Obligacion is PtObligacion.DI or PtObligacion.IL).Min(o => o.Vence) is DateOnly vence)
            {
                foreach (var d in regla.Recordatorios) { Agrega(vence.AddDays(-d), PtEventoTipo.Aviso, $"Recordatorio {d} d\u00eda(s) \u00b7 {e.Cliente}", e.Id, enviados.Contains((e.Id, PtAvisoTipo.Recordatorio, vence, d))); }
            }
            if (os.FirstOrDefault(o => o.Obligacion == PtObligacion.DI)?.Vence is DateOnly di) { Agrega(regla.HitoRut(di), PtEventoTipo.Aviso, $"RUT e IFE \u00b7 {e.Cliente}", e.Id, enviados.Contains((e.Id, PtAvisoTipo.RutIfe, di, 0))); }
        }
        return r.OrderBy(x => x.Fecha).ThenBy(x => x.Tipo).ThenBy(x => x.Texto, StringComparer.CurrentCulture).ToList();
    }

    private static List<PtAvisoDto> Avisos(IReadOnlyList<PtEncargoAviso> enviados, IReadOnlyList<PtObligacionDto> obligaciones, PtReglas reglas, DateOnly hoy)
    {
        var r = new List<PtAvisoDto>();
        PtAvisoDto Uno(PtAvisoTipo tipo, string nombre, DateOnly referencia, int dias, DateOnly fecha)
        {
            var a = enviados.FirstOrDefault(x => x.Tipo == tipo && x.Referencia == referencia && x.Dias == dias);
            return new PtAvisoDto(tipo, dias, nombre, fecha, a is not null ? PtAvisoEstado.Enviado : fecha < hoy ? PtAvisoEstado.FechaPasada : PtAvisoEstado.Pendiente, a?.EnviadoEn, a?.TaskItemId, a?.TaskNumber);
        }
        if (obligaciones.Where(o => o.Aplica && o.Obligacion is PtObligacion.DI or PtObligacion.IL).Min(o => o.Vence) is DateOnly v)
        {
            r.AddRange(reglas.Recordatorios.Select(d => Uno(PtAvisoTipo.Recordatorio, $"Recordatorio {d} d\u00eda(s) antes", v, d, v.AddDays(-d))));
        }
        if (obligaciones.FirstOrDefault(o => o.Obligacion == PtObligacion.DI && o.Aplica)?.Vence is DateOnly vd)
        {
            r.Add(Uno(PtAvisoTipo.RutIfe, "Verificar RUT e IFE del representante", vd, 0, reglas.HitoRut(vd)));
        }
        return r.OrderBy(a => a.Fecha).ToList();
    }

    // ============================================== Activacion y fecha limite ==============================================

    public async Task<PtActivacionDto?> PropuestaActivacionAsync(Guid id, CancellationToken ct = default)
    {
        if (await FichaAsync(id, ct) is not { } f) { return null; }
        var hoy = reloj.Hoy();
        var limite = PtLimite.Proponer(hoy, Primera(f.Obligaciones), f.Programaciones.Where(p => p.Activa).Select(p => p.Dispara), f.Reglas);
        var contacto = await DelClienteAsync(id, ct) is { Count: > 0 } ps ? string.Join(", ", ps.Select(a => a.TenantUser!.Email)) : null;
        return new PtActivacionDto(f.Codigo, f.AnioGravable, contacto, Primera(f.Obligaciones), hoy, limite.Fecha, limite.Porque,
            f.Programaciones.Where(p => p.Activa && p.Dispara <= hoy).Select(p => PtObligaciones.Flujo(p.Obligacion)).ToList());
    }

    /// <summary>Personas del cliente con acceso a este encargo.</summary>
    private async Task<List<PtAcceso>> DelClienteAsync(Guid encargoId, CancellationToken ct)
    {
        var cliente = await db.PtEncargos.AsNoTracking().Where(e => e.Id == encargoId).Select(e => e.ClienteId).FirstOrDefaultAsync(ct);
        return (await PtAvisosCliente.PersonasAsync(db, cliente, reloj.Hoy(), ct)).Where(a => PtAvisosCliente.Participa(a, encargoId)).ToList();
    }

    private static DateOnly? Primera(IEnumerable<PtObligacionDto> os) => os.Where(o => o.Aplica).Min(o => o.Vence);

    public async Task<PtResult> ActivarAsync(Guid id, long version, DateOnly? limite, CancellationToken ct = default)
    {
        if (!await db.PtConceptos.AnyAsync(ct)) { return PtResult.Mal("Faltan los flujos de Precios de Transferencia: inst\u00e1lelos en el Programador"); }
        var personas = await DelClienteAsync(id, ct);
        var r = await EditarAsync(id, version, Gestion, "Activan el encargo el socio o el gerente", true, (e, reglas) =>
        {
            if (e.Estado != PtEncargoEstado.Borrador) { return Cambio.Mal("El encargo ya est\u00e1 activo"); }
            if (Falta(e) is string falta) { return Cambio.Mal(falta); }
            if (PtLimite.Error(limite, reloj.Hoy(), e.Obligaciones.Where(o => o.Aplica).Min(o => o.Vence)) is string error) { return Cambio.Mal(error); }
            e.Estado = PtEncargoEstado.Activo;
            // Desde aqui conserva la opcion de sujecion con que se activo.
            e.JncSoloTopeJnc = reglas.Topes.Criterio.SoloTopeJnc;
            e.NoReflejadasJncObligan = reglas.Topes.Criterio.NoReflejadasObligan;
            e.LimiteInsumos = limite;
            e.ActivadoEn = reloj.Ahora();
            return Cambio.Con($"Encargo activado: fecha l\u00edmite de insumos del cliente {limite:dd/MM/yyyy}. {(personas.Count > 0 ? $"Aviso a {personas.Count} persona(s) del cliente, sin cifras ni vinculados (RN-PT-96)" : "El cliente a\u00fan no tiene personas con acceso al portal: no se avis\u00f3 a nadie")}");
        }, ct, (e, yo) =>
        {
            e.ActivadoPor = yo.Nombre;
            PtAvisosCliente.Avisar(db, e, personas, null, $"Su encargo del a\u00f1o gravable {e.AnioGravable} est\u00e1 activo", $"Entregue su informaci\u00f3n antes del {limite:dd/MM/yyyy}.", reloj.Ahora());
        });
        if (!r.Ok) { return r; }
        var d = await disparador.DispararVencidasAsync([id], await YoAsync(ct), ct);
        return PtResult.Bien($"Encargo activo \u00b7 {d.Disparadas.Count} tarjeta(s) en el tablero"
            + (d.Errores.Count == 0 ? "" : $". Quedaron {d.Errores.Count} flujo(s) sin salir, el proceso diario los reintenta: {string.Join("; ", d.Errores)}"));
    }

    /// <summary>Que le falta al encargo para poder trabajarlo (por ejemplo, uno copiado llega sin cifras).</summary>
    private static string? Falta(PtEncargo e)
    {
        if (e.Patrimonio <= 0 || e.Ingresos <= 0) { return "Escriba el patrimonio y los ingresos del a\u00f1o antes de activar"; }
        var ops = e.Operaciones.Where(o => !o.IsDeleted).ToList();
        if (ops.Count == 0 || ops.Any(o => o.Monto <= 0)) { return "Cada operaci\u00f3n de la matriz necesita su monto antes de activar"; }
        if (ops.Any(o => PtSujecion.Tipo(o.Tipo)?.EsPrestamo == true && o.Principal is not > 0)) { return "Un pr\u00e9stamo (tipos 13 y 42) necesita el principal antes de activar (RN-PT-12)"; }
        if (e.GerenteId is null || e.SocioId is null) { return "Asigne el gerente y el socio del encargo antes de activar"; }
        return e.Obligaciones.Any(o => o.Aplica) ? null : "Ninguna obligaci\u00f3n aplica: no hay flujos que activar";
    }

    public async Task<PtResult> PuedeCambiarLimiteAsync(Guid id, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.Estado == PtEncargoEstado.Borrador) { return PtResult.Mal("El encargo a\u00fan no est\u00e1 activo: la fecha l\u00edmite se fija al activarlo"); }
        if (PtEncargoTextos.SoloLectura(e.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: no quedan insumos por entregar"); }
        if (Puede(yo, Gestion)) { return PtResult.Bien(string.Empty); }
        if (yo.Rol is null) { return PtResult.Mal("Solo el gerente o el socio cambian la fecha l\u00edmite"); }
        PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), $"Intento de cambiar la fecha l\u00edmite de insumos: solo el gerente o el socio pueden ({PtParametrosService.RolTexto(yo.Rol)})");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return PtResult.Mal(Recargar); }
        return PtResult.Mal($"Solo el gerente o el socio cambian la fecha l\u00edmite. El intento qued\u00f3 en la bit\u00e1cora. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}");
    }

    public async Task<PtResult> AplicarOpcionAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        const string Solo = "Solo el gerente o el socio aplican la opci\u00f3n de sujeci\u00f3n del a\u00f1o a un encargo activado";
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion))
        {
            var x = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (x is null) { return PtResult.Mal("Encargo no encontrado."); }
            if (yo.Rol is null || x.Estado == PtEncargoEstado.Borrador || PtEncargoTextos.SoloLectura(x.Estado)) { return PtResult.Mal(Solo); }
            PtRecalculo.Anotar(db, x, yo, reloj.Ahora(), $"Intento de aplicar la opci\u00f3n de sujeci\u00f3n del a\u00f1o: solo el gerente o el socio pueden ({PtParametrosService.RolTexto(yo.Rol)})");
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { return PtResult.Mal(Recargar); }
            return PtResult.Mal($"{Solo}. El intento qued\u00f3 en la bit\u00e1cora. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}");
        }
        return await EditarAsync(id, version, Gestion, Solo, true, (e, reglas) =>
        {
            if (e.Estado == PtEncargoEstado.Borrador) { return Cambio.Mal("El encargo est\u00e1 en borrador: ya usa la opci\u00f3n del a\u00f1o"); }
            var cambios = reglas.TopesDe(e).Criterio.Frente(reglas.Topes.Criterio).ToList();
            if (cambios.Count == 0) { return Cambio.Mal("El encargo ya usa la opci\u00f3n del a\u00f1o"); }
            if (Clip(motivo, 400) is not string m) { return Cambio.Mal("Escriba el motivo: queda en la bit\u00e1cora del encargo"); }
            e.JncSoloTopeJnc = reglas.Topes.Criterio.SoloTopeJnc;
            e.NoReflejadasJncObligan = reglas.Topes.Criterio.NoReflejadasObligan;
            return Cambio.Con($"Opci\u00f3n de sujeci\u00f3n del AG {e.AnioGravable} aplicada. {string.Join("; ", cambios)}. Motivo: {m}");
        }, ct);
    }

    public async Task<PtResult> CambiarLimiteAsync(Guid id, long version, DateOnly? fecha, string? motivo, CancellationToken ct = default)
    {
        if (await PuedeCambiarLimiteAsync(id, ct) is { Ok: false } no) { return no; }
        var m = Clip(motivo, 500);
        var personas = await DelClienteAsync(id, ct);
        return await EditarAsync(id, version, Gestion, "Solo el gerente o el socio cambian la fecha l\u00edmite", false, (e, _) =>
        {
            if (PtLimite.Error(fecha, reloj.Hoy(), e.Obligaciones.Where(o => o.Aplica).Min(o => o.Vence)) is string error) { return Cambio.Mal(error); }
            if (e.LimiteInsumos == fecha) { return Cambio.Mal("La fecha nueva es igual a la actual"); }
            if (m is null) { return Cambio.Mal("Escriba el motivo del cambio: queda en la bit\u00e1cora y lo ver\u00e1 el cliente"); }
            var antes = e.LimiteInsumos;
            e.LimiteInsumos = fecha;
            return Cambio.Con($"Fecha l\u00edmite de insumos cambiada: del {(antes is DateOnly a ? a.ToString("dd/MM/yyyy", Co) : "sin fecha")} al {fecha:dd/MM/yyyy}. Motivo: {m}");
        }, ct, (e, yo) =>
        {
            db.PtEncargoLimites.Add(new PtEncargoLimite
            {
                TenantId = e.TenantId,
                EncargoId = e.Id,
                Anterior = db.PtEncargos.Entry(e).Property(x => x.LimiteInsumos).OriginalValue,
                Nueva = fecha!.Value,
                Motivo = m!,
                UserNombre = yo.Nombre,
                Fecha = reloj.Ahora(),
            });
            PtAvisosCliente.Avisar(db, e, personas, null, $"Nueva fecha l\u00edmite para su informaci\u00f3n del a\u00f1o gravable {e.AnioGravable}", $"La firma la movi\u00f3 al {fecha:dd/MM/yyyy}. El motivo est\u00e1 en su portal.", reloj.Ahora());
        });
    }

    // ============================================== Programaciones ==============================================

    public async Task<PtResult> GuardarProgramacionAsync(Guid id, long version, PtObligacion obligacion, int diasAntes, Guid? responsableId, CancellationToken ct = default)
    {
        if (diasAntes is < 0 or > 365) { return PtResult.Mal("Los d\u00edas antes del vencimiento van de 0 a 365"); }
        var persona = responsableId is Guid u ? (await EquipoAsync(ct)).FirstOrDefault(m => m.TenantUserId == u) : null;
        if (responsableId is not null && persona is null) { return PtResult.Mal("El responsable debe tener un rol de Precios de Transferencia"); }
        return await ProgramacionAsync(id, version, obligacion, (p, vence) =>
        {
            var cambios = new List<string>();
            if (p.DiasAntes != diasAntes)
            {
                if (p.TaskItemId is not null) { return Cambio.Mal($"El flujo ya sali\u00f3 (tarea {p.TaskNumber}): los d\u00edas ya no cambian nada"); }
                p.DiasAntes = diasAntes;
                cambios.Add($"dispara el {vence?.AddDays(-diasAntes):dd/MM/yyyy}, {diasAntes} d\u00eda(s) antes");
            }
            if (p.ResponsableId != responsableId) { p.ResponsableId = responsableId; cambios.Add($"responsable {persona?.Nombre ?? "sin asignar"}"); }
            return cambios.Count == 0 ? Cambio.Nada : Cambio.Con($"Programaci\u00f3n {PtObligaciones.Flujo(obligacion)}: {string.Join("; ", cambios)}");
        }, ct);
    }

    public Task<PtResult> PausarProgramacionAsync(Guid id, long version, PtObligacion obligacion, bool activa, CancellationToken ct = default)
        => ProgramacionAsync(id, version, obligacion, (p, _) =>
        {
            if (p.Activa == activa) { return Cambio.Nada; }
            if (p.TaskItemId is not null) { return Cambio.Mal($"El flujo ya sali\u00f3: tarea {p.TaskNumber}"); }
            p.Activa = activa;
            return Cambio.Con($"Programaci\u00f3n {PtObligaciones.Flujo(obligacion)} {(activa ? "reanudada" : "pausada")}");
        }, ct);

    public async Task<PtResult> OmitirProgramacionAsync(Guid id, long version, PtObligacion obligacion, string? motivo, CancellationToken ct = default)
    {
        var m = Clip(motivo, 500);
        if (m is null) { return PtResult.Mal("Escriba el motivo de la omisi\u00f3n"); }
        var yo = await YoAsync(ct);
        return await ProgramacionAsync(id, version, obligacion, (p, _) =>
        {
            if (p.TaskItemId is not null) { return Cambio.Mal($"El flujo ya sali\u00f3: tarea {p.TaskNumber}"); }
            if (p.PorRevisarEn is null || p.OmitidaEn is not null) { return Cambio.Mal("Solo se omite un disparo atrasado que est\u00e1 por revisar"); }
            p.OmitidaEn = reloj.Ahora();
            p.OmitidaPor = yo.Nombre;
            p.MotivoOmision = m;
            return Cambio.Con($"Disparo de {PtObligaciones.Flujo(obligacion)} omitido. Motivo: {m}");
        }, ct);
    }

    private Task<PtResult> ProgramacionAsync(Guid id, long version, PtObligacion obligacion, Func<PtEncargoProgramacion, DateOnly?, Cambio> aplicar, CancellationToken ct)
        => EditarAsync(id, version, Gestion, "Solo el gerente o el socio cambian las programaciones", false, (e, _) =>
            e.Programaciones.FirstOrDefault(p => p.Obligacion == obligacion) is { } p ? aplicar(p, e.Obligaciones.FirstOrDefault(o => o.Obligacion == obligacion)?.Vence)
                : Cambio.Mal("Programaci\u00f3n no encontrada."), ct);

    public async Task<PtResult> DispararProgramacionAsync(Guid programacionId, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion)) { return PtResult.Mal($"Solo el gerente o el socio disparan un flujo. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var p = await db.PtEncargoProgramaciones.AsNoTracking().Where(x => x.Id == programacionId).Select(x => new { x.Activa, x.TaskItemId, x.Encargo!.Estado }).FirstOrDefaultAsync(ct);
        if (p is null) { return PtResult.Mal("Programaci\u00f3n no encontrada."); }
        if (p.Estado == PtEncargoEstado.Borrador) { return PtResult.Mal("El encargo est\u00e1 en Borrador: act\u00edvelo primero"); }
        if (PtEncargoTextos.SoloLectura(p.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(p.Estado).ToLower(Co)}: no se disparan flujos"); }
        if (p.TaskItemId is null && !p.Activa) { return PtResult.Mal("La programaci\u00f3n est\u00e1 pausada"); }
        var r = await disparador.DispararAsync(programacionId, yo, ct);
        return new PtResult(r.Ok, r.Mensaje);
    }

    public async Task<PtResult> RevisarVencidasAsync(CancellationToken ct = default)
    {
        if (!Puede(await YoAsync(ct), Gestion)) { return PtResult.Mal("Solo el gerente o el socio corren el proceso diario"); }
        var r = await disparador.RevisarAsync(ct);
        if (r.Vacia) { return PtResult.Bien("Proceso diario: nada pendiente"); }
        var partes = new List<string>();
        if (r.Disparadas.Count > 0) { partes.Add($"{r.Disparadas.Count} flujo(s) disparado(s): {string.Join(", ", r.Disparadas)}"); }
        if (r.PorRevisar.Count > 0) { partes.Add($"{r.PorRevisar.Count} por revisar: {string.Join(", ", r.PorRevisar)}"); }
        if (r.Avisos.Count > 0) { partes.Add($"{r.Avisos.Count} aviso(s): {string.Join(", ", r.Avisos)}"); }
        if (r.Errores.Count > 0) { partes.Add($"{r.Errores.Count} sin salir: {string.Join("; ", r.Errores)}"); }
        return new PtResult(r.Errores.Count == 0, "Proceso diario: " + string.Join(". ", partes));
    }

    // ============================================== Copia a otro ano (RN-PT-99) ==============================================

    public async Task<PtCrearResult> CopiarAsync(Guid id, int anioGravable, CancellationToken ct = default)
    {
        static PtCrearResult Mal(string m) => new(false, m);
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion)) { return Mal($"Solo el gerente o el socio copian un encargo. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var src = (await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(x => x.Id == id), ct)).FirstOrDefault();
        if (src is null) { return Mal("Encargo no encontrado."); }
        if (src.AnioGravable == anioGravable) { return Mal("Elija un a\u00f1o gravable distinto"); }
        var reglas = (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == anioGravable);
        if (reglas is not { Aprobado: true }) { return Mal(SinAprobar(anioGravable)); }
        if (await db.PtEncargos.AnyAsync(e => e.ClienteId == src.ClienteId && e.AnioGravable == anioGravable && e.NumeroCorreccion == 0, ct)) { return Mal($"Ya hay un encargo de este cliente para el AG {anioGravable}"); }

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var ahora = reloj.Ahora();
        var n = new PtEncargo
        {
            TenantId = src.TenantId,
            Codigo = await SiguienteCodigoAsync(anioGravable, ct),
            ClienteId = src.ClienteId,
            AnioGravable = anioGravable,
            GrupoMultinacional = src.GrupoMultinacional,
            RolCbc = src.RolCbc,
            Matriz = src.Matriz,
            GerenteId = src.GerenteId,
            SocioId = src.SocioId,
            DocumentadorId = src.DocumentadorId,
            CalidadId = src.CalidadId,
        };
        db.PtEncargos.Add(n);
        var vinculados = src.Vinculados.Where(v => !v.IsDeleted).OrderBy(v => v.Orden).ToDictionary(v => v.Id, v => new PtEncargoVinculado
        {
            TenantId = src.TenantId,
            EncargoId = n.Id,
            Orden = v.Orden,
            Nombre = v.Nombre,
            Pais = v.Pais,
            TipoVinculacion = v.TipoVinculacion,
            TaxId = v.TaxId,
            Ciudad = v.Ciudad,
        });
        db.PtEncargoVinculados.AddRange(vinculados.Values);
        var ops = src.Operaciones.Where(o => !o.IsDeleted).Select(o => new PtEncargoOperacion
        {
            TenantId = src.TenantId,
            EncargoId = n.Id,
            VinculadoId = vinculados[o.VinculadoId].Id,
            Orden = o.Orden,
            Tipo = o.Tipo,
            Metodo = o.Metodo,
            Pli = o.Pli,
        }).ToList();
        db.PtEncargoOperaciones.AddRange(ops);
        // Sin montos la ley no exige nada todavia: el alcance del ano anterior queda como contratado hasta que haya cifras.
        foreach (var o in PtObligaciones.Todas)
        {
            db.PtEncargoObligaciones.Add(new PtEncargoObligacion { TenantId = src.TenantId, EncargoId = n.Id, Obligacion = o, Contratada = src.Obligaciones.Any(x => x.Obligacion == o && x.Aplica) });
        }
        PtRecalculo.Aplicar(db, n, src.Cliente!.Nit, reglas, ahora);
        foreach (var p in n.Programaciones)
        {
            if (src.Programaciones.FirstOrDefault(x => x.Obligacion == p.Obligacion) is not { } s) { continue; }
            (p.DiasAntes, p.ResponsableId, p.Activa) = (s.DiasAntes, s.ResponsableId, s.Activa);
        }
        PtRecalculo.Anotar(db, n, yo, ahora, $"Copiado de {src.Codigo} (AG {src.AnioGravable}): cliente, {vinculados.Count} vinculado(s), {ops.Count} tipo(s) de operaci\u00f3n sin montos, m\u00e9todo e indicador, alcance, equipo y {n.Programaciones.Count} programaci\u00f3n(es). Sin cifras, archivos, comparables, documento ni hallazgos (RN-PT-99)");
        PtRecalculo.Anotar(db, src, yo, ahora, $"Configuraci\u00f3n copiada al encargo {n.Codigo} (AG {anioGravable}) (RN-PT-99)");
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null) { await tx.CommitAsync(ct); }
        }
        catch (DbUpdateException) { return Mal("No se pudo copiar: otra persona acaba de cambiar o crear un encargo de este cliente. Intente de nuevo."); }
        return new PtCrearResult(true, $"Encargo {n.Codigo} creado en Borrador con la configuraci\u00f3n de {src.Codigo}: escriba las cifras del AG {anioGravable}", n.Id, n.Codigo);
    }
}

/// <summary>Fecha limite de insumos del cliente: propuesta y validacion. Calculo puro.</summary>
public static class PtLimite
{
    public static (DateOnly Fecha, string Porque) Proponer(DateOnly hoy, DateOnly? vence, IEnumerable<DateOnly?> disparos, PtReglas r)
    {
        // Los formularios se le piden al cliente cuando sale el primer flujo; si ya toca, hoy.
        var base_ = disparos.Min() is DateOnly d && d > hoy ? d : hoy;
        var p = PtCalendario.SumarHabiles(base_, r.PlazoInsumos, r.Festivos);
        var desde = base_ == hoy ? "hoy" : $"el {base_:dd/MM/yyyy}, el d\u00eda en que sale el primer flujo";
        var porque = $"Propuesta: {r.PlazoInsumos} d\u00edas h\u00e1biles desde {desde} (par\u00e1metro del AG {r.AnioGravable}).";
        if (vence is not DateOnly v) { return (p, porque); }
        var tarde = $"Propuesta: {r.PlazoCorreccion} d\u00edas h\u00e1biles desde {desde}. El encargo ya va tarde frente al vencimiento legal.";
        var tope = v.AddDays(-r.DiasElaboracion);
        while (!PtCalendario.EsHabil(tope, r.Festivos)) { tope = tope.AddDays(-1); }
        if (p > tope)
        {
            var minimo = PtCalendario.SumarHabiles(base_, r.PlazoCorreccion, r.Festivos);
            (p, porque) = tope > minimo
                ? (tope, $"Propuesta: el \u00faltimo d\u00eda h\u00e1bil que deja {r.DiasElaboracion} d\u00edas de elaboraci\u00f3n antes del vencimiento legal; los {r.PlazoInsumos} d\u00edas h\u00e1biles del par\u00e1metro se pasaban.")
                : (minimo, tarde);
        }
        if (p >= v) { (p, porque) = (v.AddDays(-1) >= hoy ? v.AddDays(-1) : hoy, tarde); }
        return (p, porque);
    }

    /// <summary>Null si la fecha sirve. Con el vencimiento ya pasado solo se exige que no sea anterior a hoy.</summary>
    public static string? Error(DateOnly? fecha, DateOnly hoy, DateOnly? vence)
    {
        if (fecha is not DateOnly f) { return "Escriba la fecha l\u00edmite de insumos del cliente"; }
        if (f < hoy) { return $"La fecha l\u00edmite de insumos no puede ser anterior a hoy ({hoy:dd/MM/yyyy})"; }
        return vence is DateOnly v && v > hoy && f >= v ? $"La fecha l\u00edmite de insumos debe ser anterior al vencimiento legal ({v:dd/MM/yyyy})" : null;
    }
}
