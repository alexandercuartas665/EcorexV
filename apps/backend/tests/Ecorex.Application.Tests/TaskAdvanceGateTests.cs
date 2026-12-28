using Ecorex.Application.Workflows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Application.Tests;

/// <summary>Reglas de la puerta de avance (ADR-0267): quien gana entre varios guardas y que pasa si uno falla.</summary>
public sealed class TaskAdvanceGateTests
{
    private sealed class Guard(Func<TaskAdvanceRequest, TaskAdvanceVerdict> check) : ITaskAdvanceGuard
    {
        public Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest request, CancellationToken cancellationToken) => Task.FromResult(check(request));
    }

    private static TaskAdvanceRequest Request(string? reason = null)
        => new(Guid.NewGuid(), Guid.NewGuid(), TaskAdvanceKind.ChooseRoute, Reason: reason);

    private static TaskAdvanceGate Gate(params Func<TaskAdvanceRequest, TaskAdvanceVerdict>[] checks)
        => new(checks.Select(c => new Guard(c)), NullLogger<TaskAdvanceGate>.Instance);

    [Fact]
    public async Task Sin_guardas_deja_pasar()
    {
        var gate = Gate();
        Assert.False(gate.HasGuards);
        Assert.Equal(TaskAdvanceOutcome.Allow, (await gate.CheckAsync(Request())).Outcome);
    }

    [Fact]
    public async Task Un_no_gana_aunque_otro_pida_motivo_antes()
    {
        var gate = Gate(_ => TaskAdvanceVerdict.RequireReason("motivo"), _ => TaskAdvanceVerdict.Deny("falta firma"), _ => TaskAdvanceVerdict.Allow);
        var verdict = await gate.CheckAsync(Request());
        Assert.Equal((TaskAdvanceOutcome.Deny, "falta firma"), (verdict.Outcome, verdict.Message));
    }

    [Theory]
    [InlineData(null, TaskAdvanceOutcome.RequireReason)]
    [InlineData("   ", TaskAdvanceOutcome.RequireReason)]
    [InlineData("corregir margen", TaskAdvanceOutcome.Allow)]
    public async Task El_motivo_se_da_por_cumplido_cuando_viene(string? reason, TaskAdvanceOutcome expected)
        => Assert.Equal(expected, (await Gate(_ => TaskAdvanceVerdict.RequireReason("Por que devuelves?")).CheckAsync(Request(reason))).Outcome);

    [Fact]
    public async Task Si_un_guarda_falla_se_bloquea_sin_mostrar_el_error_interno()
    {
        var verdict = await Gate(_ => throw new InvalidOperationException("detalle interno")).CheckAsync(Request());
        Assert.Equal((TaskAdvanceOutcome.Deny, TaskAdvanceGate.GuardFailedMessage), (verdict.Outcome, verdict.Message));
    }

    [Fact]
    public async Task Cancelar_no_se_confunde_con_una_negacion()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => Gate(_ => throw new OperationCanceledException()).CheckAsync(Request(), cts.Token));
    }

    [Fact]
    public void La_puerta_queda_registrada_y_cinco_servicios_la_reciben()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        Assert.Contains(services, d => d.ServiceType == typeof(ITaskAdvanceGate));
        Assert.Equal([typeof(Ecorex.Application.PreciosTransferencia.PtAdvanceGuard)], services.Where(d => d.ServiceType == typeof(ITaskAdvanceGuard)).Select(d => d.ImplementationType));
        // El parametro es opcional por las pruebas: si alguien lo quita de un constructor, esa accion quedaria sin control.
        foreach (var type in new[] { typeof(WorkflowEngine), typeof(WorkflowInboxService), typeof(WorkflowDesignService),
            typeof(Ecorex.Application.Tenancy.ActivityBoardService), typeof(Ecorex.Application.Tenancy.TaskItemService) })
        {
            Assert.Contains(type.GetConstructors().Single().GetParameters(), p => p.ParameterType == typeof(ITaskAdvanceGate));
        }
    }
}
