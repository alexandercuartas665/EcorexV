using System.Globalization;
using System.Text;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Rules.Verbs;

/// <summary>
/// Verbo REGISTRAR_RECEPCION_OC (Orden de compra -> recepcion de mercancia): toma el formulario de RECEPCION
/// anclado a la tarea de la OC (el que almacen diligencia en "Validar recibo") y empata cada fila por su CLAVE
/// oculta contra las lineas (divisiones) de la OC. Las lineas que recibieron al menos lo pedido y sin novedad
/// pasan a CERRADO en Requerimientos (y el padre se cierra cuando todas sus divisiones lo estan); las demas
/// quedan Ejecutadas (pendientes de reposicion). Deja en la bitacora de la tarea el resumen por linea. Sirve en
/// el envio del formulario o como regla autonoma de un nodo (p.ej. al llegar a "Recibo aceptado"): en ese caso
/// lee las respuestas de recepcion de la tarea. El mapeo sale de la configuracion de Requerimientos (OcFormMapDto).
/// ENTREGAS: cada respuesta de recepcion anclada a la tarea ("{tarea}" y variantes "{tarea}-{n}") es una entrega;
/// se SUMAN las cantidades (recepcion inicial + reposiciones) y la novedad vigente es la de la entrega mas reciente.
/// Al enviar una recepcion que deja lineas pendientes, siembra un BORRADOR de reposicion ("{tarea}-{n}") solo con lo
/// que falta, para que almacen anote unicamente lo que llega. Idempotente: re-ejecutar re-evalua, solo cierra lo
/// completo y no repite el resumen en la bitacora si nada cambio.
/// </summary>
public sealed class RegistrarRecepcionOcVerb : IRuleVerb
{
    public const string VerbName = "REGISTRAR_RECEPCION_OC";

    private readonly IRequerimientoConfigService _config;
    private readonly IApplicationDbContext _db;

    public RegistrarRecepcionOcVerb(IRequerimientoConfigService config, IApplicationDbContext db)
    {
        _config = config; _db = db;
    }

    public string Name => VerbName;

    public RuleVerbDescriptor Descriptor { get; } = new(
        VerbName,
        "Registrar recepcion de la Orden de compra",
        "Empata el formulario de recepcion (por la clave oculta de cada fila) con las lineas de la Orden de compra: "
        + "las recibidas completas y sin novedad quedan CERRADAS en Requerimientos y el resumen queda en la bitacora "
        + "de la tarea. El mapeo de columnas se toma de la configuracion del modulo (Orden de compra / recepcion).",
        [
            new RuleVerbParamDescriptor("autoComplete", "Completar paso", RuleParamType.Boolean, Required: false,
                "Si es true y la regla es autonoma de un nodo, el paso del flujo se completa solo.")
        ]);

    public async Task<RuleVerbResult> ExecuteAsync(RuleContext context, CancellationToken cancellationToken)
    {
        var autoComplete = context.GetBoolParam("autoComplete");
        var map = await _config.GetOcFormMapAsync(cancellationToken);
        if (map.RecepcionFormId is not Guid recDef || string.IsNullOrWhiteSpace(map.RecepcionGrid)
            || string.IsNullOrWhiteSpace(map.RecColClave) || string.IsNullOrWhiteSpace(map.RecColRecibida))
        {
            return RuleVerbResult.Ok("El formulario de recepcion no esta mapeado (grilla/clave/recibida): nada que registrar.",
                0, autoCompleteStep: autoComplete);
        }

        var taskId = await ResolveTaskAsync(context, cancellationToken);
        if (taskId is not Guid tid)
        {
            return RuleVerbResult.Ok("Sin tarea de Orden de compra en el contexto: nada que registrar.", 0, autoCompleteStep: autoComplete);
        }
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == tid, cancellationToken);
        if (task is null) { return RuleVerbResult.Ok("No se encontro la tarea.", 0, autoCompleteStep: autoComplete); }

        // ENTREGAS: todas las respuestas de recepcion ENVIADAS de la tarea (base + variantes), en orden de creacion.
        // La que se esta enviando (si es de recepcion) entra con los datos del envio (FormData), por si aun no esta
        // persistida como enviada; los borradores sin enviar no cuentan.
        Guid? enviandoRecepcion = null;
        if (context.FormResponseId is Guid frId && await _db.FormResponses.AsNoTracking()
                .AnyAsync(r => r.Id == frId && r.DefinitionId == recDef, cancellationToken))
        {
            enviandoRecepcion = frId;
        }
        var prefijo = task.Number + "-";
        var respuestas = await _db.FormResponses.AsNoTracking()
            .Where(r => r.DefinitionId == recDef && r.Reference != null && (r.Reference == task.Number || r.Reference.StartsWith(prefijo)))
            .OrderBy(r => r.CreatedAt)
            .Select(r => new { r.Id, r.Status, r.Data, r.Reference }).ToListAsync(cancellationToken);
        var entregas = new List<IReadOnlyList<OcRecepcionFila>>();
        string? ultimaData = null;
        foreach (var r in respuestas)
        {
            string? grid;
            if (r.Id == enviandoRecepcion) { grid = context.FormData.GetValueOrDefault(map.RecepcionGrid!); }
            else if (r.Status == FormResponseStatus.Submitted) { grid = ReadField(r.Data, map.RecepcionGrid!); }
            else { continue; }
            entregas.Add(Filas(grid, map));
            ultimaData = r.Data;
        }
        var filas = OcRecepcion.Consolidar(entregas);

        var hijos = await _db.RequerimientoCompraHijos.Where(h => h.TaskItemId == tid)
            .OrderBy(h => h.CreatedAt).ToListAsync(cancellationToken);
        if (hijos.Count == 0)
        {
            return RuleVerbResult.Ok("La tarea no tiene lineas de Orden de compra: nada que registrar.", 0, autoCompleteStep: autoComplete);
        }
        var reqIds = hijos.Select(h => h.RequerimientoId).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.Where(r => reqIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, cancellationToken);

        var lineas = hijos.Select(h =>
        {
            var p = padres.GetValueOrDefault(h.RequerimientoId);
            return new OcRecepcionLinea(h.Id, RequerimientoClave.Of(p?.ItemId, p?.Descripcion), h.Cantidad);
        }).ToList();
        var res = OcRecepcion.Evaluar(lineas, filas);

        var inv = CultureInfo.InvariantCulture;
        var resumen = new StringBuilder("Recepcion de mercancia registrada:\n");
        var completas = 0;
        foreach (var r in res)
        {
            var h = hijos.First(x => x.Id == r.HijoId);
            var p = padres.GetValueOrDefault(h.RequerimientoId);
            if (r.Completa)
            {
                completas++;
                if (h.Estado == RequerimientoEstado.Ejecutado) { h.Estado = RequerimientoEstado.Cerrado; }
            }
            resumen.Append($"  - {p?.Descripcion ?? "(producto)"}: pedido {r.Pedida.ToString("#,##0.##", inv)}, recibido {r.Recibida.ToString("#,##0.##", inv)}");
            resumen.Append(r.Completa ? " [OK]" : $" [PENDIENTE{(string.IsNullOrWhiteSpace(r.Novedad) ? "" : ": " + r.Novedad!.Trim())}]");
            if (!string.IsNullOrWhiteSpace(r.Observacion)) { resumen.Append($" ({r.Observacion})"); }
            resumen.Append('\n');
        }

        // Rollup: el padre se cierra cuando TODAS sus divisiones estan cerradas.
        foreach (var rid in reqIds)
        {
            var estados = await _db.RequerimientoCompraHijos.AsNoTracking().Where(h => h.RequerimientoId == rid)
                .Select(h => new { h.Id, h.Estado }).ToListAsync(cancellationToken);
            var todasCerradas = estados.All(e => (hijos.FirstOrDefault(x => x.Id == e.Id)?.Estado ?? e.Estado) == RequerimientoEstado.Cerrado);
            if (todasCerradas && padres.TryGetValue(rid, out var pad) && pad.Estado != RequerimientoEstado.Cerrado)
            {
                pad.Estado = RequerimientoEstado.Cerrado;
            }
        }

        var pendientes = res.Count - completas;
        resumen.Append(pendientes == 0
            ? "Todas las lineas recibidas completas y sin novedad."
            : $"{pendientes} linea(s) con novedad o incompletas: quedan pendientes de reposicion.");
        if (entregas.Count > 1) { resumen.Append($" ({entregas.Count} entregas consolidadas)"); }

        // Bitacora sin repetidos: el registro corre al enviar el formulario Y como regla del nodo "Recibo aceptado";
        // si el resumen es identico al ultimo publicado, no se vuelve a escribir.
        var texto = resumen.ToString();
        var ultimo = await _db.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == task.Id && a.ActorName == ActorRecepcion)
            .OrderByDescending(a => a.CreatedAt).Select(a => a.Text).FirstOrDefaultAsync(cancellationToken);
        if (!string.Equals(ultimo, texto, StringComparison.Ordinal))
        {
            _db.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = task.TenantId,
                TaskItemId = task.Id,
                Type = TaskActivityType.Action,
                ActorUserId = context.ExecutedByTenantUserId,
                ActorName = ActorRecepcion,
                Text = texto,
            });
        }

        // Reposicion: al ENVIAR una recepcion que deja lineas pendientes, queda listo el borrador de la siguiente
        // entrega con SOLO lo que falta (si no hay ya un borrador de recepcion abierto en la tarea).
        if (pendientes > 0 && enviandoRecepcion is not null
            && !respuestas.Any(r => r.Id != enviandoRecepcion && r.Status == FormResponseStatus.Draft))
        {
            await SembrarReposicionAsync(map, recDef, task, respuestas.Select(r => r.Reference).ToList(), ultimaData,
                res.Where(r => !r.Completa).Select(r =>
                {
                    var h = hijos.First(x => x.Id == r.HijoId);
                    var p = padres.GetValueOrDefault(h.RequerimientoId);
                    return (Clave: RequerimientoClave.Of(p?.ItemId, p?.Descripcion), Descripcion: p?.Descripcion ?? "(producto)",
                        Cantidad: OcRecepcion.PorReponer(r), Unidad: p?.UnidadMedida);
                }).ToList(), cancellationToken);
        }
        await _db.SaveChangesAsync(cancellationToken);

        return RuleVerbResult.Ok($"{completas} de {res.Count} linea(s) recibidas completas; {pendientes} pendiente(s).",
            completas, autoCompleteStep: autoComplete);
    }

    private const string ActorRecepcion = "Recepcion de compras";

    private static List<OcRecepcionFila> Filas(string? gridValue, OcFormMapDto map) =>
        ParseRows(gridValue).Select(r => new OcRecepcionFila(
                r.GetValueOrDefault(map.RecColClave!) ?? string.Empty,
                OcRecepcion.Num(r.GetValueOrDefault(map.RecColRecibida!)),
                string.IsNullOrWhiteSpace(map.RecColNovedad) ? null : r.GetValueOrDefault(map.RecColNovedad!),
                string.IsNullOrWhiteSpace(map.RecColObservacion) ? null : r.GetValueOrDefault(map.RecColObservacion!)))
            .ToList();

    /// <summary>Crea el borrador de REPOSICION ("{tarea}-{n}", siguiente ordinal) con el encabezado de la ultima
    /// entrega (No. OC, proveedor) y una fila por linea pendiente (clave, descripcion, cantidad por reponer, unidad);
    /// "Recibida" queda vacia para que almacen anote solo lo que llega. Tipos reales del formulario; campos que no
    /// existan se ignoran.</summary>
    private async Task SembrarReposicionAsync(OcFormMapDto map, Guid recDef, TaskItem task, List<string?> referencias,
        string? ultimaData, List<(string Clave, string Descripcion, decimal Cantidad, string? Unidad)> pendientes,
        CancellationToken ct)
    {
        if (pendientes.Count == 0) { return; }
        var tipos = await _db.FormQuestions.AsNoTracking().Where(q => q.DefinitionId == recDef)
            .Select(q => new { q.FieldCode, q.ControlType }).ToListAsync(ct);
        var tipoDe = tipos.GroupBy(t => t.FieldCode).ToDictionary(g => g.Key, g => g.First().ControlType.ToString(), StringComparer.Ordinal);

        var doc = new Dictionary<string, Forms.FormFieldValue>(StringComparer.Ordinal);
        foreach (var campo in new[] { map.RecCampoNumero, map.RecCampoProveedor })
        {
            if (string.IsNullOrWhiteSpace(campo) || !tipoDe.TryGetValue(campo!, out var tipo)) { continue; }
            doc[campo!] = new(ReadField(ultimaData, campo!) ?? string.Empty, tipo);
        }
        var inv = CultureInfo.InvariantCulture;
        var rows = pendientes.Select(l =>
        {
            var row = new Dictionary<string, string?>(StringComparer.Ordinal) { [map.RecColClave!] = l.Clave };
            if (!string.IsNullOrWhiteSpace(map.RecColDescripcion)) { row[map.RecColDescripcion!] = l.Descripcion; }
            if (!string.IsNullOrWhiteSpace(map.RecColPedida)) { row[map.RecColPedida!] = l.Cantidad.ToString("0.##", inv); }
            if (!string.IsNullOrWhiteSpace(map.RecColUnidad)) { row[map.RecColUnidad!] = l.Unidad; }
            return row;
        }).ToList();
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        doc[map.RecepcionGrid!] = new(JsonSerializer.Serialize(rows, web), FormControlType.GridDetail.ToString());

        // Siguiente ordinal de la tarea (mismo criterio que "Crear una copia": max sufijo + 1; el numero base cuenta 1).
        var maxN = 0;
        foreach (var rf in referencias)
        {
            if (string.IsNullOrEmpty(rf)) { continue; }
            var dash = rf.LastIndexOf('-');
            if (dash > 0 && rf[..dash] == task.Number && int.TryParse(rf[(dash + 1)..], out var n)) { maxN = Math.Max(maxN, n); }
            else if (rf == task.Number) { maxN = Math.Max(maxN, 1); }
        }
        _db.FormResponses.Add(new FormResponse
        {
            TenantId = task.TenantId,
            DefinitionId = recDef,
            Reference = $"{task.Number}-{maxN + 1}",
            Status = FormResponseStatus.Draft,
            Data = JsonSerializer.Serialize(doc, web),
        });
    }

    private async Task<Guid?> ResolveTaskAsync(RuleContext context, CancellationToken ct)
    {
        if (context.TaskItemId is Guid t) { return t; }
        if (context.FormResponseId is Guid frId)
        {
            var reference = await _db.FormResponses.AsNoTracking()
                .Where(r => r.Id == frId).Select(r => r.Reference).FirstOrDefaultAsync(ct);
            if (!string.IsNullOrWhiteSpace(reference)) { return await TaskReference.ResolveTaskIdAsync(_db, reference, ct); }
        }
        return null;
    }

    // Valor de un campo en el documento guardado ({ fieldCode: { value, type } }).
    private static string? ReadField(string? data, string fieldCode)
    {
        if (string.IsNullOrWhiteSpace(data)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(data);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) { return null; }
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (!string.Equals(p.Name, fieldCode, StringComparison.Ordinal)) { continue; }
                if (p.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var q in p.Value.EnumerateObject())
                    {
                        if (string.Equals(q.Name, "value", StringComparison.OrdinalIgnoreCase))
                        {
                            return q.Value.ValueKind == JsonValueKind.String ? q.Value.GetString() : q.Value.GetRawText();
                        }
                    }
                    return null;
                }
                return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.GetRawText();
            }
        }
        catch (JsonException) { }
        return null;
    }

    private static List<Dictionary<string, string?>> ParseRows(string? gridValue)
    {
        var result = new List<Dictionary<string, string?>>();
        if (string.IsNullOrWhiteSpace(gridValue)) { return result; }
        try
        {
            using var doc = JsonDocument.Parse(gridValue);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { return result; }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) { continue; }
                var row = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (var prop in el.EnumerateObject())
                {
                    row[prop.Name] = prop.Value.ValueKind switch
                    {
                        JsonValueKind.String => prop.Value.GetString(),
                        JsonValueKind.Null => null,
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        _ => prop.Value.GetRawText()
                    };
                }
                result.Add(row);
            }
        }
        catch (JsonException) { }
        return result;
    }
}
