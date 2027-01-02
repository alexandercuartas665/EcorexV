using Ecorex.Application.PreciosTransferencia;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>Escribe en la bitacora los avances que bloqueo el guarda de Precios de Transferencia (ADR-0269). Solo consume su cola en memoria.</summary>
public sealed class PtIntentosWorker(PtIntentos intentos, IServiceScopeFactory scopes, ILogger<PtIntentosWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var i in intentos.Pendientes.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var ambient = AmbientTenantContext.Begin(i.TenantId);
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<PtIntentosBitacora>().EscribirAsync(i, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "PT: no se pudo anotar un intento bloqueado del encargo {EncargoId}.", i.EncargoId); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
