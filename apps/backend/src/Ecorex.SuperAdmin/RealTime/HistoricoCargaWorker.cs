using Ecorex.Application.Historicos;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Cargas y resumenes de los Historicos (ADR-0232 y ADR-0233): revisa y guarda por partes los archivos que las personas subieron a ESTE servidor.
/// De una en una, porque cada carga ya usa el disco y la base a fondo. Se apaga con ECOREX_DISABLE_WORKERS y se puede
/// encender solo este con ECOREX_ENABLE_HISTORICOS_WORKER=true.
/// </summary>
public sealed class HistoricoCargaWorker(IServiceScopeFactory scopes, ILogger<HistoricoCargaWorker> log) : BackgroundService
{
    private static readonly TimeSpan Cada = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CadaRecuperacion = TimeSpan.FromMinutes(10);

    /// <summary>Historicos cuyo resumen fallo, y desde cuando se vuelve a intentar.</summary>
    private readonly Dictionary<Guid, DateTime> _enEspera = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var arranque = true;
        var ultima = DateTime.MinValue;
        using var timer = new PeriodicTimer(Cada);
        try
        {
            do
            {
                try
                {
                    if (DateTime.UtcNow - ultima > CadaRecuperacion)
                    {
                        await using var s = scopes.CreateAsyncScope();
                        await s.ServiceProvider.GetRequiredService<IHistoricoCargador>().RecuperarAsync(arranque, stoppingToken);
                        arranque = false;
                        ultima = DateTime.UtcNow;
                    }
                    await CicloAsync(stoppingToken);
                    await ResumirAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Fallo el ciclo de cargas de Historicos; se reintenta en {Cada}.", Cada);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) { /* se apaga: lo que estaba cargando se retoma al arrancar */ }
    }

    /// <summary>Rehace los resumenes de los Historicos que cambiaron (por una carga, una conexion o un apagon a mitad).</summary>
    private async Task ResumirAsync(CancellationToken ct)
    {
        IReadOnlyList<(Guid TenantId, Guid ContainerId)> pendientes;
        await using (var s = scopes.CreateAsyncScope())
        {
            pendientes = await s.ServiceProvider.GetRequiredService<IHistoricoResumen>().PendientesAsync(ct);
        }
        foreach (var (tenantId, containerId) in pendientes)
        {
            if (_enEspera.TryGetValue(containerId, out var desde) && DateTime.UtcNow < desde) { continue; }
            try
            {
                using var _ = AmbientTenantContext.Begin(tenantId);
                await using var s = scopes.CreateAsyncScope();
                await s.ServiceProvider.GetRequiredService<IHistoricoResumen>().ArmarAsync(containerId, ct);
                _enEspera.Remove(containerId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _enEspera[containerId] = DateTime.UtcNow + CadaRecuperacion;
                log.LogError(ex, "No se pudieron armar los resumenes del Historico {ContainerId}; se reintenta en {Cada}.", containerId, CadaRecuperacion);
            }
        }
    }

    private async Task CicloAsync(CancellationToken ct)
    {
        IReadOnlyList<(Guid TenantId, Guid CargaId)> pendientes;
        await using (var s = scopes.CreateAsyncScope())
        {
            pendientes = await s.ServiceProvider.GetRequiredService<IHistoricoCargador>().PendientesAsync(ct);
        }
        foreach (var (tenantId, cargaId) in pendientes)
        {
            using var _ = AmbientTenantContext.Begin(tenantId);
            await using var s = scopes.CreateAsyncScope();
            await s.ServiceProvider.GetRequiredService<IHistoricoCargador>().ProcesarAsync(cargaId, ct);
        }
    }
}
