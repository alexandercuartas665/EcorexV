using Ecorex.Application.Directorio.CargaMasiva;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// Guarda y deshace las cargas masivas de contactos confirmadas (ADR-0247), de una en una y por partes. Si el servidor se
/// apaga a mitad, la carga se retoma en lo que falta. Una vez por hora borra lo viejo. Se apaga con ECOREX_DISABLE_WORKERS y
/// se puede encender solo este con ECOREX_ENABLE_CARGA_CONTACTOS_WORKER=true.
/// </summary>
public sealed class ContactBulkImportWorker(IServiceScopeFactory scopes, ILogger<ContactBulkImportWorker> log) : BackgroundService
{
    private static readonly TimeSpan Cada = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CadaLimpieza = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var limpieza = DateTime.MinValue;
        using var timer = new PeriodicTimer(Cada);
        try
        {
            do
            {
                try
                {
                    await CicloAsync(stoppingToken);
                    if (DateTime.UtcNow - limpieza > CadaLimpieza)
                    {
                        limpieza = DateTime.UtcNow;
                        await using var s = scopes.CreateAsyncScope();
                        await s.ServiceProvider.GetRequiredService<IContactBulkImportService>().LimpiarAsync(stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Fallo el ciclo de cargas masivas de contactos; se reintenta en {Cada}.", Cada);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) { /* se apaga: lo pendiente se retoma al arrancar */ }
    }

    private async Task CicloAsync(CancellationToken ct)
    {
        IReadOnlyList<(Guid TenantId, Guid CargaId, Guid UserId)> pendientes;
        await using (var s = scopes.CreateAsyncScope())
        {
            pendientes = await s.ServiceProvider.GetRequiredService<IContactBulkImportService>().PendientesAsync(ct);
        }
        foreach (var (tenantId, cargaId, userId) in pendientes)
        {
            try
            {
                using var _ = AmbientTenantContext.Begin(tenantId, userId);
                await using var s = scopes.CreateAsyncScope();
                await s.ServiceProvider.GetRequiredService<IContactBulkImportService>().ProcesarAsync(cargaId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Una carga con problemas no frena a las de otras empresas: se reintenta sola al vencer su apartado.
                log.LogError(ex, "Fallo la carga masiva de contactos {CargaId}; se retoma en unos minutos.", cargaId);
            }
        }
    }
}
