using Ecorex.SuperAdmin.Agents;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Worker de la cola "Completar datos" (ADR-0230). El motor de acciones por filtro (ContactWorkflowWorker) solo
/// ENCOLA las empresas sin telefono/correo; este worker las procesa con la Colmena de UNA en UNA por tenant
/// (cada una tarda 1-3 min), aparte, para que las navegaciones no frenen los envios de correo y WhatsApp.
/// Vive en Ecorex.SuperAdmin por el mismo motivo que los demas workers (prod solo levanta ecorex-app).
/// Multi-tenancy: barrido de plataforma solo de ids y cada proceso dentro de <see cref="AmbientTenantContext"/>.
/// </summary>
public sealed class ContactEnrichWorker(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<ContactEnrichWorker> log) : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(30);

    /// <summary>Empresas por tenant y ciclo: corto para repartir el turno entre tenants.</summary>
    private const int PerTenantPerCycle = 2;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        log.LogInformation("Cola Completar datos (ADR-0230) iniciada; barrido cada {Period}.", Period);
        using var timer = new PeriodicTimer(Period);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunCycleAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Fallo el ciclo de la cola Completar datos; se reintenta en {Period}.", Period);
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) { break; }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task RunCycleAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> tenants;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            tenants = await scope.ServiceProvider.GetRequiredService<IContactEnrichQueueProcessor>()
                .FindTenantsWithQueueAsync(ct);
        }

        foreach (var tenantId in tenants)
        {
            if (ct.IsCancellationRequested) { break; }
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                using (AmbientTenantContext.Begin(tenantId))
                {
                    var done = await scope.ServiceProvider.GetRequiredService<IContactEnrichQueueProcessor>()
                        .ProcessTenantAsync(timeProvider.GetUtcNow(), PerTenantPerCycle, ct);
                    if (done > 0)
                    {
                        log.LogInformation("Completar datos: {Done} empresa(s) procesada(s) en el tenant {TenantId}.", done, tenantId);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Fallo la cola Completar datos del tenant {TenantId}.", tenantId);
            }
        }
    }
}
