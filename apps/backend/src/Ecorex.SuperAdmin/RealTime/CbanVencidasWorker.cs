using Ecorex.Application.ConciliacionBancaria;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// ADR-0263: cada hora crea la tarea del contador por cada consignacion sin dueno que cumplio su plazo. Solo mira los
/// tenants que eligieron un concepto de tareas. Vive en SuperAdmin por la misma razon que MttoProgramacionWorker.
/// </summary>
public sealed class CbanVencidasWorker(IServiceScopeFactory scopes, ILogger<CbanVencidasWorker> log) : BackgroundService
{
    private static readonly TimeSpan Periodo = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var reloj = new PeriodicTimer(Periodo);
        try
        {
            do
            {
                try { await CicloAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Fallo el barrido de consignaciones sin dueno."); }
            }
            while (await reloj.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task CicloAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> tenants;
        await using (var scope = scopes.CreateAsyncScope()) { tenants = await scope.ServiceProvider.GetRequiredService<ICbanTareasService>().TenantsConTareasAsync(ct); }
        foreach (var t in tenants)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                using var ambiente = AmbientTenantContext.Begin(t);
                var n = await scope.ServiceProvider.GetRequiredService<IConciliacionBancariaService>().AvisarVencidasAsync(ct);
                if (n > 0) { log.LogInformation("Conciliacion bancaria: {N} tarea(s) de consignaciones sin dueno en el tenant {Tenant}.", n, t); }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Fallo el aviso de consignaciones del tenant {Tenant}.", t); }
        }
    }
}
