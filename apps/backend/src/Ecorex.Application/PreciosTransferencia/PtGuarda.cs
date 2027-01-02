using System.Collections.Concurrent;
using System.Threading.Channels;
using Ecorex.Application.Common;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Impide que una tarea de Precios de Transferencia avance sin lo que exige su compuerta (ADR-0267 y ADR-0269). Decide con el
/// estado guardado del encargo, venga el avance del tablero, de la bandeja, de un agente o del propio modulo.
/// </summary>
public sealed class PtAdvanceGuard(IApplicationDbContext db, PtIntentos intentos) : ITaskAdvanceGuard
{
    private const string Mueve = "La tarjeta la mueve el flujo: complete el paso o devu\u00e9lvalo desde la tarea";

    private sealed record Tarea(Guid EncargoId, PtEncargoEstado Estado, PtObligacion Obligacion, bool Aplica, string? Numero, PtObligacionEstado Obl)
    {
        public bool Emitida => Estado is PtEncargoEstado.EmisionAprobada or PtEncargoEstado.Entregado or PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado;
    }

    public async Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest r, CancellationToken cancellationToken)
    {
        var t = await (from p in db.PtEncargoProgramaciones.AsNoTracking()
                       where p.TaskItemId == r.TaskItemId
                       select new Tarea(p.EncargoId, p.Encargo!.Estado, p.Obligacion,
                           db.PtEncargoObligaciones.Any(o => o.EncargoId == p.EncargoId && o.Obligacion == p.Obligacion && (o.Exigida || o.Contratada)), p.TaskNumber,
                           db.PtEncargoObligaciones.Where(o => o.EncargoId == p.EncargoId && o.Obligacion == p.Obligacion).Select(o => o.Estado).FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken);
        if (t is null) { return TaskAdvanceVerdict.Allow; }

        var cancelada = t.Estado == PtEncargoEstado.Cancelado || !t.Aplica;
        switch (r.Kind)
        {
            case TaskAdvanceKind.ChangeStatus or TaskAdvanceKind.Archive or TaskAdvanceKind.RemoveFromBoard or TaskAdvanceKind.TransferBoard:
                return cancelada || !await EnMarchaAsync(r.TaskItemId, cancellationToken) ? TaskAdvanceVerdict.Allow
                    : TaskAdvanceVerdict.Deny("La tarea sigue un flujo de Precios de Transferencia: se cierra cuando el flujo termina o cuando se cancela el encargo");

            case TaskAdvanceKind.CancelFlow: // el cierre del encargo cancela los suyos; suelto dejaria la obligacion sin quien la mueva
                return cancelada ? TaskAdvanceVerdict.Allow
                    : await NegarAsync(t, r, $"cancelar el flujo de {t.Numero}", "Este flujo lleva una obligaci\u00f3n de Precios de Transferencia: solo se cancela cuando se cancela el encargo o la obligaci\u00f3n deja de aplicar", cancellationToken);

            case TaskAdvanceKind.MoveColumn:
                if (cancelada || !await EnMarchaAsync(r.TaskItemId, cancellationToken)) { return TaskAdvanceVerdict.Allow; }
                var motivo = r.ToColumnOrder > r.FromColumnOrder && t.Obligacion != PtObligacion.CBC ? ParaColumna(await InsumosAsync(t, cancellationToken), r.ToColumnOrder.Value, t.Emitida) : null;
                return await NegarAsync(t, r, $"mover {t.Numero} a {await ColumnaAsync(r.ToColumnId, cancellationToken)}", motivo ?? Mueve, cancellationToken);

            case TaskAdvanceKind.CompleteStep or TaskAdvanceKind.ChooseRoute or TaskAdvanceKind.RejectStep or TaskAdvanceKind.ReopenStep or TaskAdvanceKind.RestartFlow:
                if (cancelada) { return TaskAdvanceVerdict.Deny(t.Aplica ? "El encargo fue cancelado: la tarea solo se puede cerrar" : "La obligaci\u00f3n ya no aplica a este encargo: la tarea solo se puede cerrar"); }
                if (t.Estado == PtEncargoEstado.Suspendido) { return TaskAdvanceVerdict.Deny("El encargo est\u00e1 suspendido"); }
                return t.Obligacion == PtObligacion.CBC && r.BpmnElementId != PtFlujos.Presentar ? TaskAdvanceVerdict.Allow : await PasoAsync(t, r, cancellationToken);

            default: return TaskAdvanceVerdict.Allow;
        }
    }

    private async Task<TaskAdvanceVerdict> PasoAsync(Tarea t, TaskAdvanceRequest r, CancellationToken ct)
    {
        var devuelve = r.Kind == TaskAdvanceKind.ChooseRoute && r.TargetBpmnElementId?.StartsWith("Devuelto", StringComparison.Ordinal) == true;
        var ins = await InsumosAsync(t, ct);
        // Antes de C-ARR van la solicitud de insumos y la propia compuerta; todo lo demas es trabajo que ella autoriza.
        static bool Antes(string? nodo) => nodo is null or "Inicio" or PtFlujos.Insumos or PtFlujos.CArr;
        const string Revierta = "C-ARR est\u00e1 aprobada: para volver atr\u00e1s, el socio la revierte en la ficha del encargo";

        if (t.Emitida && r.Kind is TaskAdvanceKind.RestartFlow or TaskAdvanceKind.ReopenStep or TaskAdvanceKind.RejectStep)
        {
            return TaskAdvanceVerdict.Deny("La emisi\u00f3n (C-EMI) est\u00e1 aprobada: para volver atr\u00e1s, el socio la devuelve o el gerente abre una versi\u00f3n nueva en la ficha del encargo");
        }
        if (t.Obligacion == PtObligacion.IM && r is { Kind: TaskAdvanceKind.RestartFlow, TargetBpmnElementId: PtFlujos.CAm })
        {
            return ins.AmAprobada ? TaskAdvanceVerdict.Deny("C-AM est\u00e1 aprobada: para volver atr\u00e1s, el socio la devuelve en la ficha del encargo") : TaskAdvanceVerdict.Allow;
        }
        switch (r.Kind)
        {
            // RN-PT-104 y 105: reabrir un insumo tumba C-ARR y C-EMI a la vez. De Presentar a C-EMI es volver atras, no saltarse C-ARR.
            case TaskAdvanceKind.RestartFlow when r.TargetBpmnElementId == PtFlujos.CEmi && await EnPresentarAsync(r.TaskItemId, ct):
                return TaskAdvanceVerdict.Allow;
            case TaskAdvanceKind.RestartFlow:
                return Antes(r.TargetBpmnElementId) == !ins.ArrAprobada ? TaskAdvanceVerdict.Allow
                    : TaskAdvanceVerdict.Deny(ins.ArrAprobada ? Revierta : "Compuerta C-ARR: " + ins.MotivoArr());
            case TaskAdvanceKind.ReopenStep:
                return Antes(r.BpmnElementId) && ins.ArrAprobada ? TaskAdvanceVerdict.Deny(Revierta) : TaskAdvanceVerdict.Allow;
            case TaskAdvanceKind.RejectStep:
                return ins.ArrAprobada && r.BpmnElementId is "Matriz" or "Analisis" ? TaskAdvanceVerdict.Deny(Revierta) : TaskAdvanceVerdict.Allow;
        }
        if (devuelve) { return TaskAdvanceVerdict.RequireReason("Escriba el motivo de la devoluci\u00f3n: queda en la tarea"); }
        if (r.BpmnElementId == PtFlujos.Presentar)
        {
            return PtEncargoTextos.Lista(t.Obl) ? TaskAdvanceVerdict.Allow : await NegarAsync(t, r, $"completar \"{r.NodeName}\" en {t.Numero}", "Falta el acuse: lo carga el cliente en su portal despu\u00e9s de presentar ante la DIAN", ct);
        }
        var motivo = r.BpmnElementId == PtFlujos.Insumos
            ? ins.Completos ? null : ins.FaltaCliente() ?? $"Faltan aceptar: {string.Join(", ", ins.SinAceptar.Select(f => f.Clave))}. Rev\u00edselos en la ficha del encargo"
            : t.Obligacion == PtObligacion.IM ? ins.AmAprobada ? null : "Compuerta C-AM: falta la aprobaci\u00f3n del socio a los insumos del grupo. Se decide en Maestro y pa\u00eds por pa\u00eds, en la ficha del encargo"
            : ins.MotivoArr() is string arr ? "Compuerta C-ARR: " + arr + (r.BpmnElementId == PtFlujos.CArr && ins.Completos ? ". Se aprueba en la ficha del encargo" : "") : null;
        if (motivo is null && !t.Emitida)
        {
            motivo = r.BpmnElementId switch
            {
                PtFlujos.CEmi => "Compuerta C-EMI: falta la aprobaci\u00f3n del socio. Se decide en Calidad y emisi\u00f3n, en la ficha del encargo",
                "Formato" when !await db.PtPaquetes1125.AnyAsync(p => p.EncargoId == t.EncargoId && p.Estado == PtPaqueteEstado.Generado, ct) => "Falta generar el paquete 1125 en la Matriz de operaciones",
                "Documento" when t.Obligacion == PtObligacion.IL && !await db.PtEncargos.AnyAsync(e => e.Id == t.EncargoId && e.DocumentoHuella != null, ct) => "El informe local no ha llegado a Candidato (RN-PT-86)",
                "Documento" when t.Obligacion == PtObligacion.IM && !await db.PtEncargos.AnyAsync(e => e.Id == t.EncargoId && e.MaestroHuella != null, ct) => "El informe maestro no ha llegado a Candidato (RN-PT-86)",
                _ => null,
            };
        }
        return motivo is null ? TaskAdvanceVerdict.Allow : await NegarAsync(t, r, $"completar \"{r.NodeName}\" en {t.Numero}", motivo, ct);
    }

    /// <summary>Compuerta que exige entrar a cada columna del tablero.</summary>
    private static string? ParaColumna(PtInsumos ins, int columna, bool emitida)
        => (columna >= 2 ? ins.FaltaCliente() : null) ?? (columna >= 3 && ins.MotivoArr() is string arr ? "Compuerta C-ARR: " + arr : null) ?? (columna >= 6 && !emitida ? "Compuerta C-EMI: falta la aprobaci\u00f3n del socio" : null);

    private async Task<PtInsumos> InsumosAsync(Tarea t, CancellationToken ct) => (await PtInsumos.CargarAsync(db, t.EncargoId, false, ct))!;

    private Task<bool> EnMarchaAsync(Guid tarea, CancellationToken ct) => db.WorkflowInstances.AnyAsync(i => i.TaskItemId == tarea && i.Status == WorkflowInstanceStatus.Running, ct);

    private Task<bool> EnPresentarAsync(Guid tarea, CancellationToken ct)
        => db.WorkflowStepHistories.AnyAsync(s => s.Instance!.TaskItemId == tarea && s.IsCurrent && s.Status == WorkflowStepStatus.Pending && s.Node!.BpmnElementId == PtFlujos.Presentar, ct);

    private async Task<string> ColumnaAsync(Guid? id, CancellationToken ct) => await db.TaskBoardColumns.AsNoTracking().Where(c => c.Id == id).Select(c => c.Name).FirstOrDefaultAsync(ct) ?? "otra columna";

    private Task<TaskAdvanceVerdict> NegarAsync(Tarea t, TaskAdvanceRequest r, string intento, string motivo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        intentos.Publicar(new PtIntento(r.TenantId, t.EncargoId, r.ActorTenantUserId, $"Intento bloqueado de {intento}: {motivo}"));
        return Task.FromResult(TaskAdvanceVerdict.Deny(motivo));
    }
}

public sealed record PtIntento(Guid TenantId, Guid EncargoId, Guid? ActorTenantUserId, string Texto);

/// <summary>
/// Intentos bloqueados por el guarda, a la espera de pasar a la bitacora. El guarda no puede escribir: corre dentro de la operacion
/// que acaba de negar. Vive en memoria; si el servicio se cae en ese segundo se pierde la linea, no el bloqueo.
/// </summary>
public sealed class PtIntentos(TimeProvider clock)
{
    private static readonly TimeSpan Repetido = TimeSpan.FromMinutes(1);
    private readonly Channel<PtIntento> _cola = Channel.CreateBounded<PtIntento>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly ConcurrentDictionary<PtIntento, DateTimeOffset> _vistos = new();

    public ChannelReader<PtIntento> Pendientes => _cola.Reader;

    /// <summary>El guarda puede consultarse dos veces por accion: el mismo intento en un minuto se anota una vez.</summary>
    public void Publicar(PtIntento i)
    {
        var ahora = clock.GetUtcNow();
        foreach (var (k, v) in _vistos) { if (ahora - v > Repetido) { _vistos.TryRemove(k, out _); } }
        if (_vistos.TryAdd(i, ahora)) { _cola.Writer.TryWrite(i); }
    }
}

/// <summary>Pasa un intento a la bitacora del encargo. Corre en el contexto de la empresa, fuera de la operacion bloqueada.</summary>
public sealed class PtIntentosBitacora(IApplicationDbContext db, IPtReloj reloj)
{
    public async Task EscribirAsync(PtIntento i, CancellationToken ct = default)
    {
        var quien = await (from u in db.TenantUsers.AsNoTracking()
                           where u.Id == i.ActorTenantUserId
                           select new { u.PlatformUserId, Nombre = u.PlatformUser!.DisplayName ?? u.Email, Rol = db.PtMiembros.Where(m => m.TenantUserId == u.Id).Select(m => (PtRol?)m.Rol).FirstOrDefault() })
            .FirstOrDefaultAsync(ct);
        var yo = quien is null ? new PtYoDto(Guid.Empty, "Sistema", null, false) : new PtYoDto(quien.PlatformUserId, quien.Nombre, quien.Rol, false);
        for (var n = 0; n < 5; n++)
        {
            db.SoltarRastreo();
            if (await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == i.EncargoId, ct) is not { } e) { return; }
            PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), i.Texto);
            try { await db.SaveChangesAsync(ct); return; }
            catch (DbUpdateConcurrencyException) { } // alguien edito el encargo a la vez: se relee
        }
    }
}
