using Ecorex.Application.Marketing;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Cola de publicacion del Estudio de contenido (ADR-0217). Cada minuto barre los tenants con publicaciones
/// vencidas (solo ids) y publica lo de cada uno con <see cref="AmbientTenantContext.Begin"/>, de modo que el
/// filtro global de EF aisla al tenant aunque no haya HttpContext. Vive en SuperAdmin (como ContactWorkflowWorker)
/// porque en produccion solo corre ese servicio.
/// </summary>
public sealed class MarketingPublishWorker : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MarketingPublishWorker> _logger;

    public MarketingPublishWorker(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<MarketingPublishWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cola de publicacion de marketing (ADR-0217) iniciada; barrido cada {Period}.", Period);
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
                _logger.LogError(ex, "Fallo el ciclo de publicacion de marketing; se reintenta en {Period}.", Period);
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
        var nowUtc = _timeProvider.GetUtcNow();
        IReadOnlyList<Guid> tenants;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IMarketingPublishService>();
            tenants = await svc.FindTenantsWithDueAsync(nowUtc, ct);
        }
        foreach (var tenantId in tenants)
        {
            if (ct.IsCancellationRequested) { break; }
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                using (AmbientTenantContext.Begin(tenantId))
                {
                    var svc = scope.ServiceProvider.GetRequiredService<IMarketingPublishService>();
                    var n = await svc.PublishDueForTenantAsync(nowUtc, ct);
                    if (n > 0)
                    {
                        _logger.LogInformation("Marketing: {Count} publicacion(es) procesada(s) en el tenant {TenantId}.", n, tenantId);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Fallo la publicacion de marketing del tenant {TenantId}.", tenantId);
            }
        }
    }
}
