using System.Text;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Workflows;

/// <inheritdoc />
public sealed class NodeNotifyService : INodeNotifyService
{
    private readonly IApplicationDbContext _db;
    private readonly INotifyTokenResolver _tokens;
    private readonly INotificationChannelSender _sender;
    private readonly INotifyLinkBuilder _link;
    private readonly Forms.IQuoteDocumentRenderer _quoteDoc;
    private readonly IWorkflowDecisionLinkService _decisionLinks;
    private readonly Notifications.ITemplateMediaStore _mediaStore;
    private readonly ILogger<NodeNotifyService> _logger;
    // Resolucion PEREZOSA del portal de cotizacion ({rfq.enlace}): evita un ciclo de DI (portal -> requerimientos ->
    // tareas -> motor de flujos -> notificaciones). Null en dobles de prueba.
    private readonly IServiceProvider? _services;

    public NodeNotifyService(IApplicationDbContext db, INotifyTokenResolver tokens, INotificationChannelSender sender,
        INotifyLinkBuilder link, Forms.IQuoteDocumentRenderer quoteDoc, IWorkflowDecisionLinkService decisionLinks,
        Notifications.ITemplateMediaStore mediaStore, ILogger<NodeNotifyService> logger, IServiceProvider? services = null)
    {
        _services = services;
        _db = db;
        _tokens = tokens;
        _sender = sender;
        _link = link;
        _quoteDoc = quoteDoc;
        _decisionLinks = decisionLinks;
        _mediaStore = mediaStore;
        _logger = logger;
    }

    public async Task NotifyStepArrivalAsync(Guid nodeId, Guid stepId, Guid? taskId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        try
        {
            var nodeInfo = await _db.WorkflowNodes.AsNoTracking()
                .Where(n => n.Id == nodeId)
                .Select(n => new { n.Name, n.NotifyJson })
                .FirstOrDefaultAsync(cancellationToken);
            var config = NodeNotifyConfig.Parse(nodeInfo?.NotifyJson);
            if (config.IsEmpty) { return; }
            var nodeName = nodeInfo?.Name;

            var step = await _db.WorkflowStepHistories.AsNoTracking()
                .Where(s => s.Id == stepId)
                .Select(s => new { s.AssignedToTenantUserId })
                .FirstOrDefaultAsync(cancellationToken);

            Domain.Entities.TaskItem? task = null;
            if (taskId is Guid tid)
            {
                task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tid, cancellationToken);
            }

            var baseTokens = task is not null
                ? await _tokens.BuildAsync(task, cancellationToken)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var link = task is not null ? _link.BuildTaskLink(task.Id) : null;

            // El enlace a la tarea se expone TAMBIEN como variable de plantilla (por nombre): una plantilla HSM
            // con {{enlace}}/{{url}}/{{link}} recibe el deep-link (el canal de texto lo agrega aparte con IncluirEnlace).
            var tokens = new Dictionary<string, string>(baseTokens, StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(link))
            {
                tokens["enlace"] = link!;
                tokens["url"] = link!;
                tokens["link"] = link!;
            }

            _logger.LogInformation("[NODE-NOTIFY] nodo {NodeId} paso {StepId}: procesando {Count} regla(s) al llegar.",
                nodeId, stepId, config.Reglas!.Count);
            foreach (var rule in config.Reglas!)
            {
                try
                {
                    await DispatchRuleAsync(rule, task, step?.AssignedToTenantUserId, tokens, link, actorUserId, stepId, nodeName, cancellationToken);
                    _logger.LogInformation("[NODE-NOTIFY] regla {Canal} procesada (nodo {NodeId}, paso {StepId}).",
                        rule.Canal, nodeId, stepId);
                }
                catch (Exception ex)
                {
                    // Un envio fallido no frena las demas reglas, PERO ya no es silencioso: queda en el log con
                    // el motivo (antes "no llegaba el mensaje" y no habia rastro de por que).
                    _logger.LogWarning(ex, "[NODE-NOTIFY] fallo al ENVIAR la regla {Canal} del nodo {NodeId} (paso {StepId}): {Motivo}",
                        rule.Canal, nodeId, stepId, ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            // Best-effort: una notificacion nunca debe romper el avance del flujo. Pero se registra el motivo.
            _logger.LogWarning(ex, "[NODE-NOTIFY] fallo GENERAL notificando la llegada al nodo {NodeId} (paso {StepId}): {Motivo}",
                nodeId, stepId, ex.Message);
        }
    }

    private async Task DispatchRuleAsync(NodeNotifyRule rule, Domain.Entities.TaskItem? task, Guid? stepAssigneeId,
        IReadOnlyDictionary<string, string> tokens, string? link, Guid actor, Guid stepId, string? nodeName, CancellationToken ct)
    {
        // Enlaces publicos de decision del cliente que ESTA regla emite: se genera (o reusa) un token por
        // salida y su URL /d/{token} se inyecta bajo la variable configurada (para el llenado por nombre de la
        // plantilla o el token {Variable} del cuerpo) Y se mapea por ETIQUETA de boton, para poder inyectarla
        // como parametro de un boton URL dinamico de la plantilla en el envio.
        IReadOnlyDictionary<string, string>? decisionLinksByButtonLabel = null;
        if (rule.EnlacesDecision is { Count: > 0 })
        {
            var copy = new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase);
            var byLabel = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in rule.EnlacesDecision)
            {
                // Ola 2: el footer se resuelve AQUI (los tokens ya estan calculados) y viaja ya sustituido
                // al token, para que la pagina lo pinte tal cual. Ola 3: surveyJson se arma del formulario.
                var footerResolved = string.IsNullOrWhiteSpace(d.FooterHtml)
                    ? null : _tokens.Render(d.FooterHtml, tokens);
                var surveyJson = await BuildSurveyJsonAsync(d.SurveyFormDefId, ct);
                var url = await _decisionLinks.EnsureLinkAsync(stepId, d.TargetNodeId, d.Capture,
                    d.ObservationRequired, d.ButtonLabel, d.ExpiryHours, footerResolved, surveyJson, d.ApplyTagId, ct);
                if (string.IsNullOrWhiteSpace(url)) { continue; }
                if (!string.IsNullOrWhiteSpace(d.Variable)) { copy[d.Variable.Trim()] = url!; }
                if (!string.IsNullOrWhiteSpace(d.ButtonLabel)) { byLabel[d.ButtonLabel!.Trim()] = url!; }
            }
            tokens = copy;
            decisionLinksByButtonLabel = byLabel.Count > 0 ? byLabel : null;
        }

        // Portal de cotizacion del proveedor: si la regla usa {rfq.enlace} (mensaje, asunto o variables de la
        // plantilla), se crea/reusa el enlace publico ligado a la tarea portadora de la RFQ.
        if (task is not null && UsaToken(rule, "rfq.enlace")
            && _services?.GetService(typeof(Requerimientos.IRfqPortalService)) is Requerimientos.IRfqPortalService portal)
        {
            var url = await portal.AsegurarEnlaceAsync(task.Id, task.TenantId, ct);
            if (!string.IsNullOrWhiteSpace(url))
            {
                tokens = new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase) { ["rfq.enlace"] = url! };
            }
        }

        // Portal de la ORDEN DE COMPRA del proveedor: si la regla usa {oc.enlace}, se crea/reusa el enlace publico
        // ligado a la tarea de la OC (ver la orden, descargar el PDF y confirmar el pedido).
        if (task is not null && UsaToken(rule, "oc.enlace")
            && _services?.GetService(typeof(Requerimientos.IOcPortalService)) is Requerimientos.IOcPortalService ocPortal)
        {
            var url = await ocPortal.AsegurarEnlaceAsync(task.Id, task.TenantId, ct);
            if (!string.IsNullOrWhiteSpace(url))
            {
                tokens = new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase) { ["oc.enlace"] = url! };
            }
        }

        var body = _tokens.Render(rule.Mensaje, tokens);
        var bodyWithLink = AppendLink(body, rule.IncluirEnlace ? link : null);

        switch (rule.Canal)
        {
            case NotifyChannel.WhatsAppGrupo:
                if (string.IsNullOrWhiteSpace(rule.GrupoJid) || rule.LineaGrupoId is not Guid glid) { return; }
                await _sender.SendWhatsAppGroupAsync(glid, rule.GrupoJid!.Trim(), bodyWithLink, actor, ct);
                return;

            case NotifyChannel.Telegram:
                if (string.IsNullOrWhiteSpace(rule.ChatId)) { return; }
                await _sender.SendTelegramAsync(rule.ChatId!.Trim(), bodyWithLink, ct);
                return;
        }

        // Correo / WhatsApp plantilla: resolver destinatario (correo + telefono). Puede ser el CONTACTO de la
        // tarea (el cliente) o un usuario del tenant (asignado del paso o uno elegido).
        string? email, phone;
        if (rule.Destino == NodeNotifyRecipient.ContactoTarea)
        {
            email = task?.RequesterEmail;
            phone = task?.RequesterPhone;
        }
        else
        {
            var userId = rule.Destino == NodeNotifyRecipient.Usuario ? rule.UsuarioId : stepAssigneeId;
            if (userId is not Guid uid) { return; }
            var user = await _db.TenantUsers.AsNoTracking()
                .Where(u => u.Id == uid)
                .Select(u => new { u.Email, u.Phone })
                .FirstOrDefaultAsync(ct);
            if (user is null) { return; }
            email = user.Email;
            phone = user.Phone;
        }

        switch (rule.Canal)
        {
            case NotifyChannel.Correo when !string.IsNullOrWhiteSpace(email):
                var subject = string.IsNullOrWhiteSpace(rule.Asunto)
                    ? "Notificacion de tarea"
                    : _tokens.Render(rule.Asunto, tokens);
                // PDF del formulario adjunto (si la regla lo pide), igual que en WhatsApp: p.ej. la Orden de compra
                // que el paso del flujo entrega al proveedor. Si no se pudo generar, el correo sale igual (con el
                // cuerpo y sus enlaces) y el motivo queda en el log de ResolveFormPdfAsync.
                if (rule.AdjuntarPdfFormDefId is Guid mailFormDefId && task is not null)
                {
                    var (mailDoc, mailFail) = await ResolveFormPdfAsync(task, mailFormDefId, rule.AdjuntarPdfTemplateId, ct);
                    if (mailDoc is not null)
                    {
                        await _sender.SendEmailWithAttachmentsAsync(email!, subject, BuildEmailHtml(bodyWithLink),
                            [new Common.EmailAttachment(mailDoc.FileName, mailDoc.MimeType, mailDoc.Bytes)], ct);
                        break;
                    }
                    _logger.LogWarning("Notify correo: se envia SIN el PDF adjunto de la tarea {Numero}: {Motivo}", task.Number, mailFail);
                }
                await _sender.SendEmailAsync(email!, subject, BuildEmailHtml(bodyWithLink), ct);
                break;

            case NotifyChannel.WhatsApp when !string.IsNullOrWhiteSpace(phone) && !string.IsNullOrWhiteSpace(rule.Plantilla) && rule.LineaId is Guid lineId:
                // La plantilla HSM llena sus variables por NOMBRE con el mapa de tokens. Si la regla ATA
                // variables a expresiones (rule.Variables), se resuelven aqui (tokens {tarea.x}/{form.x}/
                // {sistema.fecha}) y se inyectan bajo el nombre de la variable, para que el llenado por nombre
                // tome ese valor. Las variables sin binding conservan el llenado automatico (compat. atras).
                var waTokens = tokens;
                if (rule.Variables is { Count: > 0 })
                {
                    var copy = new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase);
                    foreach (var (varToken, expr) in rule.Variables)
                    {
                        if (string.IsNullOrWhiteSpace(varToken) || string.IsNullOrWhiteSpace(expr)) { continue; }
                        copy[StripAccents(varToken.Trim().ToLowerInvariant())] = _tokens.Render(expr, tokens);
                    }
                    waTokens = copy;
                }
                // Cotizacion adjunta (si la regla la pide): se resuelve/renderiza ANTES para decidir el envio.
                // En Evolution va COMBINADA (un solo mensaje = documento con el cuerpo de la plantilla como
                // caption) para no mandar "texto" + "documento" por separado. En otros proveedores se manda la
                // plantilla y luego el documento aparte (comportamiento anterior).
                Forms.QuoteDocument? cotDoc = null;
                string? cotFailReason = null;   // motivo ESPECIFICO si el PDF no se pudo generar (va a la nota visible)
                if (rule.AdjuntarPdfFormDefId is Guid formDefId && task is not null)
                {
                    (cotDoc, cotFailReason) = await ResolveFormPdfAsync(task, formDefId, rule.AdjuntarPdfTemplateId, ct);
                }
                var provider = await _db.WhatsAppLines.AsNoTracking()
                    .Where(l => l.Id == lineId).Select(l => (Domain.Enums.WhatsAppProvider?)l.Provider).FirstOrDefaultAsync(ct);

                // Tipo de encabezado de la plantilla: si es MEDIA (Documento/Imagen/Video), su archivo va por ENVIO
                // (no es fijo). Con un PDF de cotizacion, se publica a una URL publica y se manda como HEADER de la
                // plantilla (YCloud/Cloud). Sin esto, Meta descarta el mensaje por faltarle el parametro del header.
                var headerType = await _db.WhatsAppTemplates.AsNoTracking()
                    .Where(t => t.Name == rule.Plantilla && t.IsActive
                        && (string.IsNullOrWhiteSpace(rule.Idioma) || t.Language == rule.Idioma))
                    .Select(t => (Domain.Enums.WhatsAppTemplateHeaderType?)t.HeaderType)
                    .FirstOrDefaultAsync(ct);
                var templateHasMediaHeader = headerType is Domain.Enums.WhatsAppTemplateHeaderType.Document
                    or Domain.Enums.WhatsAppTemplateHeaderType.Image or Domain.Enums.WhatsAppTemplateHeaderType.Video;

                string? headerMediaType = null, headerMediaUrl = null;
                if (cotDoc is not null && templateHasMediaHeader
                    && Ecorex.Application.Tenancy.WhatsAppProviderRules.IsMetaLine(provider))
                {
                    headerMediaUrl = await _mediaStore.PublishAsync(cotDoc.Bytes, cotDoc.FileName, ct);
                    headerMediaType = headerType switch
                    {
                        Domain.Enums.WhatsAppTemplateHeaderType.Image => "image",
                        Domain.Enums.WhatsAppTemplateHeaderType.Video => "video",
                        _ => "document"
                    };
                }

                WhatsAppSendOutcome waOutcome;
                if (cotDoc is not null && provider == Domain.Enums.WhatsAppProvider.Evolution)
                {
                    // Evolution: documento + cuerpo COMBINADOS en un solo mensaje (no usa HSM de Meta).
                    var b64 = Convert.ToBase64String(cotDoc.Bytes);
                    waOutcome = await _sender.SendWhatsAppTemplateAsync(lineId, phone!, rule.Plantilla!, rule.Idioma, waTokens, actor,
                        b64, cotDoc.MimeType, cotDoc.FileName, cancellationToken: ct);
                }
                else if (templateHasMediaHeader && rule.AdjuntarPdfFormDefId is not null && cotDoc is null)
                {
                    // Se configuro adjuntar el PDF (de la cotizacion) como encabezado, pero NO se pudo generar el
                    // documento (el render devolvio null: plantilla de impresion vacia, sin respuesta anclada o
                    // fallo de Chromium; el motivo real ya quedo en el log de ResolveFormPdfAsync). La plantilla
                    // EXIGE un documento en el header: no se envia a ciegas porque Meta lo descartaria en silencio
                    // tras un HTTP 200 (el clasico "no llego"). Se deja el motivo VISIBLE con la nota de abajo.
                    _logger.LogWarning(
                        "Notify WhatsApp '{Plantilla}' NO enviada: la plantilla exige documento en el encabezado y no se pudo generar el PDF (formDef {FormDefId}, plantilla impresion {TemplateId}).",
                        rule.Plantilla, rule.AdjuntarPdfFormDefId, rule.AdjuntarPdfTemplateId);
                    waOutcome = new WhatsAppSendOutcome(false,
                        cotFailReason
                        ?? "La plantilla exige un documento en el encabezado y no se pudo generar el PDF de la cotizacion (revisa la plantilla de impresion y que el formulario tenga datos).");
                }
                else if (headerMediaType is not null && headerMediaUrl is null)
                {
                    // La plantilla EXIGE un documento en el header pero no se pudo publicar (falta ECOREX_PUBLIC_BASE_URL):
                    // no se envia a ciegas (Meta lo descartaria). Motivo visible via el registro de fallo de abajo.
                    waOutcome = new WhatsAppSendOutcome(false,
                        "La plantilla tiene encabezado de documento y no hay URL publica para el archivo (falta configurar ECOREX_PUBLIC_BASE_URL).");
                }
                else
                {
                    // YCloud/Cloud: plantilla + (si aplica) el documento como HEADER de la propia plantilla.
                    waOutcome = await _sender.SendWhatsAppTemplateAsync(lineId, phone!, rule.Plantilla!, rule.Idioma, waTokens, actor,
                        headerMediaTypeOverride: headerMediaType, headerMediaUrlOverride: headerMediaUrl,
                        headerMediaFileNameOverride: cotDoc?.FileName,
                        decisionLinksByButtonLabel: decisionLinksByButtonLabel, cancellationToken: ct);
                    // Documento aparte SOLO si NO fue como header (compat. atras; en YCloud igual no se soporta).
                    if (cotDoc is not null && headerMediaUrl is null)
                    {
                        var b64 = Convert.ToBase64String(cotDoc.Bytes);
                        await _sender.SendWhatsAppDocumentAsync(lineId, phone!, b64, cotDoc.MimeType, cotDoc.FileName, null, actor, ct);
                    }
                }

                // Si el proveedor (Meta/YCloud) RECHAZO el envio, se deja rastro VISIBLE con el motivo en la
                // conversacion del contacto: antes un "no llego" quedaba totalmente invisible (el sender ya lo
                // loguea; aqui ademas lo hace legible para el usuario). Best-effort, envuelto en try/catch.
                if (!waOutcome.Ok && rule.Destino == NodeNotifyRecipient.ContactoTarea && task is not null)
                {
                    try { await RecordSendFailureNoteAsync(task, lineId, phone!, rule.Plantilla!, waOutcome.Error, headerMediaUrl, ct); }
                    catch { /* best-effort: registrar el fallo nunca debe romper el flujo */ }
                }

                // Contexto para el agente conversacional (SARA): si el mensaje SE ENVIO al CONTACTO (cliente) con
                // un enlace de decision y/o un archivo, se deja una NOTA en su conversacion, para que si el cliente
                // responde, el agente sepa de que se trata (el envio del flujo antes no dejaba rastro en el hilo).
                // Solo si el envio fue OK: si Meta lo rechazo, la nota de arriba ya explica el fallo.
                if (waOutcome.Ok && rule.Destino == NodeNotifyRecipient.ContactoTarea && task is not null)
                {
                    try
                    {
                        // La nota para el agente admite tokens de la tarea ({tarea.cliente}, {tarea.numero}, ...):
                        // se renderiza aqui (antes iba en crudo) para que el contexto quede completo.
                        var notaAgenteRender = string.IsNullOrWhiteSpace(rule.NotaAgente)
                            ? null : _tokens.Render(rule.NotaAgente, tokens);
                        var decisionLabels = rule.EnlacesDecision?
                            .Where(d => !string.IsNullOrWhiteSpace(d.ButtonLabel))
                            .Select(d => d.ButtonLabel!.Trim()).ToList();
                        await RecordContactShareObservationAsync(
                            task, lineId, phone!, nodeName, rule.EnlacesDecision is { Count: > 0 }, decisionLabels, cotDoc, headerMediaUrl, notaAgenteRender, waOutcome.MessageId, ct);
                    }
                    catch { /* best-effort: la nota de contexto nunca debe romper la notificacion */ }
                }
                break;
        }
    }

    // Resuelve la respuesta del formulario <paramref name="formDefId"/> anclada a la tarea (Reference == numero o
    // "numero-n") y la renderiza a PDF. Devuelve null si no hay respuesta o falla el render (best-effort).
    // Devuelve el PDF de la cotizacion y, cuando NO se puede generar, el MOTIVO ESPECIFICO (texto corto) para
    // que la nota visible de "Fallos de envio" delate la causa real SIN tener que leer el log del servidor por
    // SSH: distingue "no hay respuesta anclada del formulario que el nodo adjunta" vs "el render rindio vacio"
    // vs "excepcion al renderizar". Pdf no nulo => FailReason nulo (exito).
    private async Task<(Forms.QuoteDocument? Pdf, string? FailReason)> ResolveFormPdfAsync(Domain.Entities.TaskItem task, Guid formDefId, Guid? templateId, CancellationToken ct)
    {
        try
        {
            // Respuesta del COT anclada a la tarea. IsActive (ADR-0065) es la marca EXCLUSIVA y OPCIONAL de
            // "formulario activo por defecto": si NINGUNA respuesta esta marcada, la tarea usa igual la
            // original (misma logica que la UI). Antes se exigia IsActive==true estricto, asi que una
            // cotizacion nunca marcada activa (el caso normal, una sola respuesta) NO se adjuntaba. Ahora se
            // prefiere la marcada activa y, si no hay, la original/mas antigua anclada (aunque sea borrador).
            var num = task.Number;
            var responseId = await _db.FormResponses.AsNoTracking()
                .Where(r => r.DefinitionId == formDefId && r.Reference != null
                    && (r.Reference == num || r.Reference.StartsWith(num + "-")))
                .OrderByDescending(r => r.IsActive)
                .ThenBy(r => r.CreatedAt)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefaultAsync(ct);
            if (responseId is not Guid rid)
            {
                // No hay respuesta del formulario anclada a la tarea: no hay nada que adjuntar. Se nombra el
                // formulario que el nodo ESPERA, porque el caso tipico es un desajuste (el nodo adjunta el
                // formulario "Cotizacion" pero en la tarea solo esta diligenciado "Registro cotizaciones").
                var formTitle = await _db.FormDefinitions.AsNoTracking()
                    .Where(f => f.Id == formDefId).Select(f => f.Title).FirstOrDefaultAsync(ct);
                _logger.LogWarning(
                    "ResolveFormPdf: sin respuesta del formulario {FormDefId} ({FormTitle}) anclada a la tarea {Numero}; no se adjunta PDF.",
                    formDefId, formTitle, num);
                return (null, $"La tarea no tiene diligenciada una respuesta del formulario '{formTitle ?? formDefId.ToString()}' (ref {num}); el nodo adjunta ESE formulario y no lo encontro. Verifica que la cotizacion de la tarea sea de ese formulario y que el nodo apunte al formulario correcto.");
            }

            var pdf = await _quoteDoc.RenderResponsePdfAsync(rid, templateId, ct);
            if (pdf is null)
            {
                // La respuesta existe pero el render devolvio null (plantilla de impresion vacia o PDF vacio).
                _logger.LogWarning(
                    "ResolveFormPdf: el render de la respuesta {ResponseId} (formulario {FormDefId}, plantilla impresion {TemplateId}) devolvio null; no se adjunta PDF.",
                    rid, formDefId, templateId);
                return (null, "La respuesta del formulario SI existe, pero la plantilla de impresion rindio un PDF vacio (revisa la plantilla de impresion configurada en el nodo para el adjunto).");
            }

            return (pdf, null);
        }
        catch (Exception ex)
        {
            // best-effort: el adjunto no debe romper la notificacion, pero el motivo YA NO se traga en silencio
            // (antes un fallo de Chromium/plantilla dejaba "no llego" sin rastro alguno en el log).
            _logger.LogWarning(ex,
                "ResolveFormPdf: fallo al generar el PDF del formulario {FormDefId} (plantilla impresion {TemplateId}) para la tarea {Numero}.",
                formDefId, templateId, task.Number);
            return (null, $"Error al renderizar el PDF de la cotizacion: {ex.Message}");
        }
    }

    /// <summary>
    /// Resuelve la conversacion del contacto TOLERANDO el prefijo de pais. La conversacion de SARA se crea
    /// desde el ENTRANTE del cliente, cuyo numero llega internacional (p.ej. 57 + 10 digitos); pero el
    /// RequesterPhone de la tarea a veces viene SIN indicativo (10 digitos). Si se casa exacto, la nota del
    /// flujo cae en un hilo HUERFANO que el agente nunca lee. Aqui se casa por el numero nacional significativo
    /// (ultimos 10 digitos) dentro de la misma linea, prefiriendo la conversacion mas activa, para que la nota
    /// aterrice en el hilo real de SARA. Devuelve la entidad RASTREADA (el llamador actualiza LastMessageAt).
    /// </summary>
    private async Task<Domain.Entities.Conversation?> FindContactConversationAsync(Guid lineId, string digits, CancellationToken ct)
    {
        var tail = digits.Length >= 10 ? digits[^10..] : digits;
        return await _db.Conversations
            .Where(c => c.WhatsAppLineId == lineId && (c.ContactPhone == digits || c.ContactPhone.EndsWith(tail)))
            .OrderByDescending(c => c.LastMessageAt)
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Normaliza el telefono a forma INTERNACIONAL al CREAR una conversacion nueva, para que coincida con el
    /// ENTRANTE del cliente (que llega con indicativo, p.ej. 57...) y no quede un hilo huerfano cuando luego
    /// escriba. Hoy todos los tenants son Colombia: un movil nacional son 10 digitos que empiezan por 3, al que
    /// se antepone el indicativo 57. Un numero ya internacional (>=11 digitos) o que no calza el patron se deja
    /// igual (no se arriesga un indicativo incorrecto). Si aparece otro pais, ampliar aqui con su indicativo.
    /// </summary>
    private static string CanonicalizeMsisdn(string digits)
        => digits.Length == 10 && digits[0] == '3' ? "57" + digits : digits;

    /// <summary>
    /// Deja una NOTA en la conversacion de WhatsApp del contacto (misma clave (linea, telefono) que usa la
    /// ingesta de chat), para que el agente conversacional (SARA) tenga CONTEXTO si el cliente responde: sabe
    /// que se le envio un enlace de decision y/o un archivo, y por que proceso. Se guarda como saliente (nota
    /// simple): reusa la conversacion si existe o la crea. Best-effort; el llamador la envuelve en try/catch.
    /// </summary>
    private async Task RecordContactShareObservationAsync(
        Domain.Entities.TaskItem task, Guid lineId, string phone, string? nodeName, bool hasDecisionLink,
        IReadOnlyList<string>? decisionLabels, Forms.QuoteDocument? cotDoc, string? pdfPublicUrl, string? notaAgente,
        string? externalMessageId, CancellationToken ct)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) { return; }

        var conversation = await FindContactConversationAsync(lineId, digits, ct);
        var now = DateTimeOffset.UtcNow;
        if (conversation is null)
        {
            conversation = new Domain.Entities.Conversation
            {
                TenantId = task.TenantId,
                ContactPhone = CanonicalizeMsisdn(digits),
                WhatsAppLineId = lineId,
                LastMessageAt = now
            };
            _db.Conversations.Add(conversation);
        }
        else
        {
            conversation.LastMessageAt = now;
        }
        // ADR-0125 v2: el flujo ACABA de notificar al cliente sobre ESTA tarea por este hilo -> la tarea pasa a ser
        // la DUEÑA ACTUAL del hilo, para que un soporte de pago que el cliente mande despues (fuera de cualquier hold)
        // caiga en ella. El ultimo caso que engancha gana la titularidad (sobreescribe un negocio anterior).
        conversation.CurrentTaskItemId = task.Id;

        // Observacion ENRIQUECIDA (rotulada): numero de caso/tarea, nodo que la genero, cliente y que se envio.
        // Sirve de contexto para SARA (si el cliente responde) y para el agente del NODO (bitacora de actividad).
        var sb = new StringBuilder();
        sb.Append("Nota interna del flujo: se envio un mensaje de WhatsApp al cliente.");
        sb.Append($" Tarea: {task.Number}");
        if (!string.IsNullOrWhiteSpace(task.Title)) { sb.Append($" - {task.Title}"); }
        sb.Append('.');
        if (!string.IsNullOrWhiteSpace(nodeName)) { sb.Append($" Nodo que lo genero: {nodeName!.Trim()}."); }
        if (!string.IsNullOrWhiteSpace(task.RequesterName))
        {
            sb.Append($" Cliente: {task.RequesterName!.Trim()}");
            if (!string.IsNullOrWhiteSpace(task.RequesterPhone)) { sb.Append($" ({task.RequesterPhone!.Trim()})"); }
            sb.Append('.');
        }
        var enviado = new List<string>();
        if (hasDecisionLink)
        {
            enviado.Add(decisionLabels is { Count: > 0 }
                ? $"enlace de decision (opciones: {string.Join(" / ", decisionLabels)})"
                : "enlace de decision (el cliente puede responder por el enlace)");
        }
        if (cotDoc is not null)
        {
            // Se registra tambien la URL PUBLICA del PDF (la que YCloud/Meta descarga como header de la plantilla):
            // asi se puede ABRIR desde la bitacora para verificar que el PDF se genero y es alcanzable. Null cuando
            // el proveedor no usa URL (Evolution manda bytes) o la plantilla no lleva header de media.
            enviado.Add(string.IsNullOrWhiteSpace(pdfPublicUrl)
                ? $"cotizacion adjunta ({cotDoc.FileName})"
                : $"cotizacion adjunta ({cotDoc.FileName}) - PDF: {pdfPublicUrl}");
        }
        if (enviado.Count > 0) { sb.Append($" Se envio: {string.Join(" + ", enviado)}."); }
        // Nota que el usuario escribio en la config del nodo para dar CONTEXTO al agente (que se gestiono).
        // notaAgente YA viene renderizada con los tokens de la tarea ({tarea.cliente}, etc.) por el llamador.
        if (!string.IsNullOrWhiteSpace(notaAgente)) { sb.Append($" Contexto para el agente: {notaAgente.Trim()}"); }
        // Texto base (sin el cierre dirigido a SARA): sirve para la BITACORA DE LA ACTIVIDAD, que SI lee el
        // agente del NODO de flujo (WorkflowAgentContextBuilder) -antes quedaba ciego a que ya se envio la
        // cotizacion-. Es durable (vive en la tarea), asi que sobrevive a un reinicio de conversacion.
        var bitacoraText = sb.ToString();
        sb.Append(" Si el cliente escribe, es en respuesta a esto.");

        _db.Messages.Add(new Domain.Entities.Message
        {
            TenantId = task.TenantId,
            ConversationId = conversation.Id,
            Direction = Domain.Enums.MessageDirection.Outbound,
            Body = sb.ToString(),
            MessageType = "text",
            SentByName = "Sistema (flujo)",
            SentAt = now,
            // Se estampa el id del proveedor (YCloud wamid) y el estado inicial "sent": asi el webhook de estado
            // correlaciona esta saliente del flujo y la actualiza a delivered/read (o failed si Meta la rechaza
            // luego: el caso "accepted y despues failed"). Sin esto, la ENTREGA del flujo era invisible y solo se
            // veian los fallos. Null cuando el proveedor no devolvio id (Evolution) -> queda sin estado, como antes.
            ExternalId = string.IsNullOrWhiteSpace(externalMessageId) ? null : externalMessageId,
            DeliveryStatus = string.IsNullOrWhiteSpace(externalMessageId) ? null : "sent"
        });
        // ADR-0119 (contexto del agente de seguimiento): la misma observacion va a la bitacora de la ACTIVIDAD,
        // para que el agente del nodo sepa que ya se envio la cotizacion al cliente y pueda hacer el seguimiento.
        _db.TaskItemActivities.Add(new Domain.Entities.TaskItemActivity
        {
            TenantId = task.TenantId,
            TaskItemId = task.Id,
            Type = Domain.Enums.TaskActivityType.Action,
            ActorName = "Sistema (flujo)",
            Text = SurrogateText.SafeTruncate(bitacoraText, 4000)!
        });
        // Y a la BITACORA DEL AGENTE (/bitacora-agente): se registra el envio del flujo en el log de atencion
        // de la conversacion, atribuido al agente ligado a la linea. Asi la conversacion aparece ahi y el agente
        // conversacional (SARA) tiene el contexto cuando el cliente responda -incluso tras reiniciar la conversacion-.
        var boundAgentId = await _db.AiAgentLineBindings.AsNoTracking()
            .Where(b => b.WhatsAppLineId == lineId)
            .Select(b => (Guid?)b.AgentId)
            .FirstOrDefaultAsync(ct);
        if (boundAgentId is Guid aid)
        {
            _db.AiAgentRunLogs.Add(new Domain.Entities.AiAgentRunLog
            {
                TenantId = task.TenantId,
                ConversationId = conversation.Id,
                AgentId = aid,
                OccurredAt = now,
                Kind = Domain.Enums.AiAgentRunLogKind.Info,
                Title = $"El flujo envio un mensaje al cliente - tarea {task.Number}",
                Content = bitacoraText
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Deja una NOTA VISIBLE del FALLO de envio en la conversacion del contacto (misma clave (linea, telefono)
    /// que usa la ingesta de chat), para que el "no llego" deje de ser invisible: el usuario ve el motivo que
    /// devolvio Meta/YCloud. Se guarda como nota interna del sistema (no sale al cliente). Best-effort.
    /// </summary>
    private async Task RecordSendFailureNoteAsync(
        Domain.Entities.TaskItem task, Guid lineId, string phone, string plantilla, string? reason, string? pdfPublicUrl, CancellationToken ct)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) { return; }

        var conversation = await FindContactConversationAsync(lineId, digits, ct);
        var now = DateTimeOffset.UtcNow;
        if (conversation is null)
        {
            conversation = new Domain.Entities.Conversation
            {
                TenantId = task.TenantId,
                ContactPhone = CanonicalizeMsisdn(digits),
                WhatsAppLineId = lineId,
                LastMessageAt = now
            };
            _db.Conversations.Add(conversation);
        }
        else
        {
            conversation.LastMessageAt = now;
        }

        var sb = new StringBuilder();
        sb.Append($"⚠ No se pudo enviar el WhatsApp de la plantilla '{plantilla}' en el proceso {task.Number}");
        if (!string.IsNullOrWhiteSpace(task.Title)) { sb.Append($" - {task.Title}"); }
        sb.Append(". Motivo: ");
        sb.Append(string.IsNullOrWhiteSpace(reason) ? "sin detalle del proveedor." : reason!.Trim());
        // Si el PDF SI se publico (la plantilla lleva header de documento y el render funciono) pero el envio
        // igual fallo, se deja la URL PUBLICA para ABRIRLA y descartar que el problema sea el archivo
        // (inalcanzable, vacio, content-type o tamano). Null cuando no hubo PDF (no se genero) o el proveedor
        // no usa URL.
        if (!string.IsNullOrWhiteSpace(pdfPublicUrl))
        {
            sb.Append($" | PDF de la cotizacion publicado (abrelo para verificar que se genero y es alcanzable): {pdfPublicUrl}");
        }

        _db.Messages.Add(new Domain.Entities.Message
        {
            TenantId = task.TenantId,
            ConversationId = conversation.Id,
            Direction = Domain.Enums.MessageDirection.Outbound,
            Body = sb.ToString(),
            MessageType = "text",
            // Rechazo SINCRONO del envio (Meta/YCloud lo rechazo, o falta plantilla/numero): no se persistio ningun
            // saliente, asi que esta nota ES el registro del fallo para que aparezca en "Fallos de envio".
            DeliveryStatus = "failed",
            DeliveryError = string.IsNullOrWhiteSpace(reason) ? "sin detalle del proveedor" : reason!.Trim(),
            SentByName = "Sistema (flujo)",
            SentAt = now
        });
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>True si la regla usa el token {ns.clave} en el mensaje, el asunto o las variables de la plantilla.</summary>
    private static bool UsaToken(NodeNotifyRule rule, string clave)
    {
        static bool Tiene(string? s, string k) => !string.IsNullOrEmpty(s) && s.Contains("{" + k + "}", StringComparison.OrdinalIgnoreCase);
        return Tiene(rule.Mensaje, clave) || Tiene(rule.Asunto, clave)
            || (rule.Variables?.Values.Any(v => Tiene(v, clave)) ?? false);
    }

    private static string AppendLink(string body, string? link)
    {
        if (string.IsNullOrWhiteSpace(link)) { return body; }
        return string.IsNullOrWhiteSpace(body) ? link! : body + "\n\n" + link;
    }

    // Ola 3: arma el JSON de la encuesta (preguntas del formulario reportable elegido) para congelarlo en el
    // token de decision. Devuelve null si no hay formulario o no tiene preguntas capturables.
    private async Task<string?> BuildSurveyJsonAsync(Guid? surveyFormDefId, CancellationToken ct)
    {
        if (surveyFormDefId is not Guid formId) { return null; }
        var def = await _db.FormDefinitions.AsNoTracking()
            .Where(f => f.Id == formId).Select(f => new { f.Title }).FirstOrDefaultAsync(ct);
        if (def is null) { return null; }

        var rows = await _db.FormQuestions.AsNoTracking()
            .Where(q => q.DefinitionId == formId && !q.IsHidden)
            .OrderBy(q => q.SortOrder)
            .Select(q => new { q.FieldCode, q.Label, q.ControlType, q.Required, q.OptionsJson })
            .ToListAsync(ct);

        var questions = new List<DecisionSurveyQuestion>();
        foreach (var q in rows)
        {
            var type = SurveyTypeOf(q.ControlType);
            if (type is null) { continue; } // controles de maquetacion (heading/divider/etc.) no se preguntan.
            if (string.IsNullOrWhiteSpace(q.FieldCode)) { continue; }
            var options = (type is "select" or "radio" or "multicheck") ? ParseOptionLabels(q.OptionsJson) : null;
            questions.Add(new DecisionSurveyQuestion(q.FieldCode, q.Label ?? q.FieldCode, type, q.Required, options));
        }
        if (questions.Count == 0) { return null; }

        var survey = new DecisionSurvey(formId, def.Title, questions);
        return JsonSerializer.Serialize(survey);
    }

    // Mapea el control del formulario al tipo SIMPLE que pinta la pagina de decision. Null = no se pregunta.
    private static string? SurveyTypeOf(FormControlType c) => c switch
    {
        FormControlType.Text or FormControlType.Barcode => "text",
        FormControlType.TextArea or FormControlType.Paragraph => "textarea",
        FormControlType.Select => "select",
        FormControlType.Radio => "radio",
        FormControlType.MultiCheck => "multicheck",
        FormControlType.Toggle => "toggle",
        FormControlType.Number => "number",
        FormControlType.Date or FormControlType.DateTime => "date",
        FormControlType.Time => "time",
        _ => null,
    };

    // Extrae las ETIQUETAS de las opciones del OptionsJson del formulario (tolera arreglo de strings o de
    // objetos { value, label } / { valor, etiqueta }). Best-effort: si no parsea, devuelve null.
    private static IReadOnlyList<string>? ParseOptionLabels(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(optionsJson);
            var root = doc.RootElement;
            var arr = root.ValueKind == JsonValueKind.Array ? root
                : (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("options", out var o) && o.ValueKind == JsonValueKind.Array ? o : default);
            if (arr.ValueKind != JsonValueKind.Array) { return null; }
            var list = new List<string>();
            foreach (var el in arr.EnumerateArray())
            {
                if (el.ValueKind == JsonValueKind.String) { var s = el.GetString(); if (!string.IsNullOrWhiteSpace(s)) { list.Add(s!); } }
                else if (el.ValueKind == JsonValueKind.Object)
                {
                    string? label = null;
                    foreach (var key in new[] { "label", "etiqueta", "text", "texto", "value", "valor" })
                    {
                        if (el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                        { label = v.GetString(); break; }
                    }
                    if (!string.IsNullOrWhiteSpace(label)) { list.Add(label!); }
                }
            }
            return list.Count == 0 ? null : list;
        }
        catch (JsonException) { return null; }
    }

    // Normaliza el nombre de una variable de plantilla igual que BuildTemplateParams (quita acentos) para que
    // el binding inyectado empareje con el llenado por nombre.
    private static string StripAccents(string text)
    {
        var d = text.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }
        return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
    }

    private static string BuildEmailHtml(string body)
    {
        var encoded = System.Net.WebUtility.HtmlEncode(body).Replace("\n", "<br>");
        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:system-ui,Segoe UI,Arial,sans-serif;font-size:14px;color:#111;\">");
        sb.Append(encoded);
        sb.Append("</div>");
        return sb.ToString();
    }
}
