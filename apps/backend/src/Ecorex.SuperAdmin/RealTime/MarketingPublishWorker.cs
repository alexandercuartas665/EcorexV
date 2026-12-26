using Ecorex.Application.Marketing;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Cola de publicacion del Estudio de contenido (ADR-0217). Cada minuto barre los tenants con publicaciones
/// vencidas (solo ids) y publica lo de cada uno con <see cref="AmbientTenantContext.Begin"/>, de modo que el
/// filtro global de EF aisla al tenant aunque no haya HttpContext. Vive en SuperAdmin (como ContactWorkflowWorker)
/// porque en produccion solo corre ese servicio. Cada 5 minutos refresca ademas las cifras de Facebook/Instagram.
/// </summary>
public sealed class MarketingPublishWorker : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(1);
    private const int CiclosPorCifras = 5;

    private int _ciclo;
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

            if (_ciclo++ % CiclosPorCifras == 0)
            {
                try
                {
                    await RunInsightsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fallo el refresco de cifras de marketing.");
                }
                try
                {
                    await RunAdsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fallo la sincronizacion de anuncios de Meta.");
                }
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

    /// <summary>
    /// ADR-0265: estado y cifras de las promociones pagadas en Meta (cada 30 min por promocion) y control de topes:
    /// si una cuenta pasa su tope del mes, se pausan sus promociones y se avisa a los administradores.
    /// </summary>
    private async Task RunAdsAsync(CancellationToken ct)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        IReadOnlyList<Guid> tenants;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            tenants = await scope.ServiceProvider.GetRequiredService<IMetaAdsService>().FindTenantsWithDueAsync(nowUtc, ct);
        }
        foreach (var tenantId in tenants)
        {
            if (ct.IsCancellationRequested) { break; }
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                using (AmbientTenantContext.Begin(tenantId))
                {
                    await scope.ServiceProvider.GetRequiredService<IMetaAdsService>().SyncDueForTenantAsync(nowUtc, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Fallo la sincronizacion de anuncios de Meta del tenant {TenantId}.", tenantId);
            }
        }
    }

    /// <summary>Cifras de Facebook/Instagram (vistas, me gusta...) de las empresas a las que les toca.</summary>
    private async Task RunInsightsAsync(CancellationToken ct)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        IReadOnlyList<Guid> tenants;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            tenants = await scope.ServiceProvider.GetRequiredService<IMarketingInsightsService>().FindTenantsWithDueAsync(nowUtc, ct);
        }
        foreach (var tenantId in tenants)
        {
            if (ct.IsCancellationRequested) { break; }
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                using (AmbientTenantContext.Begin(tenantId))
                {
                    await scope.ServiceProvider.GetRequiredService<IMarketingInsightsService>().RefreshDueForTenantAsync(nowUtc, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Fallo el refresco de cifras de marketing del tenant {TenantId}.", tenantId);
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
