using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Application.Rules.Verbs;

/// <summary>
/// Verbo COTIZAR_SEGUN_MATRIZ (Capa 10): pide cotizacion AUTOMATICAMENTE a los proveedores de la matriz para las
/// necesidades de compra que genero la actividad origen (RequerimientoCompra.SourceTaskItemId). Crea UNA RFQ (tarea
/// de cotizacion + enlace al proveedor) por proveedor con todas sus lineas, y omite con aviso al proveedor que ya
/// tiene una RFQ abierta o una oferta VIGENTE del producto (ventana de tiempo de la matriz).
/// Se pone como regla autonoma de un nodo DESPUES de GENERAR_REQUERIMIENTOS_DESDE_TABLA. Como crear tareas abre
/// transacciones propias y el aviso al proveedor debe ver la RFQ ya guardada, dentro del avance del flujo NO crea
/// nada: encola el trabajo y el motor lo ejecuta tras el commit (IWorkflowPostCommitQueue). Sin transaccion activa
/// (p.ej. disparada a mano) corre en el acto. RecordsAffected = necesidades encontradas.
/// </summary>
public sealed class CotizarSegunMatrizVerb : IRuleVerb
{
    public const string VerbName = "COTIZAR_SEGUN_MATRIZ";

    /// <summary>Id (Guid) del proveedor del Directorio al que se limita el envio en modo prueba.</summary>
    public const string ProveedorPruebaParam = "proveedorPrueba";

    private readonly IRequerimientoService _req;
    private readonly IApplicationDbContext _db;
    private readonly IWorkflowPostCommitQueue _postCommit;
    private readonly IServiceScopeFactory? _scopeFactory;

    public CotizarSegunMatrizVerb(IRequerimientoService req, IApplicationDbContext db, IWorkflowPostCommitQueue postCommit,
        IServiceScopeFactory? scopeFactory = null)
    {
        _req = req; _db = db; _postCommit = postCommit; _scopeFactory = scopeFactory;
    }

    public string Name => VerbName;

    public RuleVerbDescriptor Descriptor { get; } = new(
        VerbName,
        "Cotizar segun la matriz de proveedores",
        "Envia la solicitud de cotizacion (RFQ) a los proveedores de la matriz para las necesidades de compra que genero esta actividad: una RFQ por proveedor con todos sus productos. Omite al proveedor con RFQ abierta o con una cotizacion vigente.",
        [
            new RuleVerbParamDescriptor("autoComplete", "Completar paso", RuleParamType.Boolean, Required: false,
                "Si es true y la regla es autonoma de un nodo, el paso del flujo se completa solo."),
            new RuleVerbParamDescriptor(ProveedorPruebaParam, "Modo prueba: cotizar solo a", RuleParamType.Select, Required: false,
                "Si eliges un proveedor, la solicitud le llega SOLO a el y a ninguno de la matriz. Dejalo vacio para cotizar a los proveedores reales.",
                OptionsSource: RuleParamOptionsProvider.Proveedores)
        ]);

    public async Task<RuleVerbResult> ExecuteAsync(RuleContext context, CancellationToken cancellationToken)
    {
        var autoComplete = context.GetBoolParam("autoComplete");
        // Un modo prueba mal escrito NO puede caer al envio real: si el parametro trae algo, tiene que ser valido.
        Guid? proveedorPrueba = null;
        if (context.Params.TryGetValue(ProveedorPruebaParam, out var pruebaRaw)
            && pruebaRaw.ValueKind is not (System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined)
            && !(pruebaRaw.ValueKind == System.Text.Json.JsonValueKind.String && string.IsNullOrWhiteSpace(pruebaRaw.GetString())))
        {
            if (!Guid.TryParse(context.GetStringParam(ProveedorPruebaParam), out var pid) || pid == Guid.Empty)
            {
                return RuleVerbResult.Fail("El proveedor del modo prueba no es valido: no se cotizo a nadie.");
            }
            proveedorPrueba = pid;
        }
        var sourceTaskId = await ResolveSourceTaskAsync(context, cancellationToken);
        if (sourceTaskId is not Guid stk)
        {
            return RuleVerbResult.Fail("No se pudo determinar la actividad origen de las necesidades de compra.");
        }

        var ids = await NecesidadesAsync(_db, stk, cancellationToken);
        if (ids.Count == 0)
        {
            return RuleVerbResult.Ok("La actividad no tiene necesidades de compra: no hay nada que cotizar.", 0,
                autoCompleteStep: autoComplete);
        }

        var actorId = context.ActorUserId ?? Guid.Empty;
        var actorName = string.IsNullOrWhiteSpace(context.ActorName) ? "Sistema" : context.ActorName;
        if (_db.HasActiveTransaction)
        {
            // Tras el commit se RE-LEEN las necesidades: si el avance se revirtio no existen y no se cotiza nada.
            // Corre en un SCOPE NUEVO (DbContext propio): el del llamador puede ser un circuito Blazor que ya se
            // desecho (el usuario navego) o que otros componentes estan usando. El tenant fluye por el contexto async.
            var scopeFactory = _scopeFactory;
            _postCommit.Enqueue($"{VerbName} {stk}", async ct =>
            {
                if (scopeFactory is null)
                {
                    var vig = await NecesidadesAsync(_db, stk, ct);
                    if (vig.Count > 0) { await _req.CotizarSegunMatrizLoteAsync(vig, actorId, actorName, proveedorPrueba, ct); }
                    return;
                }
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                var req = scope.ServiceProvider.GetRequiredService<IRequerimientoService>();
                var vigentes = await NecesidadesAsync(db, stk, ct);
                if (vigentes.Count > 0) { await req.CotizarSegunMatrizLoteAsync(vigentes, actorId, actorName, proveedorPrueba, ct); }
            });
            return RuleVerbResult.Ok(
                $"{ids.Count} necesidad(es) en cola para cotizar {(proveedorPrueba is null ? "a la matriz de proveedores" : "en MODO PRUEBA a un solo proveedor")} (se envia al confirmar el paso).",
                ids.Count, autoCompleteStep: autoComplete);
        }

        var r = await _req.CotizarSegunMatrizLoteAsync(ids, actorId, actorName, proveedorPrueba, cancellationToken);
        if (!r.Ok) { return RuleVerbResult.Fail(r.Error ?? "No se pudo cotizar a la matriz."); }
        var msg = $"{r.RfqCreados} solicitud(es) de cotizacion enviada(s)."
            + (r.Omitidas > 0 ? $" {r.Omitidas} omitida(s)." : "")
            + (r.Avisos.Count > 0 ? " " + string.Join(" ", r.Avisos) : "");
        return RuleVerbResult.Ok(msg, ids.Count, autoCompleteStep: autoComplete);
    }

    private static Task<List<Guid>> NecesidadesAsync(IApplicationDbContext db, Guid sourceTaskId, CancellationToken ct)
        => db.RequerimientosCompra.AsNoTracking()
            .Where(x => x.SourceTaskItemId == sourceTaskId)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(ct);

    // Igual que GENERAR_REQUERIMIENTOS_DESDE_TABLA: la tarea del contexto o, en on-submit, la del Reference.
    private async Task<Guid?> ResolveSourceTaskAsync(RuleContext context, CancellationToken ct)
    {
        if (context.TaskItemId is Guid t) { return t; }
        if (context.FormResponseId is Guid frId)
        {
            var reference = await _db.FormResponses.AsNoTracking()
                .Where(r => r.Id == frId).Select(r => r.Reference).FirstOrDefaultAsync(ct);
            if (!string.IsNullOrWhiteSpace(reference))
            {
                return await TaskReference.ResolveTaskIdAsync(_db, reference, ct);
            }
        }
        return null;
    }
}
