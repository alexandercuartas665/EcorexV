using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Resultado de un disparo. <paramref name="Repetido"/>: la tarea ya existia y no se creo otra.</summary>
public sealed record PtDisparo(bool Ok, string Mensaje, string? Tarea = null, bool Repetido = false);

/// <summary>Que hizo una pasada del proceso diario.</summary>
public sealed record PtRevision(IReadOnlyList<string> Disparadas, IReadOnlyList<string> PorRevisar, IReadOnlyList<string> Avisos, IReadOnlyList<string> Errores)
{
    public bool Vacia => Disparadas.Count + PorRevisar.Count + Avisos.Count + Errores.Count == 0;
}

/// <summary>
/// Crea las tareas de los flujos y manda los avisos con fecha (ADR-0268). Todo es repetible: una programacion tiene a lo sumo una
/// tarea y un aviso sale una vez, aunque dos procesos corran a la vez o el equipo haya estado apagado varios dias.
/// </summary>
public interface IPtDisparador
{
    Task<PtDisparo> DispararAsync(Guid programacionId, PtYoDto quien, CancellationToken ct = default);
    /// <summary>Dispara lo que ya llego a su fecha en estos encargos.</summary>
    Task<PtRevision> DispararVencidasAsync(IReadOnlyCollection<Guid> encargos, PtYoDto quien, CancellationToken ct = default);
    /// <summary>Cierra la tarea de una obligacion que ya no se trabaja; con ella se cancela su flujo. Devuelve el error, o null.</summary>
    Task<string?> CerrarTareaAsync(Guid tareaId, string motivo, PtYoDto quien, CancellationToken ct = default);
    /// <summary>Proceso diario de la empresa: disparos, recordatorios, RUT e IFE y fecha limite vencida.</summary>
    Task<PtRevision> RevisarAsync(CancellationToken ct = default);
}

public sealed class PtDisparador(IApplicationDbContext db, ITenantContext tenant, ITaskItemService tareas, IWorkflowStartService inicio, IPtReloj reloj,
    IPtFlujos flujos, ILogger<PtDisparador> log) : IPtDisparador
{
    /// <summary>Una reserva mas vieja que esto quedo de un proceso que se corto: otro puede retomarla.</summary>
    private static readonly TimeSpan ReservaVence = TimeSpan.FromMinutes(10);
    private static readonly PtYoDto Proceso = new(Guid.Empty, "Proceso diario", null, false);

    public static readonly PtEncargoEstado[] EnCurso =
    [
        PtEncargoEstado.Activo, PtEncargoEstado.EnRecoleccion, PtEncargoEstado.EnValidacion, PtEncargoEstado.ArranqueAprobado,
        PtEncargoEstado.EnElaboracion, PtEncargoEstado.EnRevisionCalidad, PtEncargoEstado.EmisionAprobada,
    ];

    private sealed record Vencida(Guid Id, string Codigo, PtEncargoEstado Estado, PtObligacion Obligacion, DateOnly Dispara);

    public Task<PtDisparo> DispararAsync(Guid programacionId, PtYoDto quien, CancellationToken ct = default) => CrearAsync(programacionId, quien, null, ct);

    public async Task<string?> CerrarTareaAsync(Guid tareaId, string motivo, PtYoDto quien, CancellationToken ct = default)
    {
        try
        {
            for (var i = 0; i < 4; i++)
            {
                db.SoltarRastreo();
                if (await db.TaskItems.AsNoTracking().Where(t => t.Id == tareaId).Select(t => (TaskItemStatus?)t.Status).FirstOrDefaultAsync(ct) is not TaskItemStatus s || s == TaskItemStatus.Closed) { return null; }
                var sigue = s switch { TaskItemStatus.Pending or TaskItemStatus.Suspended => TaskItemStatus.InProgress, TaskItemStatus.Done => TaskItemStatus.Closed, _ => TaskItemStatus.Done };
                var r = await tareas.ChangeStatusAsync(tareaId, sigue, motivo, quien.UserId, quien.Nombre, ct);
                if (!r.IsOk) { return r.Error ?? "no se pudo cerrar"; }
            }
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "PT: no se pudo cerrar la tarea {Tarea}.", tareaId);
            return "ci\u00e9rrela en el tablero";
        }
    }

    public Task<PtRevision> DispararVencidasAsync(IReadOnlyCollection<Guid> encargos, PtYoDto quien, CancellationToken ct = default) => VencidasAsync(encargos, quien, false, ct);

    public async Task<PtRevision> RevisarAsync(CancellationToken ct = default)
    {
        var r = await VencidasAsync(null, Proceso, true, ct);
        var avisos = new List<string>();
        await AvisosAsync(avisos, ct);
        await ArchivarAsync(avisos, ct);
        return r with { Avisos = avisos };
    }

    /// <summary>Un encargo cerrado se archiva solo cuando pasan los dias del ano. Nunca se borra.</summary>
    private async Task ArchivarAsync(List<string> hechos, CancellationToken ct)
    {
        db.SoltarRastreo();
        var cerrados = await db.PtEncargos.Where(e => e.Estado == PtEncargoEstado.Cerrado && e.CerradoEn != null).ToListAsync(ct);
        if (cerrados.Count == 0) { return; }
        var reglas = await PtReglas.TodasAsync(db, ct);
        foreach (var e in cerrados)
        {
            var dias = (reglas.FirstOrDefault(r => r.AnioGravable == e.AnioGravable)?.Emision ?? new()).DiasArchivo;
            if (PtZona.Local(e.CerradoEn!.Value).AddDays(dias) > reloj.Hoy()) { continue; }
            e.Estado = PtEncargoEstado.Archivado;
            PtRecalculo.Anotar(db, e, Proceso, reloj.Ahora(), $"Encargo archivado: pasaron {dias} d\u00edas desde el cierre");
            hechos.Add($"{e.Codigo} archivado");
        }
        await db.SaveChangesAsync(ct);
    }

    // ============================================== Disparos ==============================================

    private async Task<PtRevision> VencidasAsync(IReadOnlyCollection<Guid>? encargos, PtYoDto quien, bool marcarTarde, CancellationToken ct)
    {
        var hoy = reloj.Hoy();
        var q = from p in db.PtEncargoProgramaciones.AsNoTracking()
                where p.Activa && p.TaskItemId == null && p.OmitidaEn == null && p.PorRevisarEn == null && EnCurso.Contains(p.Encargo!.Estado)
                join o in db.PtEncargoObligaciones.AsNoTracking() on new { p.EncargoId, p.Obligacion } equals new { o.EncargoId, o.Obligacion }
                where (o.Exigida || o.Contratada) && o.Vence != null
                select new { p.Id, p.EncargoId, p.Encargo!.Codigo, p.Encargo.Estado, p.Obligacion, p.DiasAntes, o.Vence };
        if (encargos is not null) { q = q.Where(x => encargos.Contains(x.EncargoId)); }
        var vencidas = (await q.ToListAsync(ct)).Select(x => new Vencida(x.Id, x.Codigo, x.Estado, x.Obligacion, x.Vence!.Value.AddDays(-x.DiasAntes)))
            .Where(x => x.Dispara <= hoy).OrderBy(x => x.Dispara).ThenBy(x => x.Codigo, StringComparer.Ordinal).ThenBy(x => x.Obligacion).ToList();

        List<string> disparadas = [], revisar = [], errores = [];
        foreach (var v in vencidas)
        {
            var nombre = $"{PtObligaciones.Flujo(v.Obligacion)} {v.Codigo}";
            var tarde = marcarTarde && v.Dispara < hoy;
            if (tarde && v.Estado > PtEncargoEstado.EnRecoleccion)
            {
                var ahora = reloj.Ahora();
                if (await db.PtEncargoProgramaciones.Where(p => p.Id == v.Id && p.TaskItemId == null && p.PorRevisarEn == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.PorRevisarEn, ahora), ct) == 0) { continue; }
                await AnotarAsync(v.Id, quien, $"{PtObligaciones.Flujo(v.Obligacion)} debi\u00f3 salir el {v.Dispara:dd/MM/yyyy}, pero el encargo ya pas\u00f3 la primera etapa: el gerente decide si lo omite o lo dispara", false, ct);
                revisar.Add(nombre);
                continue;
            }
            var r = await CrearAsync(v.Id, quien, tarde ? v.Dispara : null, ct);
            if (!r.Ok) { errores.Add($"{nombre}: {r.Mensaje}"); }
            else if (!r.Repetido) { disparadas.Add(tarde ? $"{nombre} (tard\u00edo, le tocaba el {v.Dispara:dd/MM/yyyy})" : nombre); }
        }
        return new PtRevision(disparadas, revisar, [], errores);
    }

    private async Task<PtDisparo> CrearAsync(Guid id, PtYoDto quien, DateOnly? leTocaba, CancellationToken ct)
    {
        // El contexto trae de todo despues de crear otra tarea: cada disparo empieza limpio.
        db.SoltarRastreo();
        var ahora = reloj.Ahora();
        var corte = ahora - ReservaVence;
        var reservada = await db.PtEncargoProgramaciones
            .Where(p => p.Id == id && p.TaskItemId == null && p.OmitidaEn == null && (p.ReservadaEn == null || p.ReservadaEn < corte || p.ReservadaEn > ahora))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ReservadaEn, ahora), ct);
        var d = await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.Id == id).Select(p => new
        {
            p.TenantId,
            p.EncargoId,
            p.Obligacion,
            p.TaskNumber,
            p.TaskItemId,
            p.OmitidaEn,
            p.ResponsableId,
            p.Encargo!.Codigo,
            p.Encargo.AnioGravable,
            p.Encargo.GerenteId,
            p.Encargo.Cliente!.TerceroId,
            Cliente = p.Encargo.Cliente.Tercero!.Nombre,
            Responsable = p.Responsable == null ? null : p.Responsable.PlatformUser!.DisplayName ?? p.Responsable.Email,
        }).FirstOrDefaultAsync(ct);
        if (d is null) { return new PtDisparo(false, "Programaci\u00f3n no encontrada."); }
        if (reservada == 0)
        {
            return d.TaskItemId is not null ? new PtDisparo(true, $"Ya fue disparada: tarea {d.TaskNumber}", d.TaskNumber, true)
                : new PtDisparo(false, d.OmitidaEn is not null ? "La programaci\u00f3n fue omitida" : "Otra persona est\u00e1 disparando este flujo en este momento");
        }

        var flujo = PtObligaciones.Flujo(d.Obligacion);
        var clave = d.Obligacion.ToString();
        var concepto = await db.PtConceptos.AsNoTracking().Where(c => c.Clave == clave).Select(c => (Guid?)c.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (concepto is not Guid sub) { return await SoltarAsync(id, "Faltan los flujos de Precios de Transferencia: inst\u00e1lelos en el Programador", ct); }
        var vence = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == d.EncargoId && o.Obligacion == d.Obligacion && (o.Exigida || o.Contratada)).Select(o => o.Vence).FirstOrDefaultAsync(ct);
        if (vence is not DateOnly v) { return await SoltarAsync(id, "La obligaci\u00f3n ya no aplica a este encargo", ct); }

        var titulo = $"{d.Codigo} \u00b7 {PtObligaciones.Nombre(d.Obligacion)} \u00b7 {d.Cliente}";
        var prefijo = $"{d.Codigo} \u00b7 {PtObligaciones.Nombre(d.Obligacion)} \u00b7 ";
        // Si un proceso anterior se corto justo despues de crear la tarea, se enlaza esa en vez de crear otra.
        var tarea = await db.TaskItems.AsNoTracking().Where(t => t.SubcategoriaId == sub && t.Title.StartsWith(prefijo) && t.Status != TaskItemStatus.Closed).Select(t => new { t.Id, t.Number }).FirstOrDefaultAsync(ct);
        var (tareaId, numero) = (tarea?.Id, tarea?.Number);
        if (tareaId is null)
        {
            var paso = await inicio.ResolveFirstStepAsync(sub, ct);
            var encargado = new[] { d.ResponsableId, d.GerenteId }.FirstOrDefault(u => u is Guid g && paso.CandidateUserIds.Contains(g));
            var detalle = $"Encargo {d.Codigo}, a\u00f1o gravable {d.AnioGravable}. Flujo {flujo}. Vence el {v:dd/MM/yyyy}."
                + (d.Responsable is null ? "" : $" Responsable de la obligaci\u00f3n: {d.Responsable}.");
            var (nueva, error) = await TareaAsync(new CreateTaskItemRequest(Recorta(titulo, 200), null, detalle, AssigneeTenantUserId: encargado,
                DueDate: PtZona.Fin(v), StartDate: ahora, SubcategoriaId: sub, TerceroId: d.TerceroId), quien, ct);
            if (nueva is null) { return await SoltarAsync(id, error!, ct); }
            (tareaId, numero) = (nueva.Id, nueva.Number);
        }
        // Fuera del bloque: una tarea que quedo de un proceso cortado tambien recibe su boton.
        var f6 = d.Obligacion is PtObligacion.IM or PtObligacion.CBC;
        await EnlazarAsync(d.TenantId, tareaId.Value, d.EncargoId, $"{d.Codigo} \u00b7 {(f6 ? "Formulario F6" : "Formularios")}", "formularios" + (f6 ? $"&f={PtForm.F6}" : ""), ct);
        await db.PtEncargoProgramaciones.Where(p => p.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.TaskItemId, tareaId).SetProperty(p => p.TaskNumber, numero).SetProperty(p => p.DisparadaEn, ahora)
            .SetProperty(p => p.LeTocaba, leTocaba).SetProperty(p => p.PorRevisarEn, (DateTimeOffset?)null).SetProperty(p => p.ReservadaEn, (DateTimeOffset?)null), ct);
        await AnotarAsync(id, quien, $"{flujo} disparado: tarea {numero} en el tablero" + (leTocaba is DateOnly l ? $". Sali\u00f3 tarde: le tocaba el {l:dd/MM/yyyy}" : ""), true, ct);
        // Si los insumos ya estan aceptados, la tarea no espera en un paso que ya se cumplio.
        try
        {
            db.SoltarRastreo();
            if (await flujos.GuardarYMoverAsync(d.EncargoId, null, null, ct) is string error) { log.LogWarning("PT: la tarea {Tarea} quedo creada pero no avanzo: {Error}", numero, error); }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "PT: la tarea {Tarea} quedo creada pero no avanzo.", numero); }
        return new PtDisparo(true, $"{flujo} disparado: tarea {numero} creada en el tablero", numero);
    }

    private async Task<(TaskItemSummaryDto? Tarea, string? Error)> TareaAsync(CreateTaskItemRequest r, PtYoDto quien, CancellationToken ct)
    {
        try
        {
            var t = await tareas.CreateAsync(r, quien.UserId, quien.Nombre, ct);
            return t.IsOk && t.Value is not null ? (t.Value.Item, null) : (null, "No se pudo crear la tarea: " + t.Error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "PT: fallo la creacion de una tarea.");
            return (null, "No se pudo crear la tarea. Intente de nuevo");
        }
    }

    /// <summary>
    /// Deja en la tarea el boton fijo que abre el encargo (ExternalTaskLink, lo muestra el modulo de tareas). Las respuestas siguen en
    /// un solo sitio y el permiso lo decide la pantalla del encargo. Si falla, la tarea sirve igual.
    /// </summary>
    private async Task EnlazarAsync(Guid empresa, Guid tarea, Guid encargo, string titulo, string pestana, CancellationToken ct)
    {
        try
        {
            db.SoltarRastreo();
            var (origen, clave) = (TaskModuleLinks.SourcePrefix + PtFormulariosService.Modulo, $"tarea:{tarea}");
            if (await db.ExternalTaskLinks.AsNoTracking().AnyAsync(l => l.Source == origen && l.ExternalKey == clave, ct)) { return; }
            db.ExternalTaskLinks.Add(new ExternalTaskLink
            {
                TenantId = empresa,
                Source = origen,
                ExternalKey = clave,
                TaskItemId = tarea,
                MetadataJson = JsonSerializer.Serialize(new { enlace = $"/pt-encargos?id={encargo}&t={pestana}", titulo }),
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "PT: la tarea {Tarea} quedo sin el enlace al encargo.", tarea); }
        finally { db.SoltarRastreo(); }
    }

    private async Task<PtDisparo> SoltarAsync(Guid id, string error, CancellationToken ct)
    {
        db.SoltarRastreo();
        await db.PtEncargoProgramaciones.Where(p => p.Id == id && p.TaskItemId == null).ExecuteUpdateAsync(s => s.SetProperty(p => p.ReservadaEn, (DateTimeOffset?)null), ct);
        return new PtDisparo(false, error);
    }

    private async Task AnotarAsync(Guid programacionId, PtYoDto quien, string texto, bool arranca, CancellationToken ct)
    {
        // La tarea ya existe: si alguien edito el encargo a la vez se relee y se repite, no se pierde la linea.
        for (var i = 0; i < 5; i++)
        {
            db.SoltarRastreo();
            var e = await db.PtEncargos.FirstAsync(x => x.Programaciones.Any(p => p.Id == programacionId), ct);
            if (arranca && e.Estado == PtEncargoEstado.Activo) { e.Estado = PtEncargoEstado.EnRecoleccion; }
            PtRecalculo.Anotar(db, e, quien, reloj.Ahora(), texto);
            try { await db.SaveChangesAsync(ct); return; }
            catch (DbUpdateConcurrencyException) { }
        }
        log.LogWarning("PT: no se pudo anotar en la bitacora del encargo de la programacion {ProgramacionId}.", programacionId);
    }

    // ============================================== Avisos con fecha ==============================================

    private async Task AvisosAsync(List<string> hechos, CancellationToken ct)
    {
        db.SoltarRastreo();
        var hoy = reloj.Hoy();
        var encargos = await db.PtEncargos.AsNoTracking().Where(e => EnCurso.Contains(e.Estado)).ToListAsync(ct);
        if (encargos.Count == 0) { return; }
        var ids = encargos.Select(e => e.Id).ToList();
        var vence = (await db.PtEncargoObligaciones.AsNoTracking().Where(o => ids.Contains(o.EncargoId) && (o.Exigida || o.Contratada) && o.Estado == PtObligacionEstado.Pendiente && o.Vence != null)
            .Select(o => new { o.EncargoId, o.Obligacion, o.Vence }).ToListAsync(ct)).ToLookup(o => o.EncargoId);
        var enviados = (await db.PtEncargoAvisos.AsNoTracking().Where(a => ids.Contains(a.EncargoId)).Select(a => new { a.EncargoId, a.Tipo, a.Referencia, a.Dias }).ToListAsync(ct))
            .Select(a => (a.EncargoId, a.Tipo, a.Referencia, a.Dias)).ToHashSet();
        var reglas = await PtReglas.TodasAsync(db, ct);

        foreach (var e in encargos)
        {
            if (reglas.FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } r) { continue; }
            if (vence[e.Id].Where(o => o.Obligacion is PtObligacion.DI or PtObligacion.IL).Min(o => o.Vence) is DateOnly v)
            {
                // Solo el recordatorio mas cercano que ya toca: los anteriores que no salieron quedan como fecha pasada.
                var dias = r.Recordatorios.Where(n => v.AddDays(-n) <= hoy).DefaultIfEmpty(-1).Min();
                if (dias >= 0 && hoy <= v && !enviados.Contains((e.Id, PtAvisoTipo.Recordatorio, v, dias))
                    && await AvisarAsync(e, PtAvisoTipo.Recordatorio, v, dias, $"Recordatorio de {dias} d\u00eda(s): {e.Codigo} vence el {v:dd/MM/yyyy}", "RN-PT-24", [e.GerenteId, e.DocumentadorId],
                        ($"{(dias == 0 ? "Hoy vencen" : dias == 1 ? "Ma\u00f1ana vencen" : $"En {dias} d\u00edas vencen")} sus obligaciones del a\u00f1o gravable {e.AnioGravable}", $"Vencen ante la DIAN el {v:dd/MM/yyyy}. Entre a su portal para ver qu\u00e9 falta.", false), ct))
                {
                    hechos.Add($"{e.Codigo}: recordatorio de {dias} d\u00eda(s)");
                }
            }
            if (vence[e.Id].FirstOrDefault(o => o.Obligacion == PtObligacion.DI)?.Vence is DateOnly vd && r.HitoRut(vd) <= hoy && hoy <= vd
                && !enviados.Contains((e.Id, PtAvisoTipo.RutIfe, vd, 0)) && await RutAsync(e, vd, r.DiasRutIfe, ct))
            {
                hechos.Add($"{e.Codigo}: tarea de RUT e IFE");
            }
            if (e.LimiteInsumos is DateOnly lim && lim < hoy && e.Estado <= PtEncargoEstado.EnRecoleccion && !enviados.Contains((e.Id, PtAvisoTipo.LimiteInsumos, lim, 0))
                && await AvisarAsync(e, PtAvisoTipo.LimiteInsumos, lim, 0, $"Venci\u00f3 la fecha l\u00edmite de insumos del cliente en {e.Codigo} ({lim:dd/MM/yyyy})", "RN-PT-96", [e.GerenteId],
                    ($"Venci\u00f3 la fecha l\u00edmite de su informaci\u00f3n del a\u00f1o gravable {e.AnioGravable}", $"Era el {lim:dd/MM/yyyy} y a\u00fan tiene formularios por entregar.", true), ct))
            {
                hechos.Add($"{e.Codigo}: venci\u00f3 la fecha l\u00edmite de insumos");
            }
        }
    }

    private async Task<bool> AvisarAsync(PtEncargo e, PtAvisoTipo tipo, DateOnly referencia, int dias, string texto, string regla, Guid?[] para,
        (string Titulo, string Texto, bool SoloSiFalta) cliente, CancellationToken ct)
    {
        // Al administrador siempre; a los demas, si tienen algo por entregar. Un lector no diligencia nada.
        db.SoltarRastreo();
        var faltan = (await PtInsumos.CargarAsync(db, e.Id, false, ct))!.Formularios.Where(f => f.Aplica && f.Estado is PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto).Select(f => f.Clave).ToList();
        var personas = (await PtAvisosCliente.PersonasAsync(db, e.ClienteId, reloj.Hoy(), ct))
            .Where(a => (a.Rol == PtAccesoRol.Administrador && !cliente.SoloSiFalta) || faltan.Any(k => PtFormulariosService.Asignado(a, e.Id, k))).ToList();
        for (var i = 0; i < 5; i++)
        {
            db.SoltarRastreo();
            var ahora = reloj.Ahora();
            if (await db.PtEncargoAvisos.AnyAsync(a => a.EncargoId == e.Id && a.Tipo == tipo && a.Referencia == referencia && a.Dias == dias, ct)) { return false; }
            var vivo = await db.PtEncargos.FirstAsync(x => x.Id == e.Id, ct);
            db.PtEncargoAvisos.Add(new PtEncargoAviso { TenantId = e.TenantId, EncargoId = e.Id, Tipo = tipo, Referencia = referencia, Dias = dias, EnviadoEn = ahora });
            foreach (var u in para.OfType<Guid>().Distinct()) { db.Notifications.Add(PtTareas.Aviso(e, u, texto, "Abra la ficha para ver qu\u00e9 falta.")); }
            PtAvisosCliente.Avisar(db, e, personas, null, cliente.Titulo, cliente.Texto, ahora);
            PtRecalculo.Anotar(db, vivo, Proceso, ahora, $"{texto} ({regla}). Aviso al equipo del encargo{(personas.Count > 0 ? $" y a {personas.Count} persona(s) del cliente" : "")}");
            try { await db.SaveChangesAsync(ct); return true; }
            catch (DbUpdateException) { } // otro proceso lo mando, o alguien edito el encargo: se vuelve a mirar
        }
        return false;
    }

    private async Task<bool> RutAsync(PtEncargo e, DateOnly vence, int dias, CancellationToken ct)
    {
        db.SoltarRastreo();
        var concepto = await db.PtConceptos.AsNoTracking().Where(c => c.Clave == PtKitService.ClaveRut).Select(c => (Guid?)c.SubcategoriaId).FirstOrDefaultAsync(ct);
        if (concepto is not Guid sub) { return false; }
        // La fila del aviso es la reserva: el indice unico deja pasar a un solo proceso. Si la tarea falla, se retira.
        var aviso = new PtEncargoAviso { TenantId = e.TenantId, EncargoId = e.Id, Tipo = PtAvisoTipo.RutIfe, Referencia = vence, EnviadoEn = reloj.Ahora() };
        db.PtEncargoAvisos.Add(aviso);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return false; }
        var tercero = await db.PtClientes.AsNoTracking().Where(c => c.Id == e.ClienteId).Select(c => c.TerceroId).FirstAsync(ct);
        var (t, _) = await TareaAsync(new CreateTaskItemRequest($"{e.Codigo} \u00b7 Verificar RUT e IFE del representante", null,
            $"{dias} d\u00edas h\u00e1biles antes de presentar (RN-PT-23): el RUT debe estar al d\u00eda y el instrumento de firma electr\u00f3nica del representante, vigente. La declaraci\u00f3n vence el {vence:dd/MM/yyyy}.",
            AssigneeTenantUserId: e.GerenteId, DueDate: PtZona.Fin(vence), SubcategoriaId: sub, TerceroId: tercero), Proceso, ct);
        db.SoltarRastreo();
        if (t is null)
        {
            await db.PtEncargoAvisos.Where(a => a.Id == aviso.Id).ExecuteDeleteAsync(ct);
            return false;
        }
        await db.PtEncargoAvisos.Where(a => a.Id == aviso.Id).ExecuteUpdateAsync(s => s.SetProperty(a => a.TaskItemId, t.Id).SetProperty(a => a.TaskNumber, t.Number), ct);
        await EnlazarAsync(e.TenantId, t.Id, e.Id, $"Encargo {e.Codigo}", "resumen", ct);
        var prog = await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.EncargoId == e.Id).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        if (prog is Guid pid) { await AnotarAsync(pid, Proceso, $"Tarea {t.Number}: verificar RUT e IFE del representante, {dias} d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23)", false, ct); }
        return true;
    }

    private static string Recorta(string s, int max) => s.Length <= max ? s : s[..max];
}

/// <summary>Barrido del proceso diario: solo dice en que empresas hay encargos en curso. El trabajo corre en el contexto de cada una.</summary>
public interface IPtEmpresas
{
    Task<IReadOnlyList<Guid>> ConEncargosEnCursoAsync(CancellationToken ct = default);
}

public sealed class PtEmpresas(IApplicationDbContext db) : IPtEmpresas
{
    public async Task<IReadOnlyList<Guid>> ConEncargosEnCursoAsync(CancellationToken ct = default)
        => await db.PtEncargos.IgnoreQueryFilters().Where(e => PtDisparador.EnCurso.Contains(e.Estado) || e.Estado == PtEncargoEstado.Cerrado).Select(e => e.TenantId).Distinct().ToListAsync(ct);
}

/// <summary>Efecto de un cambio de fechas sobre las tareas ya creadas.</summary>
internal static class PtTareas
{
    public static Notification Aviso(PtEncargo e, Guid para, string titulo, string texto) => new()
    {
        TenantId = e.TenantId,
        RecipientTenantUserId = para,
        Kind = NotificationKind.General,
        Title = titulo,
        Body = PtTexto.UnPunto(texto),
        LinkRoute = $"pt-encargos?id={e.Id}",
        ActorName = "Precios de Transferencia",
    };

    /// <summary>Las tareas abiertas siguen el vencimiento de su obligacion. No guarda. Devuelve cuantas movio.</summary>
    public static async Task<int> SeguirVencimientosAsync(IApplicationDbContext db, IReadOnlyCollection<PtEncargo> encargos, CancellationToken ct)
    {
        var vence = new Dictionary<Guid, DateOnly>();
        foreach (var e in encargos)
        {
            foreach (var p in e.Programaciones.Where(p => p.TaskItemId is not null))
            {
                if (e.Obligaciones.FirstOrDefault(o => o.Obligacion == p.Obligacion && o.Aplica)?.Vence is DateOnly v) { vence[p.TaskItemId!.Value] = v; }
            }
        }
        if (vence.Count == 0) { return 0; }
        var ids = vence.Keys.ToList();
        var n = 0;
        foreach (var t in await db.TaskItems.Where(t => ids.Contains(t.Id) && t.Status != TaskItemStatus.Done && t.Status != TaskItemStatus.Closed).ToListAsync(ct))
        {
            var debe = PtZona.Fin(vence[t.Id]);
            if (t.DueDate == debe) { continue; }
            t.DueDate = debe;
            db.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = t.TenantId,
                TaskItemId = t.Id,
                Type = TaskActivityType.Action,
                ActorName = "Precios de Transferencia",
                Text = $"cambi\u00f3 el vencimiento al {vence[t.Id]:dd/MM/yyyy}: cambi\u00f3 el de la obligaci\u00f3n",
            });
            n++;
        }
        return n;
    }
}
