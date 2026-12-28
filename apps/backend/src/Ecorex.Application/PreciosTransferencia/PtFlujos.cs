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
    Task<string?> GuardarYMoverAsync(Guid encargoId, Guid? actor, string? devolverArr = null, CancellationToken ct = default);
}

public sealed class PtFlujos(IApplicationDbContext db, IWorkflowEngine motor) : IPtFlujos
{
    public const string Insumos = "Insumos";
    public const string CArr = "C_ARR";
    public const string Aprobado = "Aprobado";

    public async Task<string?> GuardarYMoverAsync(Guid encargoId, Guid? actor, string? devolverArr = null, CancellationToken ct = default)
    {
        // Los avisos de llegada a un paso leen en otra conexion: salen despues de confirmar.
        motor.BeginDeferNotifications();
        try
        {
            await using (var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct))
            {
                await db.SaveChangesAsync(ct);
                if (await MoverAsync(encargoId, actor, devolverArr, ct) is string error)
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

    private async Task<string?> MoverAsync(Guid encargoId, Guid? actor, string? devolverArr, CancellationToken ct)
    {
        var tareas = await (from p in db.PtEncargoProgramaciones.AsNoTracking()
                            where p.EncargoId == encargoId && p.TaskItemId != null && p.Obligacion != PtObligacion.CBC && PtDisparador.EnCurso.Contains(p.Encargo!.Estado)
                            join o in db.PtEncargoObligaciones.AsNoTracking() on new { p.EncargoId, p.Obligacion } equals new { o.EncargoId, o.Obligacion }
                            where o.Exigida || o.Contratada
                            join i in db.WorkflowInstances.AsNoTracking() on p.TaskItemId equals i.TaskItemId
                            where i.Status == WorkflowInstanceStatus.Running
                            orderby p.Obligacion
                            select new { Instancia = i.Id, p.TaskNumber, p.Obligacion }).ToListAsync(ct);
        if (tareas.Count == 0) { return null; }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        foreach (var t in tareas)
        {
            // Insumos y C-ARR: a lo sumo dos avances. El tope corta si alguien edito el flujo y dejo un ciclo.
            for (var i = 0; i < 4; i++)
            {
                var paso = await db.WorkflowStepHistories.AsNoTracking().Where(s => s.InstanceId == t.Instancia && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
                    .OrderBy(s => s.CreatedAt).Select(s => new { s.Id, s.NodeId, s.Node!.BpmnElementId }).FirstOrDefaultAsync(ct);
                if (paso is null) { break; }
                WorkflowResult<WorkflowInstanceDto> r;
                if (devolverArr is not null)
                {
                    if (t.Obligacion == PtObligacion.IM || paso.BpmnElementId is Insumos or CArr) { break; }
                    r = await motor.RestartInstanceAsync(t.Instancia, CArr, null, actor, devolverArr, ct);
                }
                else if (paso.BpmnElementId == Insumos && ins.Completos) { r = await motor.CompleteStepAsync(t.Instancia, paso.Id, actor, null, "Insumos del cliente completos y aceptados", null, ct); }
                else if (paso.BpmnElementId == CArr && ins.ArrAprobada)
                {
                    var destino = await db.WorkflowEdges.AsNoTracking().Where(a => a.SourceNodeId == paso.NodeId && a.Name == Aprobado).Select(a => (Guid?)a.TargetNodeId).FirstOrDefaultAsync(ct);
                    if (destino is not Guid d) { break; }
                    r = await motor.ChooseGatewayRouteAsync(t.Instancia, paso.Id, d, actor, "C-ARR aprobada en la ficha del encargo", null, ct);
                }
                else { break; }
                if (r.Status is not (WorkflowEngineStatus.Ok or WorkflowEngineStatus.StuckDetected)) { return $"No se pudo mover la tarea {t.TaskNumber}: {r.Error}"; }
            }
        }
        return null;
    }
}
