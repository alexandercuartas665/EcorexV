using System.Net.Http;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

public sealed class WhatsAppConnectorService : IWhatsAppConnectorService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISecretProtector _secretProtector;
    private readonly IEvolutionApiClient _client;
    private readonly IWhatsAppCloudClient _cloud;
    private readonly IYCloudApiClient _ycloud;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _timeProvider;
    private readonly IHttpClientFactory _httpFactory;
    private readonly Notifications.ITemplateMediaStore _mediaStore;
    private readonly IGupshupApiClient _gupshup;

    public WhatsAppConnectorService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        ISecretProtector secretProtector,
        IEvolutionApiClient client,
        IWhatsAppCloudClient cloud,
        IYCloudApiClient ycloud,
        IAuditWriter audit,
        TimeProvider timeProvider,
        IHttpClientFactory httpFactory,
        Notifications.ITemplateMediaStore mediaStore,
        IGupshupApiClient gupshup)
    {
        _db = db;
        _tenantContext = tenantContext;
        _secretProtector = secretProtector;
        _client = client;
        _cloud = cloud;
        _ycloud = ycloud;
        _audit = audit;
        _timeProvider = timeProvider;
        _httpFactory = httpFactory;
        _mediaStore = mediaStore;
        _gupshup = gupshup;
    }

    public async Task<EvolutionServerSettingDto> GetServerAsync(CancellationToken cancellationToken = default)
    {
        var cfg = await _db.TenantEvolutionConfigs.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var master = await _db.EvolutionMasterConfigs.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var masterReady = master is not null && !string.IsNullOrWhiteSpace(master.BaseUrl) && !string.IsNullOrWhiteSpace(master.ApiKeyEncrypted);

        return new EvolutionServerSettingDto(
            UseMasterServer: cfg?.UseMasterServer ?? true,
            MasterReady: masterReady,
            MasterBaseUrl: master?.BaseUrl,
            OwnBaseUrl: cfg?.BaseUrl,
            OwnTokenMasked: cfg?.ApiTokenEncrypted is { } enc ? Mask(enc) : null,
            HasOwnToken: cfg?.ApiTokenEncrypted is not null);
    }

    public async Task<EvolutionServerSettingDto?> SetServerAsync(SetEvolutionServerRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return null;
        }

        var cfg = await _db.TenantEvolutionConfigs.FirstOrDefaultAsync(cancellationToken);
        if (cfg is null)
        {
            cfg = new TenantEvolutionConfig { TenantId = tenantId };
            _db.TenantEvolutionConfigs.Add(cfg);
        }

        cfg.UseMasterServer = request.UseMasterServer;
        if (!request.UseMasterServer)
        {
            cfg.BaseUrl = NormalizeBaseUrl(request.OwnBaseUrl);
            if (!string.IsNullOrWhiteSpace(request.OwnApiToken))
            {
                cfg.ApiTokenEncrypted = _secretProtector.Protect(request.OwnApiToken.Trim());
            }
        }
        cfg.IsActive = true;

        _audit.Write(actorUserId, "evolution.server.set", nameof(TenantEvolutionConfig), cfg.Id,
            previousValue: null, newValue: new { cfg.UseMasterServer, cfg.BaseUrl }, tenantId: tenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetServerAsync(cancellationToken);
    }

    public async Task<LineConnectResult> ConnectLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return new LineConnectResult(false, null, "La linea no existe.");
        }

        // Canal emulado (pruebas): no hay nada externo, queda conectada de inmediato.
        if (line.Provider == WhatsAppProvider.Emulator)
        {
            var nowE = _timeProvider.GetUtcNow();
            line.Status = WhatsAppLineStatus.Connected;
            line.LastStatusAt = nowE;
            line.LastConnectedAt = nowE;
            await _db.SaveChangesAsync(cancellationToken);
            return new LineConnectResult(true, null, null);
        }

        // Linea Cloud (Meta): no hay QR. Validar token + phone_number_id y marcar conectada.
        if (line.Provider == WhatsAppProvider.Cloud)
        {
            var creds = CloudCreds(line);
            if (creds is null) { return new LineConnectResult(false, null, "Faltan el phone_number_id o el token de la linea Cloud."); }
            var check = await _cloud.CheckAsync(creds.Value.phoneNumberId, creds.Value.token, cancellationToken);
            var now0 = _timeProvider.GetUtcNow();
            if (!check.Ok)
            {
                line.Status = WhatsAppLineStatus.Failed;
                line.LastStatusAt = now0;
                await _db.SaveChangesAsync(cancellationToken);
                return new LineConnectResult(false, null, check.Error ?? "No se pudo validar la linea con Meta.");
            }
            line.Status = WhatsAppLineStatus.Connected;
            line.LastStatusAt = now0;
            line.LastConnectedAt = now0;
            if (string.IsNullOrWhiteSpace(line.PhoneNumber) && !string.IsNullOrWhiteSpace(check.DisplayPhoneNumber)) { line.PhoneNumber = check.DisplayPhoneNumber; }
            _audit.Write(actorUserId, "whatsapp-line.connect", nameof(WhatsAppLine), line.Id,
                previousValue: null, newValue: new { provider = "Cloud", phoneNumberId = creds.Value.phoneNumberId }, tenantId: line.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return new LineConnectResult(true, null, null); // sin QR
        }

        // Linea YCloud (BSP oficial): no hay QR. Validar la API key contra la cuenta y marcar conectada.
        if (line.Provider == WhatsAppProvider.YCloud)
        {
            var ycloudKey = YCloudApiKey(line);
            if (ycloudKey is null) { return new LineConnectResult(false, null, "Falta la API key de la linea YCloud."); }
            var check = await _ycloud.CheckAsync(ycloudKey, line.YCloudPhoneNumberId, cancellationToken);
            var nowY = _timeProvider.GetUtcNow();
            if (!check.IsValid)
            {
                line.Status = WhatsAppLineStatus.Failed;
                line.LastStatusAt = nowY;
                await _db.SaveChangesAsync(cancellationToken);
                return new LineConnectResult(false, null, check.Error ?? "No se pudo validar la linea con YCloud.");
            }
            line.Status = WhatsAppLineStatus.Connected;
            line.LastStatusAt = nowY;
            line.LastConnectedAt = nowY;
            if (string.IsNullOrWhiteSpace(line.PhoneNumber) && !string.IsNullOrWhiteSpace(check.VerifiedPhone)) { line.PhoneNumber = check.VerifiedPhone; }
            if (string.IsNullOrWhiteSpace(line.YCloudWabaId) && !string.IsNullOrWhiteSpace(check.WabaId)) { line.YCloudWabaId = check.WabaId; }
            _audit.Write(actorUserId, "whatsapp-line.connect", nameof(WhatsAppLine), line.Id,
                previousValue: null, newValue: new { provider = "YCloud", phone = line.YCloudPhoneNumberId }, tenantId: line.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return new LineConnectResult(true, null, null); // sin QR
        }

        // Linea Gupshup (BSP oficial, ADR-0215): no hay QR. Validar credenciales y, en partner, registrar el webhook.
        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new LineConnectResult(false, null, GupshupMissing(line)); }
            var check = await _gupshup.CheckAsync(gs, cancellationToken);
            var nowG = _timeProvider.GetUtcNow();
            if (!check.IsValid)
            {
                line.Status = WhatsAppLineStatus.Failed;
                line.LastStatusAt = nowG;
                await _db.SaveChangesAsync(cancellationToken);
                return new LineConnectResult(false, null, check.Error ?? "No se pudo validar la linea con Gupshup.");
            }
            line.Status = WhatsAppLineStatus.Connected;
            line.LastStatusAt = nowG;
            line.LastConnectedAt = nowG;
            if (string.IsNullOrWhiteSpace(line.PhoneNumber)) { line.PhoneNumber = "+" + gs.SourcePhone; }

            // Partner: la suscripcion del webhook se registra por API (best-effort; si falla, la pantalla de Lineas
            // muestra la URL para configurarla a mano). Self-serve: siempre a mano en el panel de Gupshup.
            string? webhookNote = null;
            if (gs.IsPartner)
            {
                var url = await GupshupWebhookUrlAsync(line, cancellationToken);
                if (url is null) { webhookNote = "sin URL publica de webhooks"; }
                else
                {
                    var wh = await _gupshup.SetWebhookAsync(gs, url, cancellationToken);
                    webhookNote = wh.IsSuccess ? "webhook registrado" : $"webhook no registrado: {wh.Error}";
                }
            }
            _audit.Write(actorUserId, "whatsapp-line.connect", nameof(WhatsAppLine), line.Id,
                previousValue: null, newValue: new { provider = "Gupshup", mode = gs.Mode, appId = gs.AppId, webhook = webhookNote }, tenantId: line.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
            return new LineConnectResult(true, null, null); // sin QR
        }

        var server = await ResolveServerAsync(cancellationToken);
        if (server is null)
        {
            return new LineConnectResult(false, null, "No hay servidor Evolution configurado (ni maestro ni propio).");
        }

        var (baseUrl, apiKey) = server.Value;
        var result = await _client.CreateInstanceAsync(baseUrl, apiKey, EvoInstance(line), cancellationToken);
        if (!result.Ok)
        {
            line.Status = WhatsAppLineStatus.Failed;
            line.LastStatusAt = _timeProvider.GetUtcNow();
            await _db.SaveChangesAsync(cancellationToken);
            return new LineConnectResult(false, null, result.Error);
        }

        line.Status = WhatsAppLineStatus.Connecting;
        line.LastStatusAt = _timeProvider.GetUtcNow();
        _audit.Write(actorUserId, "whatsapp-line.connect", nameof(WhatsAppLine), line.Id,
            previousValue: null, newValue: new { instance = EvoInstance(line) }, tenantId: line.TenantId);
        await _db.SaveChangesAsync(cancellationToken);

        // Configura el webhook entrante para recibir mensajes en caliente (si esta configurado).
        var (webhookUrl, webhookToken) = await EffectiveWebhookAsync(cancellationToken);
        if (webhookUrl is not null && webhookToken is not null)
        {
            await _client.SetWebhookAsync(baseUrl, apiKey, EvoInstance(line), webhookUrl, webhookToken, cancellationToken);
        }

        return new LineConnectResult(true, result.QrBase64, null);
    }

    public async Task<WhatsAppLineDto?> RefreshAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return null;
        }

        if (line.Provider == WhatsAppProvider.Emulator)
        {
            if (line.Status != WhatsAppLineStatus.Connected)
            {
                line.Status = WhatsAppLineStatus.Connected;
                line.LastStatusAt = _timeProvider.GetUtcNow();
                await _db.SaveChangesAsync(cancellationToken);
            }
            return Map(line);
        }

        if (line.Provider == WhatsAppProvider.Cloud)
        {
            var creds = CloudCreds(line);
            if (creds is null) { return Map(line); }
            var check = await _cloud.CheckAsync(creds.Value.phoneNumberId, creds.Value.token, cancellationToken);
            var mappedCloud = check.Ok ? WhatsAppLineStatus.Connected : WhatsAppLineStatus.Failed;
            if (mappedCloud != line.Status)
            {
                var now = _timeProvider.GetUtcNow();
                line.Status = mappedCloud;
                line.LastStatusAt = now;
                if (mappedCloud == WhatsAppLineStatus.Connected) { line.LastConnectedAt = now; }
                await _db.SaveChangesAsync(cancellationToken);
            }
            return Map(line);
        }

        if (line.Provider == WhatsAppProvider.YCloud)
        {
            var key = YCloudApiKey(line);
            if (key is null) { return Map(line); }
            var check = await _ycloud.CheckAsync(key, line.YCloudPhoneNumberId, cancellationToken);
            var mappedY = check.IsValid ? WhatsAppLineStatus.Connected : WhatsAppLineStatus.Failed;
            if (mappedY != line.Status)
            {
                var now = _timeProvider.GetUtcNow();
                line.Status = mappedY;
                line.LastStatusAt = now;
                if (mappedY == WhatsAppLineStatus.Connected) { line.LastConnectedAt = now; }
                await _db.SaveChangesAsync(cancellationToken);
            }
            return Map(line);
        }

        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return Map(line); }
            var check = await _gupshup.CheckAsync(gs, cancellationToken);
            var mappedG = check.IsValid ? WhatsAppLineStatus.Connected : WhatsAppLineStatus.Failed;
            if (mappedG != line.Status)
            {
                var now = _timeProvider.GetUtcNow();
                line.Status = mappedG;
                line.LastStatusAt = now;
                if (mappedG == WhatsAppLineStatus.Connected) { line.LastConnectedAt = now; }
                await _db.SaveChangesAsync(cancellationToken);
            }
            return Map(line);
        }

        var server = await ResolveServerAsync(cancellationToken);
        if (server is null)
        {
            return Map(line);
        }

        var (baseUrl, apiKey) = server.Value;
        var state = await _client.GetStateAsync(baseUrl, apiKey, EvoInstance(line), cancellationToken);
        if (state.NoExiste && line.Status == WhatsAppLineStatus.Connected)
        {
            MarcarDesconectada(line);
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (state.Ok)
        {
            var mapped = state.State?.ToLowerInvariant() switch
            {
                "open" => WhatsAppLineStatus.Connected,
                "connecting" => WhatsAppLineStatus.Connecting,
                "close" => WhatsAppLineStatus.Disconnected,
                _ => line.Status
            };
            if (mapped != line.Status)
            {
                var now = _timeProvider.GetUtcNow();
                line.Status = mapped;
                line.LastStatusAt = now;
                if (mapped == WhatsAppLineStatus.Connected) { line.LastConnectedAt = now; }
                await _db.SaveChangesAsync(cancellationToken);
            }
            // ADR-0276: al quedar conectada, se guarda su numero si aun no lo tiene (Evolution no lo pide al crearla).
            if (line.Status == WhatsAppLineStatus.Connected && string.IsNullOrWhiteSpace(line.PhoneNumber)
                && await LeerNumeroEvolutionAsync(line.Id, cancellationToken) is string numero)
            {
                line.PhoneNumber = numero;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
        return Map(line);
    }

    private void MarcarDesconectada(WhatsAppLine line)
    {
        line.Status = WhatsAppLineStatus.Disconnected;
        line.LastStatusAt = _timeProvider.GetUtcNow();
    }

    public async Task<int> MarcarLineasInexistentesAsync(CancellationToken cancellationToken = default)
    {
        // Filtro global de tenant: solo las lineas de la empresa activa.
        var lineas = await _db.WhatsAppLines
            .Where(l => l.Provider == WhatsAppProvider.Evolution && l.Status == WhatsAppLineStatus.Connected)
            .ToListAsync(cancellationToken);
        if (lineas.Count == 0 || await ResolveServerAsync(cancellationToken) is not { } server) { return 0; }
        var marcadas = 0;
        foreach (var l in lineas)
        {
            var state = await _client.GetStateAsync(server.baseUrl, server.apiKey, EvoInstance(l), cancellationToken);
            if (state.NoExiste) { MarcarDesconectada(l); marcadas++; }
            else if (!state.Ok) { break; } // El servidor no responde: no se insiste linea por linea.
        }
        if (marcadas > 0) { await _db.SaveChangesAsync(cancellationToken); }
        return marcadas;
    }

    public async Task<int> CompletarNumerosEvolutionAsync(CancellationToken cancellationToken = default)
    {
        // Filtro global de tenant: solo las lineas de la empresa activa.
        var lineas = await _db.WhatsAppLines
            .Where(l => l.Provider == WhatsAppProvider.Evolution && l.Status == WhatsAppLineStatus.Connected
                && (l.PhoneNumber == null || l.PhoneNumber == ""))
            .ToListAsync(cancellationToken);
        var completadas = 0;
        foreach (var l in lineas)
        {
            if (await LeerNumeroEvolutionAsync(l.Id, cancellationToken) is string numero)
            {
                l.PhoneNumber = numero;
                completadas++;
            }
        }
        if (completadas > 0) { await _db.SaveChangesAsync(cancellationToken); }
        return completadas;
    }

    /// <summary>"+57..." desde el ownerJid de la instancia, o null si no se pudo leer (nunca lanza).</summary>
    private async Task<string?> LeerNumeroEvolutionAsync(Guid lineId, CancellationToken cancellationToken)
    {
        try
        {
            var owner = await Marketing.WhatsAppStatusAudience.ResolveOwnerJidAsync(this, lineId, cancellationToken);
            return Marketing.WhatsAppStatusAudience.NumeroDesdeOwnerJid(owner);
        }
        catch (HttpRequestException) { return null; }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }
    }

    public async Task<bool> DisconnectAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return false;
        }
        if (line.Provider == WhatsAppProvider.Evolution)
        {
            var server = await ResolveServerAsync(cancellationToken);
            if (server is not null)
            {
                var (baseUrl, apiKey) = server.Value;
                await _client.DeleteInstanceAsync(baseUrl, apiKey, EvoInstance(line), cancellationToken);
            }
        }

        line.Status = WhatsAppLineStatus.Disconnected;
        line.LastStatusAt = _timeProvider.GetUtcNow();
        _audit.Write(actorUserId, "whatsapp-line.disconnect", nameof(WhatsAppLine), line.Id,
            previousValue: null, newValue: new { instance = EvoInstance(line) }, tenantId: line.TenantId);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return false;
        }

        // Borra la instancia en Evolution (best-effort) antes de quitar la fila. Las lineas Cloud no tienen instancia remota.
        if (line.Provider == WhatsAppProvider.Evolution)
        {
            var server = await ResolveServerAsync(cancellationToken);
            if (server is not null)
            {
                var (baseUrl, apiKey) = server.Value;
                try { await _client.DeleteInstanceAsync(baseUrl, apiKey, EvoInstance(line), cancellationToken); }
                catch { /* la instancia puede no existir */ }
            }
        }

        // Dependientes que impiden el borrado por FK (Restrict): se limpian en la MISMA transaccion que el
        // borrado de la linea (un solo SaveChanges), para que la operacion sea atomica y no reviente el
        // circuito con una DbUpdateException 23503 (violacion de FK), como pasaba al eliminar una linea con
        // plantillas HSM asociadas.
        //  - Plantillas HSM (WhatsAppTemplate.WhatsAppLineId es NO nullable): pertenecen a la WABA de la
        //    linea; sin la linea no se pueden someter ni enviar, asi que se BORRAN con ella.
        var templates = await _db.WhatsAppTemplates
            .Where(t => t.WhatsAppLineId == lineId)
            .ToListAsync(cancellationToken);
        if (templates.Count > 0) { _db.WhatsAppTemplates.RemoveRange(templates); }

        //  - Nodos-agente de flujo que usan esta linea (WhatsAppLineId es nullable): se DESCONECTAN
        //    (WhatsAppLineId = null), NO se borra el nodo/flujo (solo pierde su linea de WhatsApp).
        var nodeAgents = await _db.WorkflowNodeAgents
            .Where(n => n.WhatsAppLineId == lineId)
            .ToListAsync(cancellationToken);
        foreach (var na in nodeAgents) { na.WhatsAppLineId = null; }

        _audit.Write(actorUserId, "whatsapp-line.delete", nameof(WhatsAppLine), line.Id,
            previousValue: new { line.InstanceName, line.Status, plantillas = templates.Count, nodos_flujo = nodeAgents.Count },
            newValue: null, tenantId: line.TenantId);

        _db.WhatsAppLines.Remove(line);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<LineSendResult> SendTestAsync(Guid lineId, string phone, string text, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(text))
        {
            return new LineSendResult(false, "Indica el numero y el mensaje.");
        }
        // IgnoreQueryFilters: tambien lo invoca el agente desde el despachador (disparado por webhook),
        // donde no hay usuario/tenant en sesion; el lineId ya viene resuelto en el tenant correcto.
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return new LineSendResult(false, "La linea no existe.");
        }
        if (line.Status != WhatsAppLineStatus.Connected)
        {
            return new LineSendResult(false, "La linea no esta conectada.");
        }
        var digits = ToMsisdn(phone);

        bool ok; string? error; string? messageId;
        if (line.Provider == WhatsAppProvider.Emulator)
        {
            // Canal emulado: no se envia a ningun lado; exito sintetico (el mensaje queda en la conversacion/bitacora).
            (ok, error, messageId) = (true, null, "emu-" + Guid.NewGuid().ToString("N"));
        }
        else if (line.Provider == WhatsAppProvider.Cloud)
        {
            var creds = CloudCreds(line);
            if (creds is null) { return new LineSendResult(false, "Faltan credenciales Cloud en la linea."); }
            var r = await _cloud.SendTextAsync(creds.Value.phoneNumberId, creds.Value.token, digits, text.Trim(), cancellationToken);
            (ok, error, messageId) = (r.Ok, r.Error, r.MessageId);
        }
        else if (line.Provider == WhatsAppProvider.YCloud)
        {
            var key = YCloudApiKey(line);
            if (key is null || string.IsNullOrWhiteSpace(line.YCloudPhoneNumberId)) { return new LineSendResult(false, "Faltan la API key o el emisor de la linea YCloud."); }
            var r = await _ycloud.SendTextAsync(key, line.YCloudPhoneNumberId!, digits, text.Trim(), cancellationToken);
            (ok, error, messageId) = (r.IsSuccess, r.Error, r.MessageId);
        }
        else if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new LineSendResult(false, GupshupMissing(line)); }
            var r = await _gupshup.SendTextAsync(gs, digits, text.Trim(), cancellationToken);
            (ok, error, messageId) = (r.IsSuccess, r.Error, r.MessageId);
        }
        else
        {
            var server = await ResolveServerAsync(cancellationToken);
            if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
            var (baseUrl, apiKey) = server.Value;
            // Evolution v2 acepta un jid completo (incluido @lid) en el campo "number" y enruta correctamente.
            var number = string.IsNullOrWhiteSpace(remoteJid) ? digits : remoteJid;
            var r = await _client.SendTextAsync(baseUrl, apiKey, EvoInstance(line), number, text.Trim(), cancellationToken);
            (ok, error, messageId) = (r.Ok, r.Error, r.MessageId);
        }

        _audit.Write(actorUserId, "whatsapp-line.test-send", nameof(WhatsAppLine), line.Id,
            previousValue: null, newValue: new { to = digits, ok }, tenantId: line.TenantId);

        return new LineSendResult(ok, error, messageId);
    }

    public async Task<LineSendResult> SendTemplateAsync(Guid lineId, string phone, string templateName, string language, IReadOnlyList<string> bodyParams, Guid actorUserId, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(templateName))
        {
            return new LineSendResult(false, "Indica el numero y la plantilla.");
        }
        // IgnoreQueryFilters: tambien lo invoca el agente de flujo desde el barrido (sin usuario/tenant en
        // sesion); el lineId ya viene resuelto en el tenant correcto.
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new LineSendResult(false, "La linea no existe."); }
        if (line.Status != WhatsAppLineStatus.Connected) { return new LineSendResult(false, "La linea no esta conectada."); }
        var digits = ToMsisdn(phone);
        var lang = string.IsNullOrWhiteSpace(language) ? "es" : language.Trim();

        bool ok; string? error; string? messageId;
        if (line.Provider == WhatsAppProvider.Emulator)
        {
            (ok, error, messageId) = (true, null, "emu-" + Guid.NewGuid().ToString("N"));
        }
        else if (line.Provider == WhatsAppProvider.YCloud)
        {
            var key = YCloudApiKey(line);
            if (key is null || string.IsNullOrWhiteSpace(line.YCloudPhoneNumberId)) { return new LineSendResult(false, "Faltan la API key o el emisor de la linea YCloud."); }
            var r = await _ycloud.SendTemplateAsync(key, line.YCloudPhoneNumberId!, digits, templateName.Trim(), lang, bodyParams, headerMediaType, headerMediaUrl, headerMediaFileName, urlButtons, cancellationToken);
            (ok, error, messageId) = (r.IsSuccess, r.Error, r.MessageId);
        }
        else if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new LineSendResult(false, GupshupMissing(line)); }
            // Self-serve envia por el UUID de Gupshup de la plantilla (ProviderTemplateId, lo deja el import/someter).
            var name = templateName.Trim();
            var templateId = await _db.WhatsAppTemplates.IgnoreQueryFilters().AsNoTracking()
                .Where(t => t.TenantId == line.TenantId && t.Name == name && t.Language == lang && t.IsActive)
                .Select(t => t.ProviderTemplateId)
                .FirstOrDefaultAsync(cancellationToken);
            var r = await _gupshup.SendTemplateAsync(gs, digits, name, templateId, lang, bodyParams, headerMediaType, headerMediaUrl, headerMediaFileName, urlButtons, cancellationToken);
            (ok, error, messageId) = (r.IsSuccess, r.Error, r.MessageId);
        }
        else if (line.Provider == WhatsAppProvider.Evolution)
        {
            // Evolution NO usa HSM de Meta: se renderiza la plantilla a TEXTO libre (cuerpo con sus tokens ya
            // resueltos en bodyParams, mas header de texto y footer). Si la plantilla trae un ARCHIVO de header
            // (Documento/Imagen/Video), se manda como media con el cuerpo como caption; si no, como texto.
            var tpl = await _db.WhatsAppTemplates.IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == line.TenantId && t.Name == templateName && t.IsActive, cancellationToken);
            if (tpl is null) { return new LineSendResult(false, $"No existe la plantilla '{templateName}' activa en este tenant."); }
            var text = RenderTemplateText(tpl, bodyParams);

            // Adjunto OVERRIDE (ej. la cotizacion por tarea): UN SOLO mensaje = documento + el cuerpo de la
            // plantilla como caption. Reemplaza al header fijo de la plantilla; asi el cliente recibe una sola
            // notificacion (documento con texto) en vez de "texto" + "documento" por separado.
            if (!string.IsNullOrWhiteSpace(attachmentBase64))
            {
                var mr = await SendMediaAsync(line.Id, digits, MessageMediaType.Document, attachmentBase64!,
                    string.IsNullOrWhiteSpace(attachmentMime) ? "application/pdf" : attachmentMime,
                    attachmentFileName, string.IsNullOrWhiteSpace(text) ? null : text, actorUserId, remoteJid: null, cancellationToken);
                (ok, error, messageId) = (mr.Ok, mr.Error, mr.MessageId);
            }
            else if (tpl.HeaderType is WhatsAppTemplateHeaderType.Document or WhatsAppTemplateHeaderType.Image or WhatsAppTemplateHeaderType.Video
                && !string.IsNullOrWhiteSpace(tpl.HeaderMediaUrl))
            {
                var media = await FetchMediaAsync(tpl.HeaderMediaUrl!, cancellationToken);
                if (media is null) { return new LineSendResult(false, "No se pudo descargar el archivo del encabezado de la plantilla."); }
                var mediaKind = tpl.HeaderType switch
                {
                    WhatsAppTemplateHeaderType.Document => MessageMediaType.Document,
                    WhatsAppTemplateHeaderType.Video => MessageMediaType.Video,
                    _ => MessageMediaType.Image
                };
                var mr = await SendMediaAsync(line.Id, digits, mediaKind, media.Value.Base64, media.Value.Mime,
                    media.Value.FileName, string.IsNullOrWhiteSpace(text) ? null : text, actorUserId, remoteJid: null, cancellationToken);
                (ok, error, messageId) = (mr.Ok, mr.Error, mr.MessageId);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(text)) { return new LineSendResult(false, "La plantilla no tiene cuerpo ni archivo para enviar."); }
                var server = await ResolveServerAsync(cancellationToken);
                if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
                var (baseUrl, apiKey) = server.Value;
                var r = await _client.SendTextAsync(baseUrl, apiKey, EvoInstance(line), digits, text, cancellationToken);
                (ok, error, messageId) = (r.Ok, r.Error, r.MessageId);
            }
        }
        else
        {
            return new LineSendResult(false, "El envio de plantilla por esta linea no esta soportado (usa YCloud, Gupshup o Evolution).");
        }

        _audit.Write(actorUserId, "whatsapp-line.template-send", nameof(WhatsAppLine), line.Id,
            previousValue: null, newValue: new { to = digits, template = templateName, ok }, tenantId: line.TenantId);
        return new LineSendResult(ok, error, messageId);
    }

    public async Task<LineSendResult> SendMediaAsync(Guid lineId, string phone, MessageMediaType mediaType, string base64, string? mimeType, string? fileName, string? caption, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default)
    {
        var (err, line, digits) = await ReadyAsync(lineId, phone, cancellationToken);
        if (err is not null || line is null) { return new LineSendResult(false, err); }
        var mt = mediaType switch
        {
            MessageMediaType.Image => "image",
            MessageMediaType.Video => "video",
            MessageMediaType.Document => "document",
            MessageMediaType.Audio => "audio",
            _ => null
        };
        if (mt is null) { return new LineSendResult(false, "Tipo de adjunto no soportado."); }

        if (line.Provider == WhatsAppProvider.Emulator)
        {
            return new LineSendResult(true, null, "emu-" + Guid.NewGuid().ToString("N"));
        }

        if (line.Provider == WhatsAppProvider.Cloud)
        {
            var creds = CloudCreds(line);
            if (creds is null) { return new LineSendResult(false, "Faltan credenciales Cloud en la linea."); }
            byte[] bytes;
            try { bytes = Convert.FromBase64String(base64); }
            catch { return new LineSendResult(false, "El adjunto no es base64 valido."); }
            var r = await _cloud.SendMediaAsync(creds.Value.phoneNumberId, creds.Value.token, digits, mt, bytes, mimeType, fileName, caption, cancellationToken);
            return new LineSendResult(r.Ok, r.Error, r.MessageId);
        }

        if (line.Provider == WhatsAppProvider.YCloud)
        {
            // YCloud envia media por URL PUBLICA (no base64): se publica el archivo a una URL accesible desde
            // internet (ECOREX_PUBLIC_BASE_URL, mismo almacen que el header de las plantillas) y YCloud lo descarga
            // al enviar. Es un mensaje de SESION: solo entrega con la ventana de 24h abierta (regla de Meta); en frio
            // habria que mandar una plantilla con header de documento. En local (base localhost) Meta no lo alcanza.
            var key = YCloudApiKey(line);
            if (key is null || string.IsNullOrWhiteSpace(line.YCloudPhoneNumberId))
            {
                return new LineSendResult(false, "Faltan la API key o el emisor de la linea YCloud.");
            }
            byte[] ycBytes;
            try { ycBytes = Convert.FromBase64String(base64); }
            catch { return new LineSendResult(false, "El adjunto no es base64 valido."); }

            var leafName = string.IsNullOrWhiteSpace(fileName) ? $"archivo-{Guid.NewGuid():N}" : fileName!;
            var publicUrl = await _mediaStore.PublishAsync(ycBytes, leafName, cancellationToken);
            if (string.IsNullOrWhiteSpace(publicUrl))
            {
                return new LineSendResult(false,
                    "No se pudo publicar el archivo a una URL publica para YCloud (falta ECOREX_PUBLIC_BASE_URL o el almacen de medios). YCloud descarga el archivo por URL, no acepta base64.");
            }
            if (publicUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase) || publicUrl.Contains("127.0.0.1"))
            {
                return new LineSendResult(false,
                    $"La URL publica del archivo apunta a localhost ({publicUrl}); YCloud/Meta no la pueden descargar. Configura ECOREX_PUBLIC_BASE_URL con un dominio accesible desde internet.");
            }

            var ycKind = mediaType switch
            {
                MessageMediaType.Image => YCloudMediaKind.Image,
                MessageMediaType.Video => YCloudMediaKind.Video,
                MessageMediaType.Audio => YCloudMediaKind.Audio,
                _ => YCloudMediaKind.Document
            };
            var ycCaption = string.IsNullOrWhiteSpace(caption) ? null : caption;
            var yr = await _ycloud.SendMediaAsync(
                key, line.YCloudPhoneNumberId!, digits, ycKind, publicUrl, ycCaption,
                ycKind == YCloudMediaKind.Document ? leafName : null, cancellationToken);
            return new LineSendResult(yr.IsSuccess, yr.Error, yr.MessageId);
        }

        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            // Igual que YCloud: Gupshup descarga la media por URL PUBLICA (no acepta base64).
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new LineSendResult(false, GupshupMissing(line)); }
            byte[] gsBytes;
            try { gsBytes = Convert.FromBase64String(base64); }
            catch { return new LineSendResult(false, "El adjunto no es base64 valido."); }
            var gsName = string.IsNullOrWhiteSpace(fileName) ? $"archivo-{Guid.NewGuid():N}" : fileName!;
            var gsUrl = await _mediaStore.PublishAsync(gsBytes, gsName, cancellationToken);
            if (string.IsNullOrWhiteSpace(gsUrl))
            {
                return new LineSendResult(false,
                    "No se pudo publicar el archivo a una URL publica para Gupshup (falta ECOREX_PUBLIC_BASE_URL o el almacen de medios).");
            }
            if (gsUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase) || gsUrl.Contains("127.0.0.1"))
            {
                return new LineSendResult(false,
                    $"La URL publica del archivo apunta a localhost ({gsUrl}); Gupshup/Meta no la pueden descargar. Configura ECOREX_PUBLIC_BASE_URL con un dominio accesible desde internet.");
            }
            var gr = await _gupshup.SendMediaAsync(gs, digits, mediaType, gsUrl, string.IsNullOrWhiteSpace(caption) ? null : caption,
                mediaType == MessageMediaType.Document ? gsName : null, cancellationToken);
            return new LineSendResult(gr.IsSuccess, gr.Error, gr.MessageId);
        }

        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
        var (baseUrl, apiKey) = server.Value;
        var instance = EvoInstance(line);
        // Evolution v2 acepta un jid completo (incluido @lid) en el campo "number".
        var number = string.IsNullOrWhiteSpace(remoteJid) ? digits : remoteJid;
        var result = mediaType == MessageMediaType.Audio
            ? await _client.SendAudioAsync(baseUrl, apiKey, instance, number, base64, cancellationToken)
            : await _client.SendMediaAsync(baseUrl, apiKey, instance, number, mt, base64, mimeType, fileName, caption, cancellationToken);
        return new LineSendResult(result.Ok, result.Error, result.MessageId);
    }

    public async Task<LineSendResult> SendLocationAsync(Guid lineId, string phone, double latitude, double longitude, string? name, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default)
    {
        var (err, line, digits) = await ReadyAsync(lineId, phone, cancellationToken);
        if (err is not null || line is null) { return new LineSendResult(false, err); }

        if (line.Provider == WhatsAppProvider.Emulator)
        {
            return new LineSendResult(true, null, "emu-" + Guid.NewGuid().ToString("N"));
        }

        if (line.Provider == WhatsAppProvider.Cloud)
        {
            var creds = CloudCreds(line);
            if (creds is null) { return new LineSendResult(false, "Faltan credenciales Cloud en la linea."); }
            var rc = await _cloud.SendLocationAsync(creds.Value.phoneNumberId, creds.Value.token, digits, latitude, longitude, name, null, cancellationToken);
            return new LineSendResult(rc.Ok, rc.Error, rc.MessageId);
        }

        if (line.Provider is WhatsAppProvider.YCloud or WhatsAppProvider.Gupshup)
        {
            return new LineSendResult(false, $"{WhatsAppProviderRules.Label(line.Provider)} no soporta el envio de ubicacion en este corte.");
        }

        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
        var (baseUrl, apiKey) = server.Value;
        // Evolution v2 acepta un jid completo (incluido @lid) en el campo "number".
        var number = string.IsNullOrWhiteSpace(remoteJid) ? digits : remoteJid;
        var result = await _client.SendLocationAsync(baseUrl, apiKey, EvoInstance(line), number, latitude, longitude, name, null, cancellationToken);
        return new LineSendResult(result.Ok, result.Error, result.MessageId);
    }

    public async Task<Ecorex.Application.Admin.EvolutionMediaResult> FetchInboundMediaAsync(Guid lineId, string messageKeyId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageKeyId)) { return new(false, null, null, "Falta el id del mensaje."); }
        // IgnoreQueryFilters: lo llama el webhook entrante (sin contexto de tenant en sesion).
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new(false, null, null, "La linea no existe."); }
        if (line.Provider != WhatsAppProvider.Evolution) { return new(false, null, null, "La descarga de media por id solo aplica a lineas Evolution."); }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return new(false, null, null, "No hay servidor Evolution configurado."); }
        var (baseUrl, apiKey) = server.Value;
        return await _client.GetBase64FromMediaMessageAsync(baseUrl, apiKey, EvoInstance(line), messageKeyId, cancellationToken);
    }

    public async Task<LineSendResult> DeleteMessageForEveryoneAsync(Guid lineId, string phone, string messageId, string? remoteJid = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageId)) { return new LineSendResult(false, "El mensaje no tiene id de WhatsApp (no se puede eliminar para todos)."); }
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new LineSendResult(false, "La linea no existe."); }
        if (line.Provider != WhatsAppProvider.Evolution) { return new LineSendResult(false, $"{WhatsAppProviderRules.Label(line.Provider)} no permite eliminar mensajes; solo lineas Evolution."); }
        if (line.Status != WhatsAppLineStatus.Connected) { return new LineSendResult(false, "La linea no esta conectada."); }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
        var (baseUrl, apiKey) = server.Value;
        var digits = ToMsisdn(phone);
        // key.remoteJid: el jid guardado (con @lid para contactos LID) o, si no hay, se reconstruye desde los digitos.
        var jid = string.IsNullOrWhiteSpace(remoteJid) ? $"{digits}@s.whatsapp.net" : remoteJid;
        var result = await _client.DeleteMessageForEveryoneAsync(baseUrl, apiKey, EvoInstance(line), jid, messageId, fromMe: true, cancellationToken);
        return new LineSendResult(result.Ok, result.Error);
    }

    public async Task<LineSendResult> SendReactionAsync(Guid lineId, string phone, string externalMessageId, string emoji, string? remoteJid = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalMessageId) || string.IsNullOrWhiteSpace(emoji))
        {
            return new LineSendResult(false, "Falta el id del mensaje o el emoji.");
        }
        // IgnoreQueryFilters: lo llama el dispatcher del agente (webhook entrante, sin tenant en sesion).
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new LineSendResult(false, "La linea no existe."); }
        if (line.Status != WhatsAppLineStatus.Connected) { return new LineSendResult(false, "La linea no esta conectada."); }
        var digits = ToMsisdn(phone);

        // YCloud (BSP oficial, ADR-0096): reacciona por el wamid del mensaje entrante (externalMessageId).
        if (line.Provider == WhatsAppProvider.YCloud)
        {
            var ycloudKey = YCloudApiKey(line);
            if (ycloudKey is null || string.IsNullOrWhiteSpace(line.YCloudPhoneNumberId))
            {
                return new LineSendResult(false, "Faltan la API key o el emisor de la linea YCloud.");
            }
            var yr = await _ycloud.SendReactionAsync(ycloudKey, line.YCloudPhoneNumberId!, digits, externalMessageId, emoji, cancellationToken);
            return new LineSendResult(yr.IsSuccess, yr.Error);
        }

        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            var gs = GupshupCredsOf(line);
            if (gs is null) { return new LineSendResult(false, GupshupMissing(line)); }
            var gr = await _gupshup.SendReactionAsync(gs, digits, externalMessageId, emoji, cancellationToken);
            return new LineSendResult(gr.IsSuccess, gr.Error);
        }

        if (line.Provider != WhatsAppProvider.Evolution)
        {
            return new LineSendResult(false, "Las reacciones por id solo aplican a lineas Evolution, YCloud o Gupshup en este corte.");
        }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return new LineSendResult(false, "No hay servidor Evolution configurado."); }
        var (baseUrl, apiKey) = server.Value;
        // key.remoteJid: el jid guardado (con @lid para contactos LID) o, si no hay, se reconstruye desde los digitos.
        var jid = string.IsNullOrWhiteSpace(remoteJid) ? $"{digits}@s.whatsapp.net" : remoteJid;
        var result = await _client.SendReactionAsync(baseUrl, apiKey, EvoInstance(line), jid, externalMessageId, emoji, cancellationToken);
        return new LineSendResult(result.Ok, result.Error);
    }

    public async Task<WhatsAppDeliveryProbeResult> ProbeDeliveryStatusAsync(Guid lineId, string externalId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalId))
        {
            return new WhatsAppDeliveryProbeResult(false, null, null, null, "El mensaje no tiene id de proveedor (no se puede consultar).");
        }
        // IgnoreQueryFilters: lo invoca el backfill de la bitacora (sin usuario/tenant en sesion en el barrido); el
        // lineId ya viene resuelto en el tenant correcto.
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new WhatsAppDeliveryProbeResult(false, null, null, null, "La linea no existe."); }
        if (line.Provider == WhatsAppProvider.Gupshup)
        {
            // Gupshup no expone consulta de mensaje por id: el motivo de la falla llega en el webhook (message-event
            // failed con code + reason) y se guarda en ese momento (ADR-0215).
            return new WhatsAppDeliveryProbeResult(false, null, null, null, "Gupshup no permite consultar un mensaje por id; el motivo llega por el webhook.");
        }
        if (line.Provider != WhatsAppProvider.YCloud)
        {
            return new WhatsAppDeliveryProbeResult(false, null, null, null, "La consulta de estado por id solo aplica a lineas YCloud.");
        }
        var key = YCloudApiKey(line);
        if (key is null) { return new WhatsAppDeliveryProbeResult(false, null, null, null, "Falta la API key de la linea YCloud."); }

        var r = await _ycloud.GetMessageAsync(key, externalId, cancellationToken);
        if (!r.IsSuccess) { return new WhatsAppDeliveryProbeResult(false, null, null, null, r.Error ?? "No se pudo consultar el mensaje en YCloud."); }
        return new WhatsAppDeliveryProbeResult(true, r.Status, r.ErrorCode, r.ErrorMessage, null);
    }

    // Resuelve linea conectada + numero normalizado (agnostico de proveedor). Error no nulo si algo falta.
    private async Task<(string? Error, WhatsAppLine? Line, string Digits)> ReadyAsync(Guid lineId, string phone, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(phone)) { return ("Indica el numero.", null, ""); }
        // IgnoreQueryFilters: el agente (despachador disparado por webhook) envia adjuntos/ubicacion sin tenant en sesion.
        var line = await _db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == lineId, ct);
        if (line is null) { return ("La linea no existe.", null, ""); }
        if (line.Status != WhatsAppLineStatus.Connected) { return ("La linea no esta conectada.", null, ""); }
        var digits = ToMsisdn(phone);
        return (null, line, digits);
    }

    /// <summary>
    /// Normaliza un numero a MSISDN para Meta/WhatsApp (YCloud/Cloud/Evolution): quita todo lo que no sea digito y,
    /// si es un MOVIL colombiano de 10 digitos (empieza por 3) SIN codigo de pais, le antepone "57". Meta NO entrega
    /// a un numero local sin codigo de pais (causa verificada de "el mensaje no llega": estado YCloud 'failed'). Solo
    /// toca ese caso: un numero ya en E.164 (57 + movil) o de otra longitud/pais se deja igual (no se adivina un
    /// digito faltante ni se asume pais). "57" es el default del despliegue actual (tenants CO); si en el futuro hay
    /// multi-pais, esto deberia venir de un codigo de pais por tenant.
    /// </summary>
    private static string ToMsisdn(string? phone) => Ecorex.Application.Common.PhoneNumber.ToMsisdn(phone);

    // Credenciales Cloud de la linea (phone_number_id + token descifrado), o null si faltan.
    private (string phoneNumberId, string token)? CloudCreds(WhatsAppLine line)
    {
        if (string.IsNullOrWhiteSpace(line.CloudPhoneNumberId) || string.IsNullOrWhiteSpace(line.CloudAccessTokenEncrypted)) { return null; }
        try { return (line.CloudPhoneNumberId!, _secretProtector.Unprotect(line.CloudAccessTokenEncrypted!)); }
        catch { return null; }
    }

    // API key YCloud de la linea, descifrada, o null si falta / no se puede descifrar.
    private string? YCloudApiKey(WhatsAppLine line)
    {
        if (string.IsNullOrWhiteSpace(line.YCloudApiKeyEncrypted)) { return null; }
        try { return _secretProtector.Unprotect(line.YCloudApiKeyEncrypted!); }
        catch { return null; }
    }

    // Credenciales Gupshup de la linea (secreto descifrado), o null si falta algo obligatorio del modo.
    private GupshupCreds? GupshupCredsOf(WhatsAppLine line)
    {
        if (string.IsNullOrWhiteSpace(line.GupshupApiKeyEncrypted) || string.IsNullOrWhiteSpace(line.GupshupAppId)
            || string.IsNullOrWhiteSpace(line.GupshupSourcePhone)) { return null; }
        var mode = GupshupModes.Normalize(line.GupshupMode);
        if (mode == GupshupModes.SelfServe && string.IsNullOrWhiteSpace(line.GupshupAppName)) { return null; }
        try { return new GupshupCreds(mode, line.GupshupAppId!, line.GupshupAppName, line.GupshupSourcePhone!, _secretProtector.Unprotect(line.GupshupApiKeyEncrypted!)); }
        catch { return null; }
    }

    private static string GupshupMissing(WhatsAppLine line) =>
        GupshupModes.Normalize(line.GupshupMode) == GupshupModes.Partner
            ? "Faltan el App ID, el numero emisor o el token de la linea Gupshup (partner)."
            : "Faltan el App ID, el nombre de la app, el numero emisor o la API key de la linea Gupshup.";

    // URL del webhook de la linea Gupshup (con su secreto), o null si no hay base publica / secreto.
    private async Task<string?> GupshupWebhookUrlAsync(WhatsAppLine line, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(line.GupshupWebhookTokenEncrypted)) { return null; }
        string token;
        try { token = _secretProtector.Unprotect(line.GupshupWebhookTokenEncrypted!); }
        catch { return null; }
        var publicBase = await GupshupWebhook.PublicBaseAsync(_db, ct);
        return publicBase is null ? null : GupshupWebhook.BuildUrl(publicBase, line.Id, token);
    }

    public async Task<int> ApplyWebhookToConnectedLinesAsync(Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var (webhookUrl, webhookToken) = await EffectiveWebhookAsync(cancellationToken);
        if (webhookUrl is null || webhookToken is null) { return 0; }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return 0; }
        var (baseUrl, apiKey) = server.Value;

        // Solo lineas Evolution: las Cloud usan el webhook a nivel de App de Meta (no por instancia).
        var lines = await _db.WhatsAppLines.Where(l => l.Status == WhatsAppLineStatus.Connected && l.Provider == WhatsAppProvider.Evolution).ToListAsync(cancellationToken);
        var applied = 0;
        foreach (var line in lines)
        {
            var res = await _client.SetWebhookAsync(baseUrl, apiKey, EvoInstance(line), webhookUrl, webhookToken, cancellationToken);
            if (res.Ok) { applied++; }
        }
        return applied;
    }

    public async Task<bool> EnsureEvolutionWebhookAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null || line.Provider != WhatsAppProvider.Evolution) { return false; }
        var (webhookUrl, webhookToken) = await EffectiveWebhookAsync(cancellationToken);
        if (webhookUrl is null || webhookToken is null) { return false; }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null) { return false; }
        var res = await _client.SetWebhookAsync(server.Value.baseUrl, server.Value.apiKey, EvoInstance(line), webhookUrl, webhookToken, cancellationToken);
        return res.Ok;
    }

    // URL + token efectivos del webhook segun el modo configurado (dev usa la URL activa del tunel).
    private async Task<(string? Url, string? Token)> EffectiveWebhookAsync(CancellationToken ct)
    {
        var master = await _db.EvolutionMasterConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (master is null || string.IsNullOrWhiteSpace(master.WebhookToken)) { return (null, null); }
        var baseUrl = string.Equals(master.WebhookMode, "Production", StringComparison.OrdinalIgnoreCase)
            ? master.WebhookPublicUrl
            : master.WebhookActiveUrl;
        if (string.IsNullOrWhiteSpace(baseUrl)) { return (null, null); }
        return ($"{baseUrl!.TrimEnd('/')}/webhooks/evolution", master.WebhookToken);
    }

    public async Task<Admin.EvolutionRawResult> EvolutionCallAsync(Guid lineId, string method, string pathTemplate, object? body,
        bool requireConnected = true, CancellationToken cancellationToken = default)
    {
        // CON filtro global (sin IgnoreQueryFilters): el MCP corre en el tenant del token, asi que una linea de otro
        // tenant simplemente no existe aunque se cambie el id en la URL.
        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null) { return new Admin.EvolutionRawResult(false, 404, string.Empty, null, "La linea no existe."); }
        if (line.Provider != WhatsAppProvider.Evolution)
        {
            return new Admin.EvolutionRawResult(false, 400, string.Empty, null, "La linea no es de Evolution API.");
        }
        if (requireConnected && line.Status != WhatsAppLineStatus.Connected)
        {
            return new Admin.EvolutionRawResult(false, 409, string.Empty, null, "La linea no esta conectada.");
        }
        var server = await ResolveServerAsync(cancellationToken);
        if (server is null)
        {
            return new Admin.EvolutionRawResult(false, 503, string.Empty, null, "No hay servidor Evolution configurado para la empresa.");
        }
        var path = pathTemplate.Replace("{instance}", Uri.EscapeDataString(EvoInstance(line)), StringComparison.Ordinal);
        return await _client.CallAsync(server.Value.baseUrl, server.Value.apiKey, method, path, body, cancellationToken);
    }

    // Servidor efectivo (URL + API key descifrada) segun la eleccion del tenant.
    private async Task<(string baseUrl, string apiKey)?> ResolveServerAsync(CancellationToken ct)
    {
        var cfg = await _db.TenantEvolutionConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (cfg is not null && !cfg.UseMasterServer)
        {
            if (string.IsNullOrWhiteSpace(cfg.BaseUrl) || string.IsNullOrWhiteSpace(cfg.ApiTokenEncrypted)) { return null; }
            return (cfg.BaseUrl!, _secretProtector.Unprotect(cfg.ApiTokenEncrypted!));
        }
        var master = await _db.EvolutionMasterConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (master is null || string.IsNullOrWhiteSpace(master.BaseUrl) || string.IsNullOrWhiteSpace(master.ApiKeyEncrypted)) { return null; }
        return (master.BaseUrl!, _secretProtector.Unprotect(master.ApiKeyEncrypted!));
    }

    // Nombre de instancia unico en el servidor compartido: ecorex_<tenant>_<linea>.
    private static string EvoInstance(WhatsAppLine line) => $"ecorex_{line.TenantId:N}_{line.Id:N}";

    // Renderiza una plantilla a TEXTO libre para Evolution (que no usa HSM de Meta): compone header de texto +
    // cuerpo (con sus {{tokens}} sustituidos por los valores ya resueltos en bodyParams, en el orden de
    // VariablesJson) + footer. bodyParams[i] corresponde al i-esimo token de VariablesJson.
    internal static string RenderTemplateText(WhatsAppTemplate tpl, IReadOnlyList<string> bodyParams)
    {
        var body = tpl.BodyText ?? string.Empty;
        var tokens = ParseTemplateTokens(tpl.VariablesJson);
        for (var i = 0; i < tokens.Count; i++)
        {
            var val = i < bodyParams.Count ? (bodyParams[i] ?? string.Empty) : string.Empty;
            // {{token}} o {{ token }} (con espacios), nombre case-insensitive; MatchEvaluator evita que un '$'
            // en el valor se interprete como grupo de reemplazo.
            var pattern = @"\{\{\s*" + System.Text.RegularExpressions.Regex.Escape(tokens[i]) + @"\s*\}\}";
            body = System.Text.RegularExpressions.Regex.Replace(body, pattern, _ => val,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            // Por si la plantilla usa placeholders posicionales estilo Meta ({{1}}, {{2}}, ...).
            body = body.Replace("{{" + (i + 1) + "}}", val);
        }

        var sb = new System.Text.StringBuilder();
        if (tpl.HeaderType == WhatsAppTemplateHeaderType.Text && !string.IsNullOrWhiteSpace(tpl.HeaderText))
        {
            sb.Append(tpl.HeaderText!.Trim()).Append("\n\n");
        }
        sb.Append(body.Trim());
        if (!string.IsNullOrWhiteSpace(tpl.FooterText))
        {
            sb.Append("\n\n").Append(tpl.FooterText!.Trim());
        }
        return sb.ToString().Trim();
    }

    // Descarga el archivo del encabezado (URL publica, ej. /uploads/templates/...) para mandarlo por Evolution
    // en base64. Devuelve base64 + mime + nombre de archivo (del path de la URL). Null si no se pudo bajar.
    private async Task<(string Base64, string Mime, string FileName)?> FetchMediaAsync(string url, CancellationToken ct)
    {
        try
        {
            var http = _httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(20);
            using var resp = await http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) { return null; }
            var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length == 0) { return null; }
            var fileName = FileNameFromUrl(url);
            var mime = resp.Content.Headers.ContentType?.MediaType;
            if (string.IsNullOrWhiteSpace(mime))
            {
                var ext = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
                mime = ext == ".pdf" ? "application/pdf" : "application/octet-stream";
            }
            return (Convert.ToBase64String(bytes), mime!, fileName);
        }
        catch { return null; }
    }

    private static string FileNameFromUrl(string url)
    {
        try
        {
            var path = Uri.TryCreate(url, UriKind.Absolute, out var abs) ? abs.AbsolutePath : url;
            var name = System.IO.Path.GetFileName(path);
            return string.IsNullOrWhiteSpace(name) ? "documento" : Uri.UnescapeDataString(name);
        }
        catch { return "documento"; }
    }

    // VariablesJson se guarda con nombres PascalCase ("Token"/"Example"); PropertyNameCaseInsensitive lo lee
    // sin importar la capitalizacion (compat. con datos viejos en minuscula).
    private static readonly System.Text.Json.JsonSerializerOptions VarJsonOpts = new() { PropertyNameCaseInsensitive = true };

    // Nombres de los tokens de la plantilla EN ORDEN, desde VariablesJson ([{"Token":"cliente","Example":..}]).
    private static List<string> ParseTemplateTokens(string? variablesJson)
    {
        if (string.IsNullOrWhiteSpace(variablesJson)) { return new List<string>(); }
        try
        {
            var vars = System.Text.Json.JsonSerializer.Deserialize<List<WhatsAppTemplateVariable>>(variablesJson, VarJsonOpts);
            return vars?.Where(v => !string.IsNullOrWhiteSpace(v.Token)).Select(v => v.Token.Trim()).ToList() ?? new List<string>();
        }
        catch (System.Text.Json.JsonException) { return new List<string>(); }
    }

    private static string? NormalizeBaseUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return null; }
        var url = raw.Trim().TrimEnd('/');
        if (url.EndsWith("/manager", StringComparison.OrdinalIgnoreCase)) { url = url[..^"/manager".Length]; }
        return url.TrimEnd('/');
    }

    private string Mask(string encrypted)
    {
        string value;
        try { value = _secretProtector.Unprotect(encrypted); }
        catch { return "(re-ingresar)"; }
        return value.Length <= 4 ? "****" : $"{new string('*', Math.Min(value.Length - 4, 8))}{value[^4..]}";
    }

    private static WhatsAppLineDto Map(WhatsAppLine l) => WhatsAppLineService.Map(l);
}
