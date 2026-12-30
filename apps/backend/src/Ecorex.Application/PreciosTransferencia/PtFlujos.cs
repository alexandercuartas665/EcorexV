using Ecorex.Application.Common;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Lleva los flujos de un encargo a donde dicen sus insumos (ADR-0269). Mira el estado guardado, no la accion que lo cambio: repetirlo
/// no hace nada, y una tarea que nace cuando los insumos ya estan aprobados avanza sola hasta su primer paso de trabajo.
/// </summary>
public interface IPtFlujos
{
    /// <summary>
    /// Guarda lo pendiente del contexto y mueve los flujos en una sola transaccion. Devuelve el error, o null si todo quedo.
    /// </summary>
    /// <param name="devolverArr">Motivo para regresar a C-ARR los flujos que ya la pasaron; null = solo avanzar.</param>
    /// <param name="devolverEmi">Motivo para regresar a C-EMI los flujos que ya la pasaron.</param>
    /// <param name="devolverAm">Motivo para regresar a C-AM el flujo del informe maestro.</param>
    Task<string?> GuardarYMoverAsync(Guid encargoId, Guid? actor, string? devolverArr = null, CancellationToken ct = default, string? devolverEmi = null, string? devolverAm = null);
}

public sealed class PtFlujos(IApplicationDbContext db, IWorkflowEngine motor) : IPtFlujos
{
    public const string Insumos = "Insumos";
    public const string CArr = "C_ARR";
    public const string CEmi = "C_EMI";
    public const string CAm = "C_AM";
    public const string Presentar = "Presentar";
    public const string Aprobado = "Aprobado";

    public async Task<string?> GuardarYMoverAsync(Guid encargoId, Guid? actor, string? devolverArr = null, CancellationToken ct = default, string? devolverEmi = null, string? devolverAm = null)
    {
        // Los avisos de llegada a un paso leen en otra conexion: salen despues de confirmar.
        motor.BeginDeferNotifications();
        try
        {
            await using (var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct))
            {
                await db.SaveChangesAsync(ct);
                if (await MoverAsync(encargoId, actor, devolverArr, devolverEmi, devolverAm, ct) is string error)
                {
                    if (tx is not null) { await tx.RollbackAsync(ct); }
                    motor.DiscardDeferredNotifications();
                    db.SoltarRastreo();
                    return error;
                }
                if (tx is not null) { await tx.CommitAsync(ct); }
            }
        }
        catch
        {
            motor.DiscardDeferredNotifications();
            throw;
        }
        await motor.FlushDeferredNotificationsAsync(ct);
        return null;
    }

    private async Task<string?> MoverAsync(Guid encargoId, Guid? actor, string? devolverArr, string? devolverEmi, string? devolverAm, CancellationToken ct)
    {
        PtEncargoEstado[] vivos = [.. PtDisparador.EnCurso, PtEncargoEstado.Entregado];
        var estado = await db.PtEncargos.AsNoTracking().Where(e => e.Id == encargoId).Select(e => e.Estado).FirstAsync(ct);
        // Con C-EMI aprobada, los pasos de elaboracion que nadie cerro en la tarea ya estan hechos.
        var emitida = estado is PtEncargoEstado.EmisionAprobada or PtEncargoEstado.Entregado;
        var tareas = await (from p in db.PtEncargoProgramaciones.AsNoTracking()
                            where p.EncargoId == encargoId && p.TaskItemId != null && vivos.Contains(p.Encargo!.Estado)
                            join o in db.PtEncargoObligaciones.AsNoTracking() on new { p.EncargoId, p.Obligacion } equals new { o.EncargoId, o.Obligacion }
                            where o.Exigida || o.Contratada
                            join i in db.WorkflowInstances.AsNoTracking() on p.TaskItemId equals i.TaskItemId
                            where i.Status == WorkflowInstanceStatus.Running
                            orderby p.Obligacion
                            select new { Instancia = i.Id, p.TaskNumber, p.Obligacion, o.Estado }).ToListAsync(ct);
        if (tareas.Count == 0) { return null; }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        foreach (var t in tareas)
        {
            async Task<WorkflowResult<WorkflowInstanceDto>?> RutaAsync(Guid nodo, Guid paso, string nota)
                => await db.WorkflowEdges.AsNoTracking().Where(a => a.SourceNodeId == nodo && a.Name == Aprobado).Select(a => (Guid?)a.TargetNodeId).FirstOrDefaultAsync(ct) is Guid d
                    ? await motor.ChooseGatewayRouteAsync(t.Instancia, paso, d, actor, nota, null, ct) : null;

            // El tope corta si alguien edito el flujo y dejo un ciclo.
            for (var i = 0; i < 10; i++)
            {
                var paso = await db.WorkflowStepHistories.AsNoTracking().Where(s => s.InstanceId == t.Instancia && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
                    .OrderBy(s => s.CreatedAt).Select(s => new { s.Id, s.NodeId, s.Node!.BpmnElementId }).FirstOrDefaultAsync(ct);
                if (paso is null) { break; }
                WorkflowResult<WorkflowInstanceDto>? r;
                if (devolverArr is not null)
                {
                    if (t.Obligacion is PtObligacion.IM or PtObligacion.CBC || paso.BpmnElementId is Insumos or CArr) { break; }
                    r = await motor.RestartInstanceAsync(t.Instancia, CArr, null, actor, devolverArr, ct);
                }
                else if (devolverEmi is not null)
                {
                    if (t.Obligacion == PtObligacion.CBC || paso.BpmnElementId != Presentar) { break; }
                    r = await motor.RestartInstanceAsync(t.Instancia, CEmi, null, actor, devolverEmi, ct);
                }
                else if (devolverAm is not null)
                {
                    if (t.Obligacion != PtObligacion.IM || paso.BpmnElementId is Insumos or CAm) { break; }
                    r = await motor.RestartInstanceAsync(t.Instancia, CAm, null, actor, devolverAm, ct);
                }
                else if (paso.BpmnElementId == Insumos && ins.Completos) { r = await motor.CompleteStepAsync(t.Instancia, paso.Id, actor, null, "Insumos del cliente completos y aceptados", null, ct); }
                else if (paso.BpmnElementId == CArr && ins.ArrAprobada)
                {
                    r = await RutaAsync(paso.NodeId, paso.Id, "C-ARR aprobada en la ficha del encargo");
                }
                else if (paso.BpmnElementId == CAm)
                {
                    if (!ins.AmAprobada) { break; }
                    r = await RutaAsync(paso.NodeId, paso.Id, "C-AM aprobada en la ficha del encargo");
                }
                else if (paso.BpmnElementId == CEmi && emitida) { r = await RutaAsync(paso.NodeId, paso.Id, "C-EMI aprobada en la ficha del encargo"); }
                else if (paso.BpmnElementId == Presentar)
                {
                    if (!PtEncargoTextos.Lista(t.Estado)) { break; }
                    r = await motor.CompleteStepAsync(t.Instancia, paso.Id, actor, null, "Acuse cargado por el cliente en su portal", null, ct);
                }
                else if (emitida && paso.BpmnElementId is not (Insumos or CArr)) { r = await motor.CompleteStepAsync(t.Instancia, paso.Id, actor, null, "Terminado: la emisi\u00f3n (C-EMI) est\u00e1 aprobada", null, ct); }
                else { break; }
                if (r is null) { break; }
                if (r.Status is not (WorkflowEngineStatus.Ok or WorkflowEngineStatus.StuckDetected)) { return $"No se pudo mover la tarea {t.TaskNumber}: {r.Error}"; }
            }
        }
        return null;
    }
}
