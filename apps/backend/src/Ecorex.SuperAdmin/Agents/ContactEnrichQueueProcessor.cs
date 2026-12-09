using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.SuperAdmin.Agents;

/// <summary>Procesa la cola del paso "Completar datos" (ADR-0230): los runs Pending del canal "colmena".</summary>
public interface IContactEnrichQueueProcessor
{
    /// <summary>Barrido de PLATAFORMA: tenants con runs de la cola pendientes o en curso (solo ids).</summary>
    Task<IReadOnlyList<Guid>> FindTenantsWithQueueAsync(CancellationToken ct = default);

    /// <summary>Procesa hasta <paramref name="maxItems"/> empresas del tenant ACTIVO, de una en una.</summary>
    Task<int> ProcessTenantAsync(DateTimeOffset nowUtc, int maxItems, CancellationToken ct = default);
}

/// <summary>
/// Cola del paso "Completar datos" (ADR-0230). El motor de acciones solo encola (Pending); aqui se toma el mas
/// antiguo, se marca <see cref="ContactWorkflowRunStatus.Processing"/>, la Colmena busca (via
/// <see cref="ITerceroContactEnricher"/>) y el run queda Sent / NoData / Skipped / Failed con el resumen. Un Processing de mas
/// de <see cref="StaleAfter"/> (el proceso se reinicio a mitad de una busqueda) pasa a Failed para que el motor lo
/// reintente con la politica normal (espera + tope de intentos).
/// </summary>
public sealed class ContactEnrichQueueProcessor(
    IApplicationDbContext db,
    ITerceroContactEnricher enricher,
    ILogger<ContactEnrichQueueProcessor> log) : IContactEnrichQueueProcessor
{
    /// <summary>Una busqueda dura a lo sumo ~3 min (tope del orquestador) + lectura del sitio: 15 min es colgada.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);

    public async Task<IReadOnlyList<Guid>> FindTenantsWithQueueAsync(CancellationToken ct = default)
        // IgnoreQueryFilters: el worker aun no fijo tenant; solo ids. Cada proceso va acotado a su tenant.
        => await db.ContactWorkflowRuns.IgnoreQueryFilters()
            .Where(r => r.Channel == ContactEnrichChannel.Name
                && (r.Status == ContactWorkflowRunStatus.Pending || r.Status == ContactWorkflowRunStatus.Processing))
            .Select(r => r.TenantId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<int> ProcessTenantAsync(DateTimeOffset nowUtc, int maxItems, CancellationToken ct = default)
    {
        // 1) Colgadas -> Failed (el motor las re-encola segun ContactWorkflowRetryPolicy).
        var staleLimit = nowUtc - StaleAfter;
        var stale = await db.ContactWorkflowRuns
            .Where(r => r.Channel == ContactEnrichChannel.Name && r.Status == ContactWorkflowRunStatus.Processing
                && r.DispatchedAtUtc < staleLimit)
            .ToListAsync(ct);
        foreach (var r in stale)
        {
            r.Status = ContactWorkflowRunStatus.Failed;
            r.Error = "La busqueda no termino (se interrumpio); se reintentara.";
        }
        if (stale.Count > 0) { await db.SaveChangesAsync(ct); }

        // 2) Pendientes, de la mas antigua a la mas nueva, de UNA en UNA (una Colmena por tenant a la vez).
        var done = 0;
        while (done < maxItems && !ct.IsCancellationRequested)
        {
            var run = await db.ContactWorkflowRuns
                .Where(r => r.Channel == ContactEnrichChannel.Name && r.Status == ContactWorkflowRunStatus.Pending)
                .OrderBy(r => r.DispatchedAtUtc).ThenBy(r => r.Id)
                .FirstOrDefaultAsync(ct);
            if (run is null) { break; }

            // Toma: Processing + hora de inicio (base para detectar colgadas).
            run.Status = ContactWorkflowRunStatus.Processing;
            run.DispatchedAtUtc = nowUtc;
            await db.SaveChangesAsync(ct);

            ContactEnrichOutcome outcome;
            try
            {
                var paramsJson = await db.ContactWorkflowSteps.AsNoTracking()
                    .Where(s => s.Id == run.ContactWorkflowStepId)
                    .Select(s => s.ParamsJson)
                    .FirstOrDefaultAsync(ct);
                var p = ContactWorkflowService.DeserializeEnrich(paramsJson);
                outcome = p is null
                    ? new(ContactWorkflowRunStatus.Skipped, null, "El paso ya no tiene configuracion de Completar datos.")
                    : await enricher.EnrichAsync(run.TerceroId, p, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                log.LogWarning(ex, "[COMPLETAR-DATOS] fallo el run {RunId}.", run.Id);
                outcome = new(ContactWorkflowRunStatus.Failed, null, ex.GetType().Name + ": " + ex.Message);
            }

            run.Status = outcome.Status;
            run.ExternalRef = Clip(outcome.Detail, 200);
            run.Error = Clip(outcome.Error, 600);
            await db.SaveChangesAsync(ct);
            done++;
        }
        return done;
    }

    private static string? Clip(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
