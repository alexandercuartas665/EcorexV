using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Opciones del ano sobre el manejo del encargo, por validar con la firma.</summary>
/// <param name="GerenteSuspende">El gerente tambien suspende y reanuda. Cancelar y deshacer siguen siendo del socio.</param>
/// <param name="DiasDeshacer">Dias para deshacer una cancelacion. 0: no se deshace.</param>
/// <param name="DiasRecordatorio">Dias que deben pasar entre dos recordatorios manuales al cliente. 0: sin espera.</param>
public sealed record PtOpcionesManejo(bool GerenteSuspende = false, int DiasDeshacer = 30, int DiasRecordatorio = 0)
{
    public static PtOpcionesManejo De(PtParametroAnio p) => new(p.GerenteSuspende ?? false, p.DiasDeshacer ?? 30, p.DiasRecordatorio ?? 0);
}

/// <summary>Un encargo suspendido o cancelado: desde cuando, por que y a que estado vuelve.</summary>
public sealed record PtLateralDto(PtEncargoEstado Estado, PtEncargoEstado Previo, string Motivo, string Por, DateTimeOffset En, DateOnly? DeshacerHasta);

/// <summary>Obligacion que ya vencio sin presentarse. Exposicion null: no hay una tarifa para ella en la calculadora.</summary>
public sealed record PtVencidaDto(PtObligacion Obligacion, DateOnly Vence, int Dias, decimal? Exposicion, string? Limite);

/// <summary>Lo que se afecta al suspender, reanudar o cancelar, contado antes de decidir.</summary>
public sealed record PtImpactoLateralDto(int Programaciones, int Tareas, int Invitaciones, DateOnly? Vence, IReadOnlyList<PtVencidaDto> Vencidas, IReadOnlyList<string> Atrasadas);

/// <summary>Ultimo recordatorio manual al cliente y por que no se puede mandar otro; null si se puede.</summary>
public sealed record PtRecordatorioDto(DateTimeOffset? Ultimo, string? NoPuede);

/// <summary>Un punto de control en el panel del encargo.</summary>
public sealed record PtPuntoDto(string Codigo, string Nombre, string Estado, string Motivo, bool Ok, bool NoAplica = false);

/// <summary>Pulso del encargo: todo sale de datos del sistema.</summary>
/// <param name="Limite">Fin del dia en que vence, en UTC. Null: ya se presento o no hay vencimiento.</param>
public sealed record PtPulsoDto(DateOnly? Vence, int DiasHabiles, int Dias, DateTimeOffset? Limite, DateTimeOffset Ahora, int Avance, int Aceptados, int Formularios, int Archivos, bool Presentado, IReadOnlyList<PtPuntoDto> Puntos);

public partial interface IPtEncargosService
{
    Task<PtPulsoDto?> PulsoAsync(Guid id, CancellationToken ct = default);
    Task<PtImpactoLateralDto?> ImpactoLateralAsync(Guid id, CancellationToken ct = default);
    /// <summary>Pausa el encargo sin borrar nada (RN-PT-100). El vencimiento legal sigue corriendo.</summary>
    Task<PtResult> SuspenderAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
    /// <summary>Vuelve al estado que tenia (RN-PT-101). Lo atrasado queda por revisar, no sale en rafaga.</summary>
    Task<PtResult> ReanudarAsync(Guid id, long version, string? decision, CancellationToken ct = default);
    /// <summary>Cancela el encargo (RN-PT-102): cierra sus tareas y anula las invitaciones sin usar.</summary>
    Task<PtResult> CancelarEncargoAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
    /// <summary>Deshace la cancelacion dentro del plazo del ano (RN-PT-103). Una tarea cerrada no se reabre: sale una nueva.</summary>
    Task<PtResult> DeshacerCancelacionAsync(Guid id, long version, CancellationToken ct = default);
    Task<PtRecordatorioDto?> RecordatorioAsync(Guid id, CancellationToken ct = default);
    /// <summary>Recuerda al cliente, a mano, lo que le falta por entregar.</summary>
    Task<PtResult> RecordarClienteAsync(Guid id, long version, CancellationToken ct = default);
}

/// <summary>Pulso del encargo, suspension, cancelacion y recordatorio manual (RN-PT-24 y 100 a 103).</summary>
public sealed partial class PtEncargosService
{
    // ============================================== Pulso ==============================================

    public async Task<PtPulsoDto?> PulsoAsync(Guid id, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null) { return null; }
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null || await PtInsumos.CargarAsync(db, id, false, ct) is not { } ins || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return null; }
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == id && (o.Exigida || o.Contratada)).ToListAsync(ct);
        var (hoy, ahora) = (reloj.Hoy(), reloj.Ahora());
        var presentado = os.Count > 0 && os.All(o => PtEncargoTextos.Lista(o.Estado));
        var vence = os.Where(o => presentado || !PtEncargoTextos.Lista(o.Estado)).Min(o => o.Vence);
        var aplican = ins.Formularios.Where(f => f.Aplica).ToList();
        var archivosRi = (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.MovidoAArchivoId == null).ToListAsync(ct)).Where(a => !PtEmisionReglas.Interno(a)).Select(a => a.Numero).Distinct().Count();
        var arr = ins.Arr.Count > 0 && ins.Arr[^1].Accion == PtCompuertaAccion.Aprobada;
        var im = os.Any(o => o.Obligacion == PtObligacion.IM);
        var consultas = await db.PtConsultasExternas.AsNoTracking().Where(c => c.EncargoId == id).Select(c => c.Estado).ToListAsync(ct);
        // Una version nueva vuelve a pedir C-EMI: lo ya publicado solo cuenta mientras el encargo siga entregado.
        var (pedidas, emi) = (consultas.Count(c => c == PtConsultaEstado.Pedida), e.EmisionHuellaJson is not null || ((e.EstadoPrevio ?? e.Estado) >= PtEncargoEstado.Entregado && await db.PtPublicaciones.AsNoTracking().AnyAsync(p => p.EncargoId == id, ct)));
        static string Por(PtCompuertaEvento x) => $"La aprob\u00f3 {x.UserNombre} el {PtZona.Local(x.Fecha):dd/MM/yyyy}";
        string FaltaF() => aplican.Where(f => f.Estado != PtFormEstado.Aceptado).Select(f => f.Clave.ToString()).ToList() is { Count: > 0 } f ? $"Falta aceptar {string.Join(", ", f)}" : "Falta la aprobaci\u00f3n del socio";
        var estado = e.EstadoPrevio ?? e.Estado;
        return new PtPulsoDto(vence, vence is DateOnly v ? PtCalendario.HabilesEntre(hoy, v, reglas.Festivos) : 0, vence is DateOnly w ? w.DayNumber - hoy.DayNumber : 0,
            vence is DateOnly z && !presentado ? PtZona.Fin(z) : null, ahora, presentado ? 100 : Avance(estado), aplican.Count(f => f.Estado == PtFormEstado.Aceptado), aplican.Count, archivosRi, presentado,
            [
                new("C-ARR", "Insumos completos", arr ? "Aprobada" : "Pendiente", arr ? Por(ins.Arr[^1]) : FaltaF(), arr),
                new("C-AM", "Insumos del grupo", !im ? "No aplica" : ins.AmAprobada ? "Aprobada" : "Pendiente", !im ? "El encargo no lleva informe maestro" : ins.AmAprobada ? Por(ins.Am[^1]) : "Falta la aprobaci\u00f3n del socio", ins.AmAprobada, !im),
                new("C-EXT", "Consulta externa", consultas.Count == 0 ? "No aplica" : pedidas > 0 ? "Por decidir" : "Decidida", consultas.Count == 0 ? "No se ha pedido ninguna consulta" : pedidas > 0 ? $"{pedidas} consulta(s) sin decidir" : $"{consultas.Count} consulta(s) decidida(s)", pedidas == 0, consultas.Count == 0),
                new("C-EMI", "Emisi\u00f3n", emi ? "Aprobada" : "Pendiente", emi ? "El socio aprob\u00f3 la emisi\u00f3n" : "Falta la aprobaci\u00f3n del socio", emi),
            ]);
    }

    /// <summary>Etapas recorridas hasta la entrega, en porcentaje.</summary>
    internal static int Avance(PtEncargoEstado estado)
    {
        var cadena = Enum.GetValues<PtEncargoEstado>().Where(x => x <= PtEncargoEstado.Entregado).Order().ToList();
        return estado >= PtEncargoEstado.Entregado ? 100 : cadena.IndexOf(estado) * 100 / (cadena.Count - 1);
    }

    // ============================================== Suspender y cancelar ==============================================

    private static PtLateralDto? Lateral(PtEncargo e, PtReglas r) => e.EstadoPrevio is not PtEncargoEstado previo || e.LateralEn is not DateTimeOffset en ? null
        : new(e.Estado, previo, e.LateralMotivo ?? "", e.LateralPor ?? "", en, e.Estado == PtEncargoEstado.Cancelado && r.Manejo.DiasDeshacer > 0 ? PtZona.Local(en).AddDays(r.Manejo.DiasDeshacer) : null);

    public async Task<PtImpactoLateralDto?> ImpactoLateralAsync(Guid id, CancellationToken ct = default)
        => (await YoAsync(ct)).Rol is null || await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas
            ? null : await ImpactoAsync(e, reglas, ct);

    private async Task<PtImpactoLateralDto> ImpactoAsync(PtEncargo e, PtReglas reglas, CancellationToken ct)
    {
        var hoy = reloj.Hoy();
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == e.Id && (o.Exigida || o.Contratada)).ToListAsync(ct);
        var ps = await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.EncargoId == e.Id).ToListAsync(ct);
        var ids = ps.Select(p => p.TaskItemId).OfType<Guid>().ToList();
        var tareas = await db.TaskItems.AsNoTracking().CountAsync(t => ids.Contains(t.Id) && t.Status != TaskItemStatus.Closed, ct);
        var ops = await db.PtEncargoOperaciones.AsNoTracking().Where(o => o.EncargoId == e.Id).Select(o => new { o.Tipo, o.Monto, o.Principal }).ToListAsync(ct);
        var total = PtSanciones.Base(ops.Select(o => (o.Tipo, o.Monto, o.Principal)));
        var vencidas = os.Where(o => o.Estado == PtObligacionEstado.Pendiente && o.Vence < hoy).OrderBy(o => o.Vence).ThenBy(o => o.Obligacion).Select(o =>
        {
            var v = o.Vence!.Value;
            var s = o.Obligacion == PtObligacion.CBC ? null : PtSanciones.Calcular(reglas, PtSanciones.De(o.Obligacion == PtObligacion.DI ? "B1" : "A1"), total, total, v, hoy, false);
            return new PtVencidaDto(o.Obligacion, v, hoy.DayNumber - v.DayNumber, s?.Valor, s?.Limite);
        }).ToList();
        return new PtImpactoLateralDto(ps.Count(p => Espera(p, os)), tareas, await Sueltas(e.Id).CountAsync(ct), os.Where(o => o.Estado == PtObligacionEstado.Pendiente).Min(o => o.Vence), vencidas,
            ps.Where(p => Espera(p, os) && Atrasada(p, os, hoy)).Select(p => PtObligaciones.Flujo(p.Obligacion)).ToList());
    }

    /// <summary>Programacion viva que aun no crea su tarea.</summary>
    private static bool Espera(PtEncargoProgramacion p, IEnumerable<PtEncargoObligacion> os) => p is { Activa: true, TaskItemId: null, OmitidaEn: null } && os.Any(o => o.Obligacion == p.Obligacion && o.Vence is not null);
    private static bool Atrasada(PtEncargoProgramacion p, IEnumerable<PtEncargoObligacion> os, DateOnly hoy) => os.First(o => o.Obligacion == p.Obligacion).Vence!.Value.AddDays(-p.DiasAntes) <= hoy;
    /// <summary>Invitaciones de este encargo que nadie ha usado.</summary>
    private IQueryable<PtInvitacion> Sueltas(Guid id) => db.PtInvitaciones.Where(i => i.EncargoId == id && i.AnuladaEn == null && i.AccesoId == null);

    private async Task<string?> NoManejaAsync(PtEncargo e, PtReglas r, PtYoDto yo, string que, CancellationToken ct)
        => r.Manejo.GerenteSuspende && yo.Rol == PtRol.Gerente ? null : await NoSocioAsync(e, yo, que, ct);

    /// <summary>Carga, comprueba quien decide y guarda en un solo paso. <paramref name="cambiar"/> devuelve el error o la linea de la bitacora.</summary>
    private async Task<(PtResult R, PtYoDto Yo)> LateralAsync(Guid id, long version, bool deSocio, string que, Func<PtEncargo, PtReglas, PtYoDto, Task<Cambio>> cambiar, CancellationToken ct)
    {
        var yo = await YoAsync(ct);
        db.SoltarRastreo();
        if (yo.Rol is null || await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return (PtResult.Mal("Encargo no encontrado."), yo); }
        if ((await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return (PtResult.Mal(SinAprobar(e.AnioGravable)), yo); }
        if ((deSocio ? await NoSocioAsync(e, yo, que, ct) : await NoManejaAsync(e, reglas, yo, que, ct)) is string no) { return (PtResult.Mal(no), yo); }
        if (e.Version != version) { return (PtResult.Mal(Recargar), yo); }
        if (e.Derivado is not null) { return (PtResult.Mal("Una correcci\u00f3n o un requerimiento no se suspende: lo cancela el socio en \"Despu\u00e9s de presentar\""), yo); }
        var c = await cambiar(e, reglas, yo);
        if (c.Error is not null) { return (PtResult.Mal(c.Error), yo); }
        PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), c.Texto!);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.SoltarRastreo(); return (PtResult.Mal(Recargar), yo); }
        return (PtResult.Bien(c.Texto!), yo);
    }

    private void Aparte(PtEncargo e, PtEncargoEstado estado, string motivo, PtYoDto yo)
        => (e.EstadoPrevio, e.Estado, e.LateralMotivo, e.LateralPor, e.LateralEn) = (e.EstadoPrevio ?? e.Estado, estado, motivo, yo.Nombre, reloj.Ahora());

    private static PtEncargoEstado Vuelve(PtEncargo e)
    {
        var previo = e.EstadoPrevio!.Value;
        (e.Estado, e.EstadoPrevio, e.LateralMotivo, e.LateralPor, e.LateralEn) = (previo, null, null, null, null);
        return previo;
    }

    private int DiasDesde(DateTimeOffset en) => reloj.Hoy().DayNumber - PtZona.Local(en).DayNumber;

    public async Task<PtResult> SuspenderAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
        => (await LateralAsync(id, version, false, "lo suspende", async (e, reglas, yo) =>
        {
            if (!PtDisparador.EnCurso.Contains(e.Estado)) { return Cambio.Mal(e.Estado == PtEncargoEstado.Borrador ? "El encargo est\u00e1 en Borrador: no hay nada que suspender" : $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: no se suspende"); }
            if (Clip(motivo, 500) is not string m) { return Cambio.Mal("Escriba el motivo"); }
            var i = await ImpactoAsync(e, reglas, ct);
            Aparte(e, PtEncargoEstado.Suspendido, m, yo);
            return Cambio.Con($"Encargo suspendido (RN-PT-100): {m}. {i.Programaciones} programaci\u00f3n(es) en pausa y {i.Tareas} tarea(s) sin poder avanzar. El vencimiento legal sigue corriendo");
        }, ct)).R;

    public async Task<PtResult> ReanudarAsync(Guid id, long version, string? decision, CancellationToken ct = default)
        => (await LateralAsync(id, version, false, "lo reanuda", async (e, reglas, yo) =>
        {
            if (e.Estado != PtEncargoEstado.Suspendido || e.LateralEn is not DateTimeOffset desde) { return Cambio.Mal("El encargo no est\u00e1 suspendido"); }
            var i = await ImpactoAsync(e, reglas, ct);
            var d = Clip(decision, 500);
            if (i.Vencidas.Count > 0 && d is null) { return Cambio.Mal("Escriba la decisi\u00f3n sobre las obligaciones que vencieron con el encargo suspendido"); }
            var previo = Vuelve(e);
            var n = await PorRevisarAsync(e.Id, ct);
            if (n > 0) { AvisarA(e, [e.GerenteId], $"{e.Codigo}: {n} flujo(s) por revisar", "Debieron salir con el encargo suspendido. Decida uno por uno si se dispara o se omite."); }
            var vencido = i.Vencidas.Count == 0 ? "" : $". Ya hab\u00edan vencido: {string.Join("; ", i.Vencidas.Select(Vencida))}. Decisi\u00f3n: {d}";
            return Cambio.Con($"Encargo reanudado (RN-PT-101) tras {DiasDesde(desde)} d\u00eda(s); vuelve a \"{PtEncargoTextos.Estado(previo)}\". {(n == 0 ? "No hay programaciones atrasadas" : $"{n} programaci\u00f3n(es) atrasada(s) quedan por revisar, una por una")}{vencido}");
        }, ct)).R;

    private static string Vencida(PtVencidaDto v) => $"{PtObligaciones.Corto(v.Obligacion)} el {v.Vence:dd/MM/yyyy}, {v.Dias} d\u00eda(s){(v.Exposicion is decimal x ? $", exposici\u00f3n estimada {PtEmisionReglas.Pesos(x)}" : "")}";

    /// <summary>Lo que debio salir mientras el encargo estuvo quieto no sale solo: decide una persona.</summary>
    private async Task<int> PorRevisarAsync(Guid id, CancellationToken ct)
    {
        var (hoy, ahora, n) = (reloj.Hoy(), reloj.Ahora(), 0);
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == id && (o.Exigida || o.Contratada)).ToListAsync(ct);
        foreach (var p in await db.PtEncargoProgramaciones.Where(p => p.EncargoId == id).ToListAsync(ct))
        {
            if (!Espera(p, os) || p.PorRevisarEn is not null || !Atrasada(p, os, hoy)) { continue; }
            p.PorRevisarEn = ahora;
            n++;
        }
        return n;
    }

    public async Task<PtResult> CancelarEncargoAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        var (r, yo) = await LateralAsync(id, version, true, "lo cancela", async (e, reglas, quien) =>
        {
            if (e.Estado != PtEncargoEstado.Suspendido && !PtDisparador.EnCurso.Contains(e.Estado)) { return Cambio.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: no se cancela"); }
            if (await db.PtPublicaciones.AnyAsync(p => p.EncargoId == id, ct)) { return Cambio.Mal("Ya tiene entregables publicados: no se cancela"); }
            if (Clip(motivo, 500) is not string m) { return Cambio.Mal("Escriba el motivo"); }
            var i = await ImpactoAsync(e, reglas, ct);
            foreach (var x in await Sueltas(id).ToListAsync(ct)) { x.AnuladaEn = reloj.Ahora(); }
            Aparte(e, PtEncargoEstado.Cancelado, m, quien);
            return Cambio.Con($"Encargo cancelado (RN-PT-102): {m}. {i.Programaciones} programaci\u00f3n(es) detenidas, {i.Tareas} tarea(s) por cerrar y {i.Invitaciones} invitaci\u00f3n(es) sin usar anuladas"
                + (reglas.Manejo.DiasDeshacer > 0 ? $". Se puede deshacer durante {reglas.Manejo.DiasDeshacer} d\u00edas" : ""));
        }, ct);
        if (!r.Ok) { return r; }
        // Con el encargo ya cancelado el guarda deja cerrar las tareas; si una falla, se cierra en el tablero.
        var fallas = new List<string>();
        foreach (var p in await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.EncargoId == id && p.TaskItemId != null).Select(p => new { p.TaskItemId, p.TaskNumber }).ToListAsync(ct))
        {
            if (await disparador.CerrarTareaAsync(p.TaskItemId!.Value, "Encargo cancelado", yo, ct) is string falla) { fallas.Add($"{p.TaskNumber}: {falla}"); }
        }
        return fallas.Count == 0 ? r : PtResult.Bien($"{r.Mensaje}. Tareas que siguen abiertas: {string.Join("; ", fallas)}");
    }

    public async Task<PtResult> DeshacerCancelacionAsync(Guid id, long version, CancellationToken ct = default)
        => (await LateralAsync(id, version, true, "deshace una cancelaci\u00f3n", async (e, reglas, yo) =>
        {
            if (Lateral(e, reglas) is not { Estado: PtEncargoEstado.Cancelado } l) { return Cambio.Mal("El encargo no tiene una cancelaci\u00f3n que deshacer"); }
            if (l.DeshacerHasta is not DateOnly hasta || reloj.Hoy() > hasta) { return Cambio.Mal($"Pasaron {DiasDesde(l.En)} d\u00edas: ya no se puede deshacer. Abra un encargo nuevo con \"Copiar configuraci\u00f3n a otro a\u00f1o\" o desde Encargos"); }
            var previo = Vuelve(e);
            var abiertas = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == id && o.Estado == PtObligacionEstado.Pendiente).Select(o => o.Obligacion).ToListAsync(ct);
            var cerradas = new List<string>();
            foreach (var p in await db.PtEncargoProgramaciones.Where(p => p.EncargoId == id && p.TaskItemId != null).ToListAsync(ct))
            {
                if (!abiertas.Contains(p.Obligacion) || !await db.TaskItems.AsNoTracking().AnyAsync(t => t.Id == p.TaskItemId && t.Status == TaskItemStatus.Closed, ct)) { continue; }
                cerradas.Add($"{p.TaskNumber} ({PtObligaciones.Flujo(p.Obligacion)})");
                (p.TaskItemId, p.TaskNumber, p.DisparadaEn, p.LeTocaba, p.ReservadaEn, p.PorRevisarEn) = (null, null, null, null, null, reloj.Ahora());
            }
            var atrasadas = await PorRevisarAsync(id, ct);
            if (cerradas.Count + atrasadas > 0) { AvisarA(e, [e.GerenteId], $"{e.Codigo}: flujos por revisar", "Se deshizo la cancelaci\u00f3n. Decida uno por uno si el flujo se dispara o se omite."); }
            return Cambio.Con($"Cancelaci\u00f3n deshecha (RN-PT-103) a los {DiasDesde(l.En)} d\u00eda(s); vuelve a \"{PtEncargoTextos.Estado(previo)}\""
                + (cerradas.Count == 0 ? "" : $". {(cerradas.Count == 1 ? "La tarea cerrada no se reabre" : "Las tareas cerradas no se reabren")}: {string.Join(", ", cerradas)}. Al disparar su flujo sale una tarea nueva")
                + (atrasadas == 0 ? "" : $". {atrasadas} programaci\u00f3n(es) atrasada(s) quedan por revisar")
                + ". Las invitaciones anuladas no vuelven: hay que invitar de nuevo");
        }, ct)).R;

    // ============================================== Recordatorio manual ==============================================

    private async Task<(DateTimeOffset? Ultimo, string? NoPuede, List<PtForm> Faltan, List<PtAcceso> Personas)> PorRecordarAsync(PtEncargo e, PtReglas reglas, CancellationToken ct)
    {
        var ultimo = await db.PtEncargoAvisos.AsNoTracking().Where(a => a.EncargoId == e.Id && a.Tipo == PtAvisoTipo.Manual).MaxAsync(a => (DateTimeOffset?)a.EnviadoEn, ct);
        var faltan = (await PtInsumos.CargarAsync(db, e.Id, false, ct))!.Formularios.Where(f => f.Aplica && f.Estado is PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto).Select(f => f.Clave).ToList();
        var personas = (await PtAvisosCliente.PersonasAsync(db, e.ClienteId, reloj.Hoy(), ct)).Where(a => faltan.Any(k => PtFormulariosService.Asignado(a, e.Id, k))).ToList();
        var no = e.Estado == PtEncargoEstado.Borrador ? "Active primero el encargo"
            : PtEncargoTextos.SoloLectura(e.Estado) ? $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}"
            : faltan.Count == 0 ? "El cliente ya entreg\u00f3 todos sus formularios"
            : personas.Count == 0 ? "Nadie del cliente tiene acceso a los formularios que faltan"
            : ultimo is DateTimeOffset u && PtZona.Local(u).AddDays(reglas.Manejo.DiasRecordatorio) is var desde && desde > reloj.Hoy() ? $"El \u00faltimo sali\u00f3 el {PtZona.Local(u):dd/MM/yyyy}: el siguiente se puede enviar desde el {desde:dd/MM/yyyy}" : null;
        return (ultimo, no, faltan, personas);
    }

    public async Task<PtRecordatorioDto?> RecordatorioAsync(Guid id, CancellationToken ct = default)
    {
        if (!Puede(await YoAsync(ct), Gestion) || await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return null; }
        var x = await PorRecordarAsync(e, reglas, ct);
        return new PtRecordatorioDto(x.Ultimo, x.NoPuede);
    }

    public async Task<PtResult> RecordarClienteAsync(Guid id, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion)) { return PtResult.Mal($"Solo el gerente o el socio env\u00edan un recordatorio al cliente. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        db.SoltarRastreo();
        if (await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        var (_, no, faltan, personas) = await PorRecordarAsync(e, reglas, ct);
        if (no is not null) { return PtResult.Mal(no); }
        var (hoy, ahora) = (reloj.Hoy(), reloj.Ahora());
        var orden = await db.PtEncargoAvisos.CountAsync(a => a.EncargoId == id && a.Tipo == PtAvisoTipo.Manual && a.Referencia == hoy, ct);
        db.PtEncargoAvisos.Add(new PtEncargoAviso { TenantId = e.TenantId, EncargoId = id, Tipo = PtAvisoTipo.Manual, Referencia = hoy, Dias = orden, EnviadoEn = ahora });
        PtAvisosCliente.Avisar(db, e, personas, null, $"La firma le recuerda su informaci\u00f3n del a\u00f1o gravable {e.AnioGravable}",
            $"Tiene formularios por entregar.{(e.LimiteInsumos is DateOnly l ? $" La fecha l\u00edmite {(l < hoy ? "fue" : "es")} el {l:dd/MM/yyyy}." : "")} Entre a su portal para ver cu\u00e1les.", ahora);
        PtRecalculo.Anotar(db, e, yo, ahora, $"Recordatorio enviado al cliente por {yo.Nombre}: faltan {string.Join(", ", faltan)}. Para {string.Join(", ", personas.Select(p => p.TenantUser!.PlatformUser?.DisplayName ?? p.TenantUser.Email))}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.SoltarRastreo(); return PtResult.Mal(Recargar); }
        return PtResult.Bien($"Recordatorio enviado a {personas.Count} persona(s) del cliente: lo ven en su portal");
    }
}
