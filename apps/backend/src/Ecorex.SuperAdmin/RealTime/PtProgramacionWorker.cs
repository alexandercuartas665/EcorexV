using Ecorex.Application.PreciosTransferencia;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Proceso diario de Precios de Transferencia (ADR-0268). En el contexto de cada empresa con encargos en curso dispara los
/// flujos que llegaron a su fecha y manda los avisos. Repetirlo no duplica nada, por eso corre varias veces al dia: si el
/// servicio estuvo apagado, se pone al dia al volver. Se apaga con ECOREX_DISABLE_WORKERS como los demas motores.
/// </summary>
public sealed class PtProgramacionWorker(IServiceScopeFactory scopes, ILogger<PtProgramacionWorker> log) : BackgroundService
{
    private static readonly TimeSpan Cada = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Cada);
        try
        {
            do
            {
                try { await CicloAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Fallo el proceso diario de Precios de Transferencia; se reintenta en {Cada}.", Cada); }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task CicloAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> empresas;
        await using (var scope = scopes.CreateAsyncScope()) { empresas = await scope.ServiceProvider.GetRequiredService<IPtEmpresas>().ConEncargosEnCursoAsync(ct); }
        foreach (var empresa in empresas)
        {
            try
            {
                using var ambient = AmbientTenantContext.Begin(empresa);
                await using var scope = scopes.CreateAsyncScope();
                var r = await scope.ServiceProvider.GetRequiredService<IPtDisparador>().RevisarAsync(ct);
                if (!r.Vacia)
                {
                    log.LogInformation("Precios de Transferencia, empresa {TenantId}: {Disparadas} flujo(s), {PorRevisar} por revisar, {Avisos} aviso(s), {Errores} sin salir.",
                        empresa, r.Disparadas.Count, r.PorRevisar.Count, r.Avisos.Count, r.Errores.Count);
                }
                await scope.ServiceProvider.GetRequiredService<IPtCorreos>().EnviarPendientesAsync(ct);
                foreach (var e in r.Errores) { log.LogWarning("Precios de Transferencia, empresa {TenantId}: {Error}", empresa, e); }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Fallo el proceso diario de Precios de Transferencia en la empresa {TenantId}.", empresa); }
        }
    }
}
