using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Implementacion de <see cref="IContactWorkflowService"/> (ADR-0056, Fase 1). Aislamiento por el
/// filtro global del DbContext (nunca se filtra a mano por TenantId); el alta estampa el TenantId
/// del contexto. El guardado es atomico (un SaveChanges) y queda auditado. Sin motor de ejecucion:
/// aqui SOLO se persiste la configuracion del disenador.
/// </summary>
public sealed class ContactWorkflowService : IContactWorkflowService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public ContactWorkflowService(IApplicationDbContext db, ITenantContext tenant, IAuditWriter audit,
        TimeProvider? clock = null)
    {
        _db = db;
        _tenant = tenant;
        _audit = audit;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<ContactWorkflowDto?> GetByFiltroAsync(Guid filtroId, CancellationToken cancellationToken = default)
    {
        var wf = await _db.ContactWorkflows.AsNoTracking()
            .Where(w => w.TerceroFiltroId == filtroId)
            .Select(w => new
            {
                w.Id,
                w.TerceroFiltroId,
                w.Nombre,
                w.Activo,
                Steps = w.Steps.OrderBy(s => s.Orden).Select(s => new
                {
                    s.Id,
                    s.StepType,
                    s.Label,
                    s.Orden,
                    s.ParamsJson,
                    s.DailyCap,
                    s.RepeatMode,
                    s.RepeatAfterDays,
                    Schedules = s.Schedules.Select(h => new
                    {
                        h.Id,
                        h.StartDate,
                        h.EndDate,
                        h.StartTime,
                        h.EndTime,
                        h.ActiveDays,
                        h.TemplateId,
                        h.AccountId,
                        h.RepeatEvery,
                        h.PackageSize
                    }).ToList()
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (wf is null) { return null; }

        var steps = wf.Steps.Select(s => new ContactWorkflowStepDto(
            s.Id, s.StepType, s.Label, s.Orden,
            s.StepType == ContactWorkflowStepType.Llamada ? DeserializeCall(s.ParamsJson) : null,
            s.Schedules.Select(h => new ContactWorkflowScheduleDto(
                h.Id, h.StartDate, h.EndDate, h.StartTime, h.EndTime, h.ActiveDays,
                h.TemplateId, h.AccountId, h.RepeatEvery, h.PackageSize)).ToList(),
            s.StepType == ContactWorkflowStepType.WhatsApp ? DeserializeWhatsApp(s.ParamsJson) : null,
            s.StepType == ContactWorkflowStepType.Email ? DeserializeEmail(s.ParamsJson) : null,
            s.StepType == ContactWorkflowStepType.CompletarDatos ? DeserializeEnrich(s.ParamsJson) : null,
            new ContactWorkflowPacing(s.DailyCap, s.RepeatMode, s.RepeatAfterDays))).ToList();

        return new ContactWorkflowDto(wf.Id, wf.TerceroFiltroId, wf.Nombre, wf.Activo, steps);
    }

    public async Task<ContactWorkflowResult<ContactWorkflowDto>> SaveAsync(
        Guid filtroId, SaveContactWorkflowRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId)
        {
            return ContactWorkflowResult<ContactWorkflowDto>.Invalid("No hay tenant activo.");
        }

        // El filtro debe existir para el tenant (el filtro global aplica el aislamiento).
        var filtro = await _db.TerceroFiltros.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == filtroId, cancellationToken);
        if (filtro is null)
        {
            return ContactWorkflowResult<ContactWorkflowDto>.NotFound("El filtro no existe.");
        }

        var steps = request.Steps ?? Array.Empty<SaveContactWorkflowStepRequest>();
        foreach (var s in steps)
        {
            if (!Enum.IsDefined(typeof(ContactWorkflowStepType), s.StepType))
            {
                return ContactWorkflowResult<ContactWorkflowDto>.Invalid("Tipo de accion no valido.");
            }
            // Ritmo (ADR-0256): tope por dia y repeticion al mismo contacto.
            var (_, pacingError) = ContactWorkflowPacing.Normalize(s.Pacing);
            if (pacingError is not null)
            {
                return ContactWorkflowResult<ContactWorkflowDto>.Invalid(pacingError);
            }
            // Completar datos (ADR-0230): sin Colmena o sin agente IA el paso no puede correr; sin dato a buscar
            // no tiene sentido. Se valida aqui para que el error salga al guardar y no como un paso mudo.
            if (s.StepType == ContactWorkflowStepType.CompletarDatos)
            {
                var e = s.Enrich;
                if (e is null || string.IsNullOrWhiteSpace(e.ClientId) || e.AgenteId is null)
                {
                    return ContactWorkflowResult<ContactWorkflowDto>.Invalid(
                        "En 'Completar datos' elige el agente Colmena y el agente IA.");
                }
                if (!e.Telefono && !e.Correo)
                {
                    return ContactWorkflowResult<ContactWorkflowDto>.Invalid(
                        "En 'Completar datos' marca al menos un dato a buscar (telefono o correo).");
                }
            }
        }

        var nombre = string.IsNullOrWhiteSpace(request.Nombre)
            ? $"Acciones de {filtro.Nombre}"
            : request.Nombre.Trim();
        nombre = SurrogateText.SafeTruncate(nombre, 150)!;

        // Carga el workflow existente CON sus hijos para actualizarlos en sitio (upsert por Id).
        var workflow = await _db.ContactWorkflows
            .Include(w => w.Steps).ThenInclude(s => s.Schedules)
            .FirstOrDefaultAsync(w => w.TerceroFiltroId == filtroId, cancellationToken);

        var isNew = workflow is null;
        if (workflow is null)
        {
            workflow = new ContactWorkflow
            {
                TenantId = tenantId,
                TerceroFiltroId = filtroId,
                Nombre = nombre
            };
            _db.ContactWorkflows.Add(workflow);
        }
        else
        {
            workflow.Nombre = nombre;
        }
        workflow.Activo = request.Activo;

        // Upsert por Id (2026-11-15): un paso/ventana que ya existe se ACTUALIZA en sitio. Antes se borraban y
        // recreaban todos, y como ContactWorkflowRun cuelga del paso con cascada, cada guardado borraba el
        // historial de ejecuciones Y reiniciaba el dedupe del dia (re-guardar volvia a enviar a todo el segmento).
        // Solo se borran fisicamente los pasos/ventanas que el usuario quito (son detalle, no agregados).
        var keptStepIds = steps.Where(s => s.Id is Guid).Select(s => s.Id!.Value).ToHashSet();
        foreach (var oldStep in workflow.Steps.Where(x => !keptStepIds.Contains(x.Id)).ToList())
        {
            _db.ContactWorkflowSchedules.RemoveRange(oldStep.Schedules);
            _db.ContactWorkflowSteps.Remove(oldStep);
            workflow.Steps.Remove(oldStep);
        }

        var orden = 0;
        foreach (var s in steps)
        {
            var paramsJson = s.StepType switch
            {
                ContactWorkflowStepType.Llamada => SerializeCall(s.Call),
                ContactWorkflowStepType.WhatsApp => SerializeWhatsApp(s.WhatsApp),
                ContactWorkflowStepType.Email => SerializeEmail(s.Email),
                ContactWorkflowStepType.CompletarDatos => SerializeEnrich(s.Enrich),
                _ => null
            };
            var label = string.IsNullOrWhiteSpace(s.Label) ? DefaultLabel(s.StepType) : s.Label.Trim();

            var step = s.Id is Guid sid ? workflow.Steps.FirstOrDefault(x => x.Id == sid) : null;
            if (step is null)
            {
                step = new ContactWorkflowStep { TenantId = tenantId, ContactWorkflowId = workflow.Id };
                // Add explicito: con Id (Guid v7) ya asignado, descubrirlo solo por la navegacion podria
                // tomarlo como existente (UPDATE de 0 filas).
                _db.ContactWorkflowSteps.Add(step);
                workflow.Steps.Add(step);
            }
            step.StepType = s.StepType;
            step.Label = label;
            step.Orden = orden++;
            step.ParamsJson = paramsJson;
            // Ritmo (ADR-0256): null = conservar el del paso (los llamadores que no lo conocen no lo borran).
            if (ContactWorkflowPacing.Normalize(s.Pacing).Value is { } pacing)
            {
                step.DailyCap = pacing.TopePorDia;
                step.RepeatMode = pacing.Repeticion;
                step.RepeatAfterDays = pacing.RepetirCadaDias;
            }

            var schedules = s.Schedules ?? Array.Empty<SaveContactWorkflowScheduleRequest>();
            var keptSchedIds = schedules.Where(h => h.Id is Guid).Select(h => h.Id!.Value).ToHashSet();
            foreach (var oldSched in step.Schedules.Where(x => !keptSchedIds.Contains(x.Id)).ToList())
            {
                _db.ContactWorkflowSchedules.Remove(oldSched);
                step.Schedules.Remove(oldSched);
            }
            foreach (var h in schedules)
            {
                var sched = h.Id is Guid hid ? step.Schedules.FirstOrDefault(x => x.Id == hid) : null;
                if (sched is null)
                {
                    sched = new ContactWorkflowSchedule { TenantId = tenantId, ContactWorkflowStepId = step.Id };
                    _db.ContactWorkflowSchedules.Add(sched);
                    step.Schedules.Add(sched);
                }
                sched.StartDate = h.StartDate;
                sched.EndDate = h.EndDate;
                sched.StartTime = h.StartTime;
                sched.EndTime = h.EndTime;
                sched.ActiveDays = string.IsNullOrWhiteSpace(h.ActiveDays) ? "1,2,3,4,5" : h.ActiveDays.Trim();
                sched.TemplateId = string.IsNullOrWhiteSpace(h.TemplateId) ? null : h.TemplateId.Trim();
                sched.AccountId = h.AccountId;
                sched.RepeatEvery = h.RepeatEvery;
                sched.PackageSize = h.PackageSize;
            }
        }

        // Fase B (ADR-0190): los formularios de una Llamada IA guardan las respuestas EN EL CONTACTO (TERCERO:{id}),
        // asi que se ofrecen en la ficha del contacto del Directorio (TerceroFormLink, idempotente). Mismo SaveChanges.
        var callForms = steps
            .Where(s => s.StepType == ContactWorkflowStepType.Llamada && s.Call?.Modo == "ia" && s.Call.FormulariosPermitidos is { Count: > 0 })
            .SelectMany(s => s.Call!.FormulariosPermitidos!)
            .Distinct()
            .ToList();
        if (callForms.Count > 0)
        {
            var existingForms = await _db.FormDefinitions.AsNoTracking()
                .Where(f => callForms.Contains(f.Id)).Select(f => f.Id).ToListAsync(cancellationToken);
            var linked = await _db.TerceroFormLinks.AsNoTracking()
                .Where(l => callForms.Contains(l.FormDefinitionId)).Select(l => l.FormDefinitionId).ToListAsync(cancellationToken);
            var nextOrder = (await _db.TerceroFormLinks.Select(l => (int?)l.SortOrder).MaxAsync(cancellationToken) ?? -1) + 1;
            foreach (var formId in existingForms.Except(linked))
            {
                _db.TerceroFormLinks.Add(new TerceroFormLink { TenantId = tenantId, FormDefinitionId = formId, SortOrder = nextOrder++ });
            }
        }

        // Auditoria dentro de la MISMA transaccion (un SaveChanges): CLAUDE.md regla 5.
        _audit.Write(
            _tenant.UserId ?? Guid.Empty,
            isNew ? "contact-workflow.create" : "contact-workflow.update",
            nameof(ContactWorkflow),
            workflow.Id,
            null,
            new { workflow.TerceroFiltroId, workflow.Nombre, workflow.Activo, Steps = steps.Count },
            tenantId);

        await _db.SaveChangesAsync(cancellationToken);

        var dto = await GetByFiltroAsync(filtroId, cancellationToken);
        return dto is null
            ? ContactWorkflowResult<ContactWorkflowDto>.Invalid("No se pudo guardar el workflow.")
            : ContactWorkflowResult<ContactWorkflowDto>.Ok(dto);
    }

    public async Task<IReadOnlyList<ContactWorkflowRunDto>> ListRecentRunsAsync(
        Guid filtroId, int take = 50, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return Array.Empty<ContactWorkflowRunDto>(); }
        take = Math.Clamp(take, 1, 200);

        // Filtro global por tenant en ambas tablas; el contacto se resuelve por Guid plano (sin navegacion).
        var runs = await _db.ContactWorkflowRuns.AsNoTracking()
            .Where(r => r.ContactWorkflowStep!.ContactWorkflow!.TerceroFiltroId == filtroId)
            .OrderByDescending(r => r.DispatchedAtUtc)
            .Take(take)
            .Select(r => new
            {
                r.DispatchedAtUtc,
                r.TerceroId,
                Paso = r.ContactWorkflowStep!.Label,
                r.Channel,
                r.Status,
                r.Attempts,
                r.Error,
                r.DeliveryStatus,
                r.DeliveryDetail,
                r.OpenedAtUtc,
                r.ClickedAtUtc,
                r.ExternalRef
            })
            .ToListAsync(cancellationToken);
        if (runs.Count == 0) { return Array.Empty<ContactWorkflowRunDto>(); }

        // Llamadas IA (ADR-0190): resultado de la ULTIMA llamada de cada run (ExternalRef = call_id de Retell).
        var callIds = runs.Where(r => r.Channel == "voz-ia" && !string.IsNullOrEmpty(r.ExternalRef))
            .Select(r => r.ExternalRef!).Distinct().ToList();
        var calls = callIds.Count == 0
            ? new Dictionary<string, VoiceCall>()
            : await _db.VoiceCalls.AsNoTracking()
                .Where(v => callIds.Contains(v.CallId))
                .ToDictionaryAsync(v => v.CallId, cancellationToken);

        var ids = runs.Select(r => r.TerceroId).Distinct().ToList();
        var nombres = await _db.Terceros.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new { t.Id, t.Nombre })
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, cancellationToken);

        var tz = Scheduling.ScheduledJobRecurrence.ResolveTimeZone(await _db.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.TimeZoneId)
            .FirstOrDefaultAsync(cancellationToken));

        return runs.Select(r => new ContactWorkflowRunDto(
            TimeZoneInfo.ConvertTime(r.DispatchedAtUtc, tz).DateTime,
            nombres.TryGetValue(r.TerceroId, out var n) ? n : "(contacto eliminado)",
            r.Paso,
            r.Channel,
            r.Status,
            r.Attempts,
            // Completar datos (ADR-0230): el resumen de lo hallado ("Telefono ... (Google Maps)") viaja en ExternalRef.
            r.Error ?? (r.Channel == ContactEnrichChannel.Name ? r.ExternalRef : null),
            r.DeliveryStatus,
            r.DeliveryDetail,
            r.OpenedAtUtc is DateTimeOffset o ? TimeZoneInfo.ConvertTime(o, tz).DateTime : null,
            r.ClickedAtUtc is DateTimeOffset k ? TimeZoneInfo.ConvertTime(k, tz).DateTime : null,
            r.ExternalRef is not null && calls.TryGetValue(r.ExternalRef, out var vc) ? ToCallResult(vc, tz) : null)).ToList();
    }

    public async Task<IReadOnlyList<ContactWorkflowStepProgressDto>> GetProgressAsync(
        Guid filtroId, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return Array.Empty<ContactWorkflowStepProgressDto>(); }

        var steps = await _db.ContactWorkflowSteps.AsNoTracking()
            .Where(s => s.ContactWorkflow!.TerceroFiltroId == filtroId)
            .Select(s => new { s.Id, s.DailyCap, s.RepeatMode, s.RepeatAfterDays })
            .ToListAsync(cancellationToken);
        if (steps.Count == 0) { return Array.Empty<ContactWorkflowStepProgressDto>(); }

        var tz = Scheduling.ScheduledJobRecurrence.ResolveTimeZone(await _db.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.TimeZoneId)
            .FirstOrDefaultAsync(cancellationToken));
        var nowUtc = _clock.GetUtcNow();
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, tz).DateTime);
        var (dayStartUtc, dayEndUtc) = ContactWorkflowPacingRules.DayBoundsUtc(localDate, tz);

        var stepIds = steps.Select(s => s.Id).ToList();
        var history = await _db.ContactWorkflowRuns.AsNoTracking()
            .Where(r => stepIds.Contains(r.ContactWorkflowStepId))
            .Select(r => new { r.Id, r.ContactWorkflowStepId, r.TerceroId, r.Status, r.Attempts, r.DispatchedAtUtc })
            .ToListAsync(cancellationToken);
        var byStep = history.ToLookup(r => r.ContactWorkflowStepId);

        return steps.Select(s =>
        {
            var runs = byStep[s.Id]
                .Select(r => new ContactWorkflowPacingRules.HistoryRun(r.Id, r.TerceroId, r.Status, r.Attempts, r.DispatchedAtUtc))
                .ToList();
            var hoy = runs.Count(r => ContactWorkflowPacingRules.ConsumesQuota(r.Status)
                && r.DispatchedAtUtc >= dayStartUtc && r.DispatchedAtUtc < dayEndUtc);
            var alcanzados = ContactWorkflowPacingRules.Reached(runs, s.RepeatMode, s.RepeatAfterDays, nowUtc, dayStartUtc);
            return new ContactWorkflowStepProgressDto(s.Id, hoy, s.DailyCap, alcanzados);
        }).ToList();
    }

    private static ContactWorkflowCallResultDto ToCallResult(VoiceCall vc, TimeZoneInfo tz)
        => new(
            Voice.VoiceCallOutcomes.Classify(vc.Status, vc.DisconnectionReason),
            Voice.VoiceCallOutcomes.ReasonText(vc.DisconnectionReason),
            vc.DurationSeconds,
            Voice.RetellVoiceService.ExtractAnalysisSummary(vc.AnalysisJson),
            Voice.RetellVoiceService.ExtractCallSuccessful(vc.AnalysisJson),
            vc.RecordingUrl,
            vc.TranscriptText,
            vc.CostUsd,
            vc.StartedAt is DateTimeOffset st ? TimeZoneInfo.ConvertTime(st, tz).DateTime : null);

    private static string DefaultLabel(ContactWorkflowStepType type) => type switch
    {
        ContactWorkflowStepType.Conectar => "Conectar",
        ContactWorkflowStepType.MensajeRed => "Mensaje Red",
        ContactWorkflowStepType.WhatsApp => "WhatsApp",
        ContactWorkflowStepType.Email => "E-mail",
        ContactWorkflowStepType.Llamada => "Llamada CRM",
        ContactWorkflowStepType.CompletarDatos => "Completar datos",
        _ => "Paso"
    };

    private static string? SerializeCall(ContactWorkflowCallParams? call)
    {
        if (call is null) { return null; }
        var vacioCrm = string.IsNullOrWhiteSpace(call.Comercial) && string.IsNullOrWhiteSpace(call.Prioridad)
            && string.IsNullOrWhiteSpace(call.Categoria) && string.IsNullOrWhiteSpace(call.Subcategoria);
        // Config IA: modo/agente/prompt extra/objetivo/formularios. Si tambien esta vacia, el paso no
        // tiene parametros (se guarda null); si hay algo (CRM O IA), se serializa completo.
        var vacioIa = string.IsNullOrWhiteSpace(call.Modo) && call.AgenteId is null
            && string.IsNullOrWhiteSpace(call.PromptExtra) && string.IsNullOrWhiteSpace(call.Objetivo)
            && (call.FormulariosPermitidos is null || call.FormulariosPermitidos.Count == 0);
        if (vacioCrm && vacioIa)
        {
            return null;
        }
        // Reintentos por "no contesto" (ADR-0190): se guardan ya acotados (0..5 extra; 5..240 min entre intentos).
        var retries = Voice.VoiceCallOutcomes.ClampRetries(call.Reintentos);
        call = call with
        {
            Reintentos = retries > 0 ? retries : null,
            ReintentarCadaMin = retries > 0 ? Voice.VoiceCallOutcomes.ClampRetryMinutes(call.ReintentarCadaMin) : null
        };
        return JsonSerializer.Serialize(call, JsonOpts);
    }

    private static string? SerializeWhatsApp(ContactWorkflowWhatsAppParams? wa)
    {
        if (wa is null) { return null; }
        var texto = string.IsNullOrWhiteSpace(wa.Texto) ? null : wa.Texto.Trim();
        var vars = wa.Variables?
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());
        if (wa.LineaId is null && texto is null && wa.PlantillaId is null && (vars is null || vars.Count == 0))
        {
            return null;
        }
        return JsonSerializer.Serialize(
            new ContactWorkflowWhatsAppParams(wa.LineaId, texto, wa.PlantillaId, vars is { Count: > 0 } ? vars : null), JsonOpts);
    }

    /// <summary>Remitente del paso E-mail (ADR-0185). Null si no se configuro nada (usa el del servidor).</summary>
    internal static string? SerializeEmail(ContactWorkflowEmailParams? email)
    {
        if (email is null) { return null; }
        static string? Clean(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : SurrogateText.SafeTruncate(v.Trim(), max);
        var p = new ContactWorkflowEmailParams(Clean(email.RemitenteNombre, 120), Clean(email.RemitenteCorreo, 200), Clean(email.ResponderA, 200));
        return p.RemitenteNombre is null && p.RemitenteCorreo is null && p.ResponderA is null
            ? null
            : JsonSerializer.Serialize(p, JsonOpts);
    }

    /// <summary>Parametros del paso Completar datos (ADR-0230). Siempre se guardan (aunque esten incompletos) para
    /// que el disenador los recupere; el motor no encola si falta la Colmena o el agente.</summary>
    internal static string? SerializeEnrich(ContactWorkflowEnrichParams? p)
    {
        if (p is null) { return null; }
        var clientId = string.IsNullOrWhiteSpace(p.ClientId) ? null : p.ClientId.Trim();
        var pais = string.IsNullOrWhiteSpace(p.Pais) ? null : SurrogateText.SafeTruncate(p.Pais.Trim(), 60);
        return JsonSerializer.Serialize(new ContactWorkflowEnrichParams(clientId, p.AgenteId, p.Telefono, p.Correo, pais), JsonOpts);
    }

    /// <summary>Lee los parametros del paso Completar datos (ADR-0230). Null si no hay o el JSON es invalido.</summary>
    public static ContactWorkflowEnrichParams? DeserializeEnrich(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try { return JsonSerializer.Deserialize<ContactWorkflowEnrichParams>(json, JsonOpts); }
        catch (JsonException) { return null; }
    }

    internal static ContactWorkflowEmailParams? DeserializeEmail(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try { return JsonSerializer.Deserialize<ContactWorkflowEmailParams>(json, JsonOpts); }
        catch (JsonException) { return null; }
    }

    private static ContactWorkflowWhatsAppParams? DeserializeWhatsApp(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            return JsonSerializer.Deserialize<ContactWorkflowWhatsAppParams>(json, JsonOpts);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ContactWorkflowCallParams? DeserializeCall(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            return JsonSerializer.Deserialize<ContactWorkflowCallParams>(json, JsonOpts);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
