using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Implementacion de IWhatsAppTemplateService (plantillas HSM, ADR-0029). Aislamiento por tenant
/// via filtro global. Unica por (Name, Language) por tenant (validado con mensaje claro + indice
/// unico como defensa en profundidad). Auditoria en las acciones sensibles.
///
/// Integracion con YCloud (ADR-0029): para lineas YCloud, Submit CREA la plantilla de verdad via API
/// (compila el cuerpo tokens {{x}} -> {{1}}..{{n}} + ejemplos, ver WhatsAppTemplateComponents) y guarda
/// ProviderTemplateId + estado. Para otros proveedores (Cloud/Evolution/Emulator) o lineas sin
/// credenciales, Submit conserva la transicion LOCAL (stub). SyncStatus/SyncPending (ADR-0184) traen el
/// estado de aprobacion desde YCloud o Gupshup (ADR-0215; solo estado; el contenido lo reconcilia
/// ImportFromProviderAsync). Gupshup partner tambien CREA la plantilla al someter.
/// </summary>
public sealed class WhatsAppTemplateService : IWhatsAppTemplateService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _timeProvider;
    private readonly IYCloudApiClient _ycloud;
    private readonly ISecretProtector _secretProtector;
    private readonly IWhatsAppConnectorService _connector;
    private readonly IGupshupApiClient _gupshup;

    public WhatsAppTemplateService(IApplicationDbContext db, ITenantContext tenantContext,
        IAuditWriter audit, TimeProvider timeProvider, IYCloudApiClient ycloud, ISecretProtector secretProtector,
        IWhatsAppConnectorService connector, IGupshupApiClient gupshup)
    {
        _db = db;
        _tenantContext = tenantContext;
        _audit = audit;
        _timeProvider = timeProvider;
        _ycloud = ycloud;
        _secretProtector = secretProtector;
        _connector = connector;
        _gupshup = gupshup;
    }

    public IReadOnlyList<WhatsAppTemplateVariableDef> Catalog() => WhatsAppTemplateVariableCatalog.All;

    public async Task<IReadOnlyList<WhatsAppTemplateDto>> ListAsync(
        bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _db.WhatsAppTemplates.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }
        var rows = await query
            .OrderByDescending(t => t.UpdatedAt).ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var lineNames = await LineNamesAsync(rows, cancellationToken);
        return rows.Select(t => Map(t, lineNames)).ToList();
    }

    public async Task<WhatsAppTemplateDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var t = await _db.WhatsAppTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (t is null) { return null; }
        var lineNames = await LineNamesAsync([t], cancellationToken);
        return Map(t, lineNames);
    }

    public async Task<WhatsAppTemplateResult<WhatsAppTemplateDto>> CreateAsync(
        SaveWhatsAppTemplateRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("No hay tenant activo.");
        }
        var validation = WhatsAppTemplateCalculations.ValidateSave(request);
        if (validation is not null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(validation);
        }

        var name = WhatsAppTemplateCalculations.NormalizeName(request.Name);
        var language = request.Language.Trim();
        // Choque con el indice unico (TenantId, Name, Language): reporta Conflict tipado.
        if (await _db.WhatsAppTemplates.AnyAsync(x => x.Name == name && x.Language == language, cancellationToken))
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Conflict(
                $"Ya existe una plantilla '{name}' en idioma '{language}'.");
        }

        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.WhatsAppLineId, cancellationToken);
        if (line is null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("La linea de WhatsApp elegida no existe.");
        }

        var template = new WhatsAppTemplate { TenantId = tenantId, Status = WhatsAppTemplateStatus.Draft };
        Apply(template, request, name, language, line);

        _db.WhatsAppTemplates.Add(template);
        _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.create", nameof(WhatsAppTemplate), template.Id,
            previousValue: null, newValue: new { template.Name, template.Language, Category = template.Category.ToString() }, tenantId: tenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
    }

    public async Task<WhatsAppTemplateResult<WhatsAppTemplateDto>> UpdateAsync(
        Guid id, SaveWhatsAppTemplateRequest request, CancellationToken cancellationToken = default)
    {
        var template = await _db.WhatsAppTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (template is null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.NotFound("La plantilla no existe.");
        }
        // Evolution NO usa HSM de Meta: no hay estado "aprobado por Meta" que congele la plantilla, asi que
        // se puede editar SIEMPRE. El candado de "solo borrador/rechazada" aplica a YCloud/Cloud (HSM real).
        var lineProvider = await _db.WhatsAppLines.AsNoTracking()
            .Where(l => l.Id == template.WhatsAppLineId).Select(l => (WhatsAppProvider?)l.Provider)
            .FirstOrDefaultAsync(cancellationToken);
        var isEvolution = lineProvider == WhatsAppProvider.Evolution || template.Provider == WhatsAppProvider.Evolution;
        if (!isEvolution && !WhatsAppTemplateCalculations.CanEdit(template.Status))
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(
                "Solo se pueden editar plantillas en borrador o rechazadas.");
        }
        var validation = WhatsAppTemplateCalculations.ValidateSave(request);
        if (validation is not null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(validation);
        }

        var name = WhatsAppTemplateCalculations.NormalizeName(request.Name);
        var language = request.Language.Trim();
        if (await _db.WhatsAppTemplates.AnyAsync(
                x => x.Id != id && x.Name == name && x.Language == language, cancellationToken))
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Conflict(
                $"Ya existe otra plantilla '{name}' en idioma '{language}'.");
        }

        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.WhatsAppLineId, cancellationToken);
        if (line is null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("La linea de WhatsApp elegida no existe.");
        }

        Apply(template, request, name, language, line);
        // Al reeditar una plantilla rechazada, vuelve a borrador y se limpia el motivo.
        if (template.Status == WhatsAppTemplateStatus.Rejected)
        {
            template.Status = WhatsAppTemplateStatus.Draft;
            template.RejectionReason = null;
        }
        _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.update", nameof(WhatsAppTemplate), template.Id,
            previousValue: null, newValue: new { template.Name, template.Language, Category = template.Category.ToString() }, tenantId: template.TenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
    }

    public async Task<WhatsAppTemplateResult<bool>> SetActiveAsync(
        Guid id, bool active, CancellationToken cancellationToken = default)
    {
        var template = await _db.WhatsAppTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (template is null)
        {
            return WhatsAppTemplateResult<bool>.NotFound("La plantilla no existe.");
        }
        template.IsActive = active;
        _audit.Write(_tenantContext.UserId ?? Guid.Empty, active ? "wa-template.restore" : "wa-template.archive",
            nameof(WhatsAppTemplate), template.Id,
            previousValue: null, newValue: new { template.Name, IsActive = active }, tenantId: template.TenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return WhatsAppTemplateResult<bool>.Ok(true);
    }

    public async Task<WhatsAppTemplateResult<WhatsAppTemplateDto>> SubmitAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var template = await _db.WhatsAppTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (template is null)
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.NotFound("La plantilla no existe.");
        }
        if (!WhatsAppTemplateCalculations.CanSubmit(template.Status))
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(
                "Solo se pueden someter plantillas en borrador o rechazadas.");
        }
        if (string.IsNullOrWhiteSpace(template.BodyText))
        {
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("El cuerpo es obligatorio.");
        }

        // Linea por la que se somete (define WABA + credenciales). Con YCloud se CREA de verdad la
        // plantilla via API (ADR-0029 saldado); con otros proveedores se conserva la transicion local (stub).
        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == template.WhatsAppLineId, cancellationToken);
        var viaYCloud = line is { Provider: WhatsAppProvider.YCloud }
            && !string.IsNullOrWhiteSpace(line.YCloudApiKeyEncrypted)
            && !string.IsNullOrWhiteSpace(line.YCloudWabaId);

        if (viaYCloud)
        {
            string apiKey;
            try { apiKey = _secretProtector.Unprotect(line!.YCloudApiKeyEncrypted!); }
            catch { return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("No se pudo leer la API key de la linea."); }

            var components = WhatsAppTemplateComponents.Build(template);
            var category = WhatsAppTemplateComponents.MetaCategory(template.Category);
            var created = await _ycloud.CreateTemplateAsync(
                apiKey, line.YCloudWabaId!, template.Name, template.Language, category, components, null, cancellationToken);
            if (!created.IsSuccess)
            {
                // No cambiamos el estado: queda en Draft para corregir y reintentar.
                return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(
                    $"YCloud no acepto la plantilla: {created.Error ?? "error desconocido"}");
            }

            template.ProviderTemplateId = string.IsNullOrWhiteSpace(created.Id) ? template.ProviderTemplateId : created.Id;
            template.WabaId = line.YCloudWabaId;
            template.Provider = WhatsAppProvider.YCloud;
            template.Status = MapProviderStatus(created.Status);
            template.SubmittedAt = _timeProvider.GetUtcNow();
            template.RejectionReason = null;
            _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.submit", nameof(WhatsAppTemplate), template.Id,
                previousValue: null,
                newValue: new { template.Name, Status = template.Status.ToString(), Provider = "YCloud", template.ProviderTemplateId },
                tenantId: template.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
        }

        // Gupshup (ADR-0215): partner CREA la plantilla por API; self-serve se crea en el panel de Gupshup.
        if (line is { Provider: WhatsAppProvider.Gupshup })
        {
            var gs = GupshupCredsOf(line);
            if (gs is null)
            {
                return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid("La linea Gupshup no tiene credenciales completas.");
            }
            if (!gs.IsPartner)
            {
                return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(
                    "Con cuenta Gupshup self-serve la plantilla se crea en el panel de Gupshup (gupshup.io). Luego usa 'Importar desde proveedor' para traerla con su estado.");
            }
            var created = await _gupshup.CreateTemplateAsync(gs, GupshupPayloads.BuildDraft(template), cancellationToken);
            if (!created.IsSuccess)
            {
                return WhatsAppTemplateResult<WhatsAppTemplateDto>.Invalid(
                    $"Gupshup no acepto la plantilla: {created.Error ?? "error desconocido"}");
            }
            template.ProviderTemplateId = string.IsNullOrWhiteSpace(created.Id) ? template.ProviderTemplateId : created.Id;
            template.Provider = WhatsAppProvider.Gupshup;
            template.Status = MapProviderStatus(created.Status);
            template.SubmittedAt = _timeProvider.GetUtcNow();
            template.RejectionReason = null;
            _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.submit", nameof(WhatsAppTemplate), template.Id,
                previousValue: null,
                newValue: new { template.Name, Status = template.Status.ToString(), Provider = "Gupshup", template.ProviderTemplateId },
                tenantId: template.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
        }

        // Evolution NO usa HSM de Meta: no hay revision que esperar -> la plantilla queda APROBADA de una,
        // lista para que el flujo/agente la envie (se renderiza a texto libre al enviar). Sin Meta, sin cola.
        if (line is { Provider: WhatsAppProvider.Evolution })
        {
            template.Status = WhatsAppTemplateStatus.Approved;
            template.Provider = WhatsAppProvider.Evolution;
            template.SubmittedAt = _timeProvider.GetUtcNow();
            template.ReviewedAt = _timeProvider.GetUtcNow();
            template.RejectionReason = null;
            _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.submit", nameof(WhatsAppTemplate), template.Id,
                previousValue: null, newValue: new { template.Name, Status = template.Status.ToString(), Provider = "Evolution" }, tenantId: template.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
        }

        // Cloud/Emulator o linea sin credenciales: transicion local (stub historico).
        template.Status = WhatsAppTemplateStatus.Submitted;
        template.SubmittedAt = _timeProvider.GetUtcNow();
        template.RejectionReason = null;
        _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.submit", nameof(WhatsAppTemplate), template.Id,
            previousValue: null, newValue: new { template.Name, Status = template.Status.ToString(), Provider = "local" }, tenantId: template.TenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return WhatsAppTemplateResult<WhatsAppTemplateDto>.Ok((await GetAsync(template.Id, cancellationToken))!);
    }

    public async Task<WhatsAppTemplateResult<bool>> TestSendAsync(Guid id, string phone, IReadOnlyList<string>? values = null, string? headerMediaUrl = null, IReadOnlyList<WhatsAppTestButtonValue>? buttonValues = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return WhatsAppTemplateResult<bool>.Invalid("Indica el numero de WhatsApp de prueba.");
        }
        var t = await _db.WhatsAppTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (t is null) { return WhatsAppTemplateResult<bool>.NotFound("La plantilla no existe."); }
        if (!t.IsActive) { return WhatsAppTemplateResult<bool>.Invalid("La plantilla esta archivada."); }

        // Prueba: se envia la plantilla a un numero con los valores QUE INDIQUE el usuario (o, si no vienen,
        // los EJEMPLOS de la definicion). En YCloud debe estar Aprobada; en Evolution se renderiza al vuelo.
        var sendValues = values is { Count: > 0 } ? values : ExampleValues(t.VariablesJson);
        // El ARCHIVO del encabezado (imagen/documento) se puede APORTAR aqui: las plantillas importadas de YCloud
        // llegan SIN media (Meta no la expone al listar) y Meta la exige en cada envio. Si se pasa headerMediaUrl,
        // se usa esa; si no, la guardada en la plantilla.
        var (headerType, headerUrl) = ResolveTestHeader(t, headerMediaUrl);
        var actor = _tenantContext.UserId ?? Guid.Empty;
        // Botones URL DINAMICOS: se usan los valores que ESCRIBIO el usuario (indice -> sufijo); los que deje en
        // blanco se rellenan con un placeholder para que Meta acepte el envio (todo boton dinamico exige parametro).
        var valuesByIndex = buttonValues is { Count: > 0 }
            ? buttonValues.GroupBy(b => b.Index).ToDictionary(g => g.Key, g => g.Last().Text)
            : null;
        var urlButtons = WhatsAppButtonComposer.BuildTestButtonParams(t.ButtonsJson, valuesByIndex, "prueba");
        var res = await _connector.SendTemplateAsync(t.WhatsAppLineId, phone.Trim(), t.Name, t.Language, sendValues, actor,
            headerType, headerUrl, urlButtons: urlButtons, cancellationToken: cancellationToken);
        return res.Ok
            ? WhatsAppTemplateResult<bool>.Ok(true)
            : WhatsAppTemplateResult<bool>.Invalid(res.Error ?? "No se pudo enviar la prueba.");
    }

    // VariablesJson usa PascalCase ("Token"/"Example"); PropertyNameCaseInsensitive lo lee sin importar la caja.
    private static readonly JsonSerializerOptions VarJsonOpts = new() { PropertyNameCaseInsensitive = true };

    // Valores de EJEMPLO de las variables, en el orden de VariablesJson (cae al nombre del token si no hay ejemplo).
    private static List<string> ExampleValues(string? variablesJson)
    {
        if (string.IsNullOrWhiteSpace(variablesJson)) { return new List<string>(); }
        try
        {
            var vars = JsonSerializer.Deserialize<List<WhatsAppTemplateVariable>>(variablesJson, VarJsonOpts);
            return vars?.Select(v => !string.IsNullOrWhiteSpace(v.Example) ? v.Example : (v.Token ?? string.Empty)).ToList()
                ?? new List<string>();
        }
        catch (JsonException) { return new List<string>(); }
    }

    // Resuelve el encabezado de media para la prueba: usa la URL aportada (overrideUrl) o la guardada. Si no hay
    // ninguna, se envia sin header de media (Meta rechazaria una plantilla de header de media sin la media).
    private static (string? Type, string? Url) ResolveTestHeader(WhatsAppTemplate t, string? overrideUrl)
    {
        var url = string.IsNullOrWhiteSpace(overrideUrl) ? t.HeaderMediaUrl : overrideUrl!.Trim();
        if (string.IsNullOrWhiteSpace(url)) { return (null, null); }
        return t.HeaderType switch
        {
            WhatsAppTemplateHeaderType.Image => ("image", url),
            WhatsAppTemplateHeaderType.Document => ("document", url),
            WhatsAppTemplateHeaderType.Video => ("video", url),
            _ => (null, null)
        };
    }

    /// <summary>Mapea el estado que devuelve YCloud/Meta al enum interno. PENDING/otros -> Submitted.</summary>
    private static WhatsAppTemplateStatus MapProviderStatus(string? providerStatus)
    {
        var s = (providerStatus ?? "").Trim().ToUpperInvariant();
        if (s.Contains("APPROVED")) { return WhatsAppTemplateStatus.Approved; }
        if (s.Contains("REJECTED")) { return WhatsAppTemplateStatus.Rejected; }
        if (s.Contains("PAUSED")) { return WhatsAppTemplateStatus.Paused; }
        if (s.Contains("DISABLED")) { return WhatsAppTemplateStatus.Disabled; }
        return WhatsAppTemplateStatus.Submitted; // PENDING / IN_APPEAL / vacio
    }

    public async Task<WhatsAppTemplateResult<WhatsAppStatusSyncReport>> SyncStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var t = await _db.WhatsAppTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (t is null)
        {
            return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.NotFound("La plantilla no existe.");
        }
        if (!WhatsAppProviderRules.IsBsp(t.Provider))
        {
            return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.Invalid(
                "Solo las plantillas de lineas YCloud o Gupshup tienen estado de aprobacion en Meta para consultar.");
        }
        var report = await SyncCoreAsync([t], cancellationToken);
        return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.Ok(report);
    }

    public async Task<WhatsAppTemplateResult<WhatsAppStatusSyncReport>> SyncPendingAsync(CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is null)
        {
            return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.Invalid("No hay tenant activo.");
        }
        var pending = await _db.WhatsAppTemplates
            .Where(t => t.IsActive && t.Status == WhatsAppTemplateStatus.Submitted
                && (t.Provider == WhatsAppProvider.YCloud || t.Provider == WhatsAppProvider.Gupshup))
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.Ok(WhatsAppStatusSyncReport.Empty);
        }
        return WhatsAppTemplateResult<WhatsAppStatusSyncReport>.Ok(await SyncCoreAsync(pending, cancellationToken));
    }

    public async Task<IReadOnlyList<Guid>> FindTenantsWithPendingTemplatesAsync(CancellationToken cancellationToken = default)
        // IgnoreQueryFilters: barrido de PLATAFORMA del worker (solo ids). Cada sincronizacion posterior va
        // acotada al tenant dueno via AmbientTenantContext + filtro global.
        => await _db.WhatsAppTemplates.IgnoreQueryFilters()
            .Where(t => t.IsActive && t.Status == WhatsAppTemplateStatus.Submitted
                && (t.Provider == WhatsAppProvider.YCloud || t.Provider == WhatsAppProvider.Gupshup))
            .Select(t => t.TenantId)
            .Distinct()
            .ToListAsync(cancellationToken);

    /// <summary>Una llamada de listado por linea YCloud; reconcilia solo el estado de las plantillas pedidas.</summary>
    private async Task<WhatsAppStatusSyncReport> SyncCoreAsync(IReadOnlyList<WhatsAppTemplate> templates, CancellationToken cancellationToken)
    {
        var changes = new List<WhatsAppStatusChange>();
        var messages = new List<string>();
        var checkedCount = 0;
        var now = _timeProvider.GetUtcNow();

        var lineIds = templates.Select(t => t.WhatsAppLineId).Distinct().ToList();
        var lines = await _db.WhatsAppLines.AsNoTracking()
            .Where(l => lineIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, cancellationToken);

        foreach (var group in templates.GroupBy(t => t.WhatsAppLineId))
        {
            if (!lines.TryGetValue(group.Key, out var line) || !WhatsAppProviderRules.IsBsp(line.Provider))
            {
                messages.Add($"{group.Count()} plantilla(s) sin linea YCloud/Gupshup: no se consulto su estado.");
                continue;
            }

            var listed = await ListRemoteAsync(line, cancellationToken);
            if (listed.Error is not null)
            {
                messages.Add($"Linea {line.InstanceName}: {listed.Error}");
                continue;
            }
            var provider = WhatsAppProviderRules.Label(line.Provider);

            foreach (var t in group)
            {
                checkedCount++;
                var remote = WhatsAppTemplateStatusSync.FindRemote(t, listed.Items);
                if (remote is null)
                {
                    messages.Add($"'{t.Name}' ({t.Language}) no aparece en la cuenta de {provider} (pudo borrarse en Meta).");
                    continue;
                }
                var change = WhatsAppTemplateStatusSync.Apply(t, remote, now);
                if (change is null) { continue; }
                changes.Add(change);
                _audit.Write(_tenantContext.UserId ?? Guid.Empty, "wa-template.status-sync", nameof(WhatsAppTemplate), t.Id,
                    previousValue: new { Status = change.From.ToString() },
                    newValue: new { Status = change.To.ToString(), change.Reason, t.ProviderTemplateId },
                    tenantId: t.TenantId);
            }
        }

        // Tambien persiste el id del proveedor completado en silencio (sin cambio de estado).
        await _db.SaveChangesAsync(cancellationToken);
        return new WhatsAppStatusSyncReport(checkedCount, changes, messages);
    }

    public async Task<WhatsAppTemplateResult<WhatsAppImportReport>> ImportFromProviderAsync(
        Guid whatsAppLineId, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return WhatsAppTemplateResult<WhatsAppImportReport>.Invalid("No hay tenant activo.");
        }
        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == whatsAppLineId, cancellationToken);
        if (line is null)
        {
            return WhatsAppTemplateResult<WhatsAppImportReport>.NotFound("La linea de WhatsApp no existe.");
        }
        if (!WhatsAppProviderRules.IsBsp(line.Provider))
        {
            return WhatsAppTemplateResult<WhatsAppImportReport>.Invalid("La linea elegida no es de YCloud ni de Gupshup.");
        }

        var listed = await ListRemoteAsync(line, cancellationToken);
        if (listed.Error is not null)
        {
            return WhatsAppTemplateResult<WhatsAppImportReport>.Invalid(listed.Error);
        }

        // Upsert por (Name, Language). Se traen TODAS las del tenant (incl. inactivas) para respetar el
        // indice unico (TenantId, Name, Language).
        var rows = await _db.WhatsAppTemplates.ToListAsync(cancellationToken);
        var byKey = rows.ToDictionary(t => (t.Name.ToLowerInvariant(), (t.Language ?? "").ToLowerInvariant()));

        int imported = 0, updated = 0, unchanged = 0, skipped = 0;
        var messages = new List<string>();

        foreach (var it in listed.Items)
        {
            var name = WhatsAppTemplateCalculations.NormalizeName(it.Name);
            var language = string.IsNullOrWhiteSpace(it.Language) ? "es" : it.Language!.Trim();
            var body = it.BodyText?.Trim() ?? string.Empty;
            if (body.Length == 0)
            {
                skipped++;
                messages.Add($"'{name}' ({language}): sin cuerpo, se omitio.");
                continue;
            }
            var category = MapCategory(it.Category);
            var status = MapStatus(it.Status);
            var headerType = MapHeaderType(it.HeaderFormat);
            var headerText = string.IsNullOrWhiteSpace(it.HeaderText) ? null : it.HeaderText!.Trim();
            var footerText = string.IsNullOrWhiteSpace(it.FooterText) ? null : it.FooterText!.Trim();
            var variablesJson = BuildPositionalVariablesJson(it.VariableExamples);
            var buttonsJson = BuildButtonsJson(it.Buttons);
            var rejection = status == WhatsAppTemplateStatus.Rejected ? it.RejectedReason : null;

            if (byKey.TryGetValue((name.ToLowerInvariant(), language.ToLowerInvariant()), out var existing))
            {
                var before = Fingerprint(existing);
                // Plantilla creada desde el sistema (tokens con nombre) cuyo cuerpo Meta devuelve en {{1}},{{2}}...:
                // se conservan el cuerpo y las variables con NOMBRE (los emisores buscan por nombre); solo se
                // reconcilian estado, id y demas. Si el cuerpo cambio de verdad, se toma el de Meta.
                var keepFriendly = WhatsAppTemplateComponents.HasFriendlyTokensFor(existing.BodyText, existing.VariablesJson, body);
                existing.Category = category;
                existing.Status = status;
                existing.HeaderType = headerType;
                existing.HeaderText = headerText;
                if (!keepFriendly)
                {
                    existing.BodyText = body;
                    existing.VariablesJson = variablesJson;
                }
                existing.FooterText = footerText;
                existing.ButtonsJson = buttonsJson;
                existing.Provider = line.Provider;
                existing.WhatsAppLineId = line.Id;
                existing.WabaId = line.Provider == WhatsAppProvider.YCloud ? line.YCloudWabaId : null;
                existing.ProviderTemplateId = it.Id;
                existing.RejectionReason = rejection;
                if (Fingerprint(existing) == before) { unchanged++; } else { updated++; }
            }
            else
            {
                _db.WhatsAppTemplates.Add(new WhatsAppTemplate
                {
                    TenantId = tenantId,
                    Name = name,
                    Language = language,
                    Category = category,
                    HeaderType = headerType,
                    HeaderText = headerText,
                    BodyText = body,
                    FooterText = footerText,
                    VariablesJson = variablesJson,
                    ButtonsJson = buttonsJson,
                    Provider = line.Provider,
                    WhatsAppLineId = line.Id,
                    WabaId = line.Provider == WhatsAppProvider.YCloud ? line.YCloudWabaId : null,
                    Status = status,
                    ProviderTemplateId = it.Id,
                    RejectionReason = rejection,
                    IsActive = true
                });
                imported++;
            }
        }

        _audit.Write(_tenantContext.UserId ?? Guid.Empty,
            line.Provider == WhatsAppProvider.Gupshup ? "wa-template.import-gupshup" : "wa-template.import-ycloud",
            nameof(WhatsAppTemplate), line.Id,
            previousValue: null, newValue: new { imported, updated, unchanged, skipped, line = line.InstanceName }, tenantId: tenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return WhatsAppTemplateResult<WhatsAppImportReport>.Ok(
            new WhatsAppImportReport(imported, updated, unchanged, skipped, messages));
    }

    // ===== Helpers ============================================================

    private sealed record RemoteList(IReadOnlyList<WhatsAppRemoteTemplate> Items, string? Error);

    /// <summary>Plantillas de la cuenta del proveedor de la linea (YCloud por WABA, Gupshup por App ID). Error no
    /// nulo (con mensaje para el usuario) si faltan credenciales o el proveedor no respondio.</summary>
    private async Task<RemoteList> ListRemoteAsync(WhatsAppLine line, CancellationToken ct)
    {
        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new RemoteList([], "La linea Gupshup no tiene credenciales completas (App ID, numero y API key/token)."); }
            var gl = await _gupshup.ListTemplatesAsync(gs, ct);
            return gl.IsSuccess ? new RemoteList(gl.Items, null) : new RemoteList([], $"Gupshup: {gl.Error ?? "no se pudieron listar las plantillas."}");
        }

        if (string.IsNullOrWhiteSpace(line.YCloudApiKeyEncrypted))
        {
            return new RemoteList([], "La linea no tiene API key de YCloud configurada.");
        }
        if (string.IsNullOrWhiteSpace(line.YCloudWabaId))
        {
            return new RemoteList([], "La linea no tiene WABA de YCloud detectado; conecta/verifica la linea primero.");
        }
        string apiKey;
        try { apiKey = _secretProtector.Unprotect(line.YCloudApiKeyEncrypted!); }
        catch { return new RemoteList([], "No se pudo leer la API key de la linea."); }
        var yl = await _ycloud.ListTemplatesAsync(apiKey, line.YCloudWabaId!, ct);
        return yl.IsSuccess ? new RemoteList(yl.Items, null) : new RemoteList([], $"YCloud: {yl.Error ?? "no se pudieron listar las plantillas."}");
    }

    private GupshupCreds? GupshupCredsOf(WhatsAppLine line)
    {
        if (string.IsNullOrWhiteSpace(line.GupshupApiKeyEncrypted) || string.IsNullOrWhiteSpace(line.GupshupAppId)
            || string.IsNullOrWhiteSpace(line.GupshupSourcePhone)) { return null; }
        try
        {
            return new GupshupCreds(GupshupModes.Normalize(line.GupshupMode), line.GupshupAppId!, line.GupshupAppName,
                line.GupshupSourcePhone!, _secretProtector.Unprotect(line.GupshupApiKeyEncrypted!));
        }
        catch { return null; }
    }

    // Huella de los campos que el import puede cambiar (para distinguir "actualizada" de "sin cambios").
    // Los botones se guardan en camelCase (type/text/url/phoneNumber/hasUrlVariable); al leerlos toleramos
    // cualquier casing por robustez.
    private static readonly JsonSerializerOptions ButtonsJsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static string Fingerprint(WhatsAppTemplate t)
        => string.Join("|", t.Category, t.Status, t.HeaderType, t.HeaderText, t.BodyText, t.FooterText,
            t.VariablesJson, t.ButtonsJson, t.ProviderTemplateId, t.RejectionReason, t.WabaId);

    /// <summary>Serializa los botones importados de Meta a JSON (o null si no hay). Se guarda tal cual para
    /// mostrarlos en el admin; Meta los pinta al entregar (no viajan en el envio salvo el sufijo dinamico).</summary>
    private static string? BuildButtonsJson(IReadOnlyList<WhatsAppTemplateButtonInfo>? buttons)
    {
        if (buttons is null || buttons.Count == 0) { return null; }
        var shaped = buttons.Select(b => new
        {
            type = b.Type,
            text = b.Text,
            url = b.Url,
            phoneNumber = b.PhoneNumber,
            hasUrlVariable = b.HasUrlVariable
        });
        return JsonSerializer.Serialize(shaped);
    }

    private static WhatsAppTemplateCategory MapCategory(string? category) => category?.ToUpperInvariant() switch
    {
        "MARKETING" => WhatsAppTemplateCategory.Marketing,
        "AUTHENTICATION" => WhatsAppTemplateCategory.Authentication,
        _ => WhatsAppTemplateCategory.Utility
    };

    private static WhatsAppTemplateStatus MapStatus(string? status) => status?.ToUpperInvariant() switch
    {
        "APPROVED" => WhatsAppTemplateStatus.Approved,
        "REJECTED" => WhatsAppTemplateStatus.Rejected,
        "PAUSED" => WhatsAppTemplateStatus.Paused,
        "DISABLED" or "DELETED" => WhatsAppTemplateStatus.Disabled,
        "PENDING" or "IN_APPEAL" or "PENDING_DELETION" => WhatsAppTemplateStatus.Submitted,
        _ => WhatsAppTemplateStatus.Draft
    };

    private static WhatsAppTemplateHeaderType? MapHeaderType(string? format) => format?.ToUpperInvariant() switch
    {
        "TEXT" => WhatsAppTemplateHeaderType.Text,
        "IMAGE" => WhatsAppTemplateHeaderType.Image,
        "VIDEO" => WhatsAppTemplateHeaderType.Video,
        "DOCUMENT" => WhatsAppTemplateHeaderType.Document,
        _ => null
    };

    // Variables POSICIONALES: token = "1","2"... (como las devuelve Meta) + su ejemplo si vino.
    private static string BuildPositionalVariablesJson(IReadOnlyList<string>? examples)
    {
        if (examples is null || examples.Count == 0) { return "[]"; }
        var vars = examples.Select((ex, i) => new WhatsAppTemplateVariable((i + 1).ToString(), ex ?? string.Empty)).ToList();
        return JsonSerializer.Serialize(vars);
    }

    private static void Apply(WhatsAppTemplate template, SaveWhatsAppTemplateRequest request,
        string name, string language, WhatsAppLine line)
    {
        template.Name = name;
        template.Language = language;
        template.Category = request.Category;
        // El header puede ser de texto (HeaderText) o de media (HeaderType Image/Document/Video + HeaderMediaUrl).
        var mediaFormat = WhatsAppTemplateComponents.MediaHeaderFormat(request.HeaderType);
        if (mediaFormat is not null && !string.IsNullOrWhiteSpace(request.HeaderMediaUrl))
        {
            template.HeaderType = request.HeaderType;
            template.HeaderText = null;
            template.HeaderMediaUrl = request.HeaderMediaUrl.Trim();
        }
        else
        {
            template.HeaderType = string.IsNullOrWhiteSpace(request.HeaderText)
                ? request.HeaderType
                : (request.HeaderType ?? WhatsAppTemplateHeaderType.Text);
            template.HeaderText = string.IsNullOrWhiteSpace(request.HeaderText) ? null : request.HeaderText.Trim();
            template.HeaderMediaUrl = null;
        }
        template.BodyText = request.BodyText.Trim();
        template.FooterText = string.IsNullOrWhiteSpace(request.FooterText) ? null : request.FooterText.Trim();
        template.VariablesJson = JsonSerializer.Serialize(request.Variables ?? Array.Empty<WhatsAppTemplateVariable>());
        // Botones (ADR-0186): null = conservar los actuales (editor manual, restaurar versiones viejas).
        if (request.Buttons is not null)
        {
            template.ButtonsJson = WhatsAppTemplateButtons.ToJson(WhatsAppTemplateButtons.Normalize(request.Buttons));
        }
        template.WhatsAppLineId = line.Id;
        template.Provider = line.Provider;
        template.WabaId = line.CloudBusinessAccountId;
    }

    private async Task<Dictionary<Guid, string>> LineNamesAsync(
        IReadOnlyCollection<WhatsAppTemplate> templates, CancellationToken cancellationToken)
    {
        var ids = templates.Select(t => t.WhatsAppLineId).Distinct().ToList();
        if (ids.Count == 0) { return new Dictionary<Guid, string>(); }
        return await _db.WhatsAppLines.AsNoTracking()
            .Where(l => ids.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.InstanceName, cancellationToken);
    }

    private static WhatsAppTemplateDto Map(WhatsAppTemplate t, IReadOnlyDictionary<Guid, string> lineNames)
    {
        IReadOnlyList<WhatsAppTemplateVariable> vars;
        try { vars = JsonSerializer.Deserialize<List<WhatsAppTemplateVariable>>(t.VariablesJson) ?? new(); }
        catch { vars = new List<WhatsAppTemplateVariable>(); }
        IReadOnlyList<WhatsAppTemplateButtonDto> buttons;
        try
        {
            buttons = string.IsNullOrWhiteSpace(t.ButtonsJson)
                ? new List<WhatsAppTemplateButtonDto>()
                : JsonSerializer.Deserialize<List<WhatsAppTemplateButtonDto>>(t.ButtonsJson, ButtonsJsonOptions) ?? new();
        }
        catch { buttons = new List<WhatsAppTemplateButtonDto>(); }
        return new WhatsAppTemplateDto(
            t.Id, t.Name, t.Language, t.Category, t.HeaderType, t.HeaderText, t.HeaderMediaUrl, t.BodyText, t.FooterText,
            vars, buttons, t.Provider, t.WhatsAppLineId,
            lineNames.TryGetValue(t.WhatsAppLineId, out var lineName) ? lineName : null,
            t.WabaId, t.Status, t.ProviderTemplateId, t.RejectionReason,
            t.SubmittedAt, t.ReviewedAt, t.IsActive);
    }
}
