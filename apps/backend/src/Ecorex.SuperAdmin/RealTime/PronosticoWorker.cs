using Ecorex.Application.Pronosticos;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Calcula los modelos de pronostico en segundo plano (ADR-0234): los que una persona pidio y los que tienen hora. De a
/// uno, porque cada calculo ya usa varios nucleos. Se enciende y se apaga con las mismas variables que HistoricoCargaWorker.
/// </summary>
public sealed class PronosticoWorker(IServiceScopeFactory scopes, ILogger<PronosticoWorker> log) : BackgroundService
{
    private static readonly TimeSpan Cada = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CadaRecuperacion = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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
                        await EnAsync(null, c => c.RecuperarAsync(stoppingToken));
                        ultima = DateTime.UtcNow;
                    }
                    foreach (var (tenantId, modeloId) in await EnAsync(null, c => c.VencidosAsync(stoppingToken)))
                    {
                        await SinTumbarAsync(tenantId, c => c.EncolarVencidoAsync(modeloId, stoppingToken), stoppingToken);
                    }
                    foreach (var (tenantId, corridaId) in await EnAsync(null, c => c.PendientesAsync(stoppingToken)))
                    {
                        await SinTumbarAsync(tenantId, c => c.ProcesarAsync(corridaId, stoppingToken), stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Fallo el ciclo de Pronosticos; se reintenta en {Cada}.", Cada);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) { /* se apaga: lo que estaba calculando vuelve a la fila */ }
    }

    /// <summary>El problema de una empresa no detiene a las demas.</summary>
    private async Task SinTumbarAsync(Guid tenantId, Func<IPronosticoCalculador, Task> accion, CancellationToken ct)
    {
        try { await EnAsync(tenantId, accion); }
        catch (Exception ex) when (!ct.IsCancellationRequested) { log.LogError(ex, "Fallo un calculo de Pronosticos del tenant {TenantId}.", tenantId); }
    }

    private Task EnAsync(Guid? tenantId, Func<IPronosticoCalculador, Task> accion) => EnAsync(tenantId, async c => { await accion(c); return 0; });

    private async Task<T> EnAsync<T>(Guid? tenantId, Func<IPronosticoCalculador, Task<T>> accion)
    {
        using var _ = tenantId is { } t ? AmbientTenantContext.Begin(t) : null;
        await using var s = scopes.CreateAsyncScope();
        return await accion(s.ServiceProvider.GetRequiredService<IPronosticoCalculador>());
    }
}
