using Ecorex.Application.Mantenimientos;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Worker de programaciones de MANTENIMIENTO (ADR-0222, ola 2). Cada ciclo busca los tenants con programaciones
/// por disparar y, en el contexto de cada uno, crea las actividades del concepto de mantenimientos (que arranca el
/// flujo y deja la tarjeta en el tablero) y pasa a la hoja de vida los cierres de las tareas terminadas. Vive en SuperAdmin por la misma razon que ScheduledJobWorker: el compose
/// de prod solo levanta este servicio. Se apaga con ECOREX_DISABLE_WORKERS como los demas motores.
/// </summary>
public sealed class MttoProgramacionWorker : BackgroundService
{
    /// <summary>La unidad de una programacion es el dia: cinco minutos sobra.</summary>
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MttoProgramacionWorker> _logger;

    public MttoProgramacionWorker(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<MttoProgramacionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Programaciones de mantenimiento iniciadas; barrido cada {Period}.", Period);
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
                _logger.LogError(ex, "Fallo el ciclo de programaciones de mantenimiento; se reintenta en {Period}.", Period);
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
        IReadOnlyList<Guid> vencidas;
        IReadOnlyList<Guid> cierres;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<IMttoProgramacionDispatcher>();
            vencidas = await dispatcher.TenantsConVencidasAsync(_timeProvider.GetUtcNow(), ct);
            cierres = await dispatcher.TenantsConCierresPendientesAsync(ct);
        }
        foreach (var tenantId in vencidas.Union(cierres))
        {
            if (ct.IsCancellationRequested) { break; }
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                using (AmbientTenantContext.Begin(tenantId))
                {
                    var svc = scope.ServiceProvider.GetRequiredService<IMttoProgramacionService>();
                    if (vencidas.Contains(tenantId))
                    {
                        var creadas = await svc.GenerarVencidasAsync(ct);
                        if (creadas > 0)
                        {
                            _logger.LogInformation("Mantenimientos: {Creadas} actividad(es) creada(s) en el tenant {TenantId}.", creadas, tenantId);
                        }
                    }
                    if (cierres.Contains(tenantId))
                    {
                        var aplicadas = await svc.SincronizarCierresAsync(null, ct);
                        if (aplicadas > 0)
                        {
                            _logger.LogInformation("Mantenimientos: {Aplicadas} cierre(s) pasado(s) a la hoja de vida en el tenant {TenantId}.", aplicadas, tenantId);
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Fallo el disparo de mantenimientos del tenant {TenantId}.", tenantId);
            }
        }
    }
}
