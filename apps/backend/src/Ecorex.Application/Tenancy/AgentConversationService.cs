using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Orquesta la atencion REAL de un agente de IA sobre una conversacion de WhatsApp (linea + contacto).
/// Reconstruye la conversacion como turnos, ejecuta al agente (con sus herramientas de agenda), persiste
/// la bitacora de atencion y envia la respuesta por la linea. La sesion de cache es la conversacion, asi
/// que los datos de un cliente nunca se mezclan con los de otro. Se ejecuta en un scope con el TenantId
/// fijado por el despachador (atencion disparada por webhook, sin usuario autenticado).
/// </summary>
public interface IAgentConversationService
{
    Task RunAsync(Guid conversationId, CancellationToken cancellationToken = default);
}

public sealed class AgentConversationService : IAgentConversationService
{
    private readonly IApplicationDbContext _db;
    private readonly IAiProviderQuotaGuard? _quotaGuard;
    private readonly IAiInferenceService _inference;
    private readonly IChatService _chat;
    private readonly IAgentAssetReader _assets;
    private readonly IWhatsAppConnectorService _connector;

    // Cuantos mensajes recientes se reconstruyen como contexto del agente.
    private const int MaxTurns = 30;

    // Tope de adjuntos ENTRANTES que se mandan al modelo por corrida (costo). Si el cliente manda una rafaga
    // mas larga, se procesan los primeros de la tanda no respondida (los demas quedan guardados en la tarea).
    private const int MaxInboundAttachments = 8;

    // Pausa breve entre adjuntos consecutivos para preservar el ORDEN de llegada en WhatsApp
    // (el proveedor puede reordenar envios muy seguidos). Modesta a proposito: el despachador
    // procesa las conversaciones en un bucle secuencial, asi que un delay grande frenaria a las demas.
    private const int InterAttachmentDelayMs = 1500;

    public AgentConversationService(IApplicationDbContext db, IAiInferenceService inference, IChatService chat, IAgentAssetReader assets, IWhatsAppConnectorService connector,
        IAiProviderQuotaGuard? quotaGuard = null)
    {
        _quotaGuard = quotaGuard;
        _db = db;
        _inference = inference;
        _chat = chat;
        _assets = assets;
        _connector = connector;
    }

    public async Task RunAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        // El TenantId lo fija el despachador en el scope; el query filter resuelve el tenant correcto.
        var conv = await _db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
        if (conv?.WhatsAppLineId is not Guid lineId) { return; }

        // Hay un agente conectado a esta linea?
        var binding = await _db.AiAgentLineBindings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.WhatsAppLineId == lineId && b.IsConnected, cancellationToken);
        var agent = binding is null
            ? null
            : await _db.AiAgents.AsNoTracking().FirstOrDefaultAsync(a => a.Id == binding.AgentId && a.IsActive, cancellationToken);
        if (binding is null || agent is null)
        {
            // Sin agente nadie responde, salvo la confirmacion de una BAJA: tambien la piden quienes recibieron una
            // campana por una linea sin agente.
            await ConfirmOptOutAsync(conv, lineId, agentId: null, cancellationToken);
            return;
        }

        // LISTA NEGRA: si el numero del contacto esta bloqueado por el tenant, ningun agente lo atiende. Si el bloqueo
        // es por BAJA se confirma una sola vez. Va antes de la pausa por cupo: la confirmacion no usa el modelo.
        var blocked = await _db.TenantBlockedNumbers.AsNoTracking()
            .Select(b => b.Phone).ToListAsync(cancellationToken);
        if (AgentControlCommands.IsBlocked(conv.ContactPhone, blocked))
        {
            await ConfirmOptOutAsync(conv, lineId, agent.Id, cancellationToken);
            return;
        }

        // PROVEEDOR SIN CUPO/SALDO (2026-11-16): mientras su llamada esta pausada no se intenta ni se escribe nada en
        // la bitacora (antes cada barrido de 2 min dejaba Inbound+Prompt+Error por conversacion: 3.634 errores en una
        // noche). La conversacion sigue pendiente y el barrido la atiende cuando el proveedor vuelve a tener cupo.
        if (_quotaGuard?.IsPaused(agent.Provider, out _) == true) { return; }

        // ADR-0092: si un PASO DE FLUJO "posee" esta conversacion (pregunto por WhatsApp y espera la respuesta),
        // el agente conversacional se CALLA: la respuesta la procesa el agente del flujo, no SARA. Igual que el
        // silencio cuando un asesor humano toma el chat. La reanudacion del paso la hace ChatIngestService.
        var ownedByStep = await _db.WorkflowStepHistories.AsNoTracking()
            .AnyAsync(s => s.PendingWhatsAppConversationId == conversationId && s.IsCurrent, cancellationToken);
        if (ownedByStep) { return; }

        // ASESOR HUMANO: si el lead de esta conversacion esta asignado a una persona y sigue ACTIVO
        // (no archivado), el agente se calla y deja que el asesor humano atienda. Si el lead esta
        // archivado, el silencio NO aplica: el agente RETOMA la conversacion al entrar un mensaje nuevo.
        if (conv.LeadId is Guid leadId)
        {
            var lead = await _db.Leads.AsNoTracking()
                .Where(l => l.Id == leadId)
                .Select(l => new { l.AssignedToTenantUserId, l.ArchivedAt })
                .FirstOrDefaultAsync(cancellationToken);
            if (lead is { AssignedToTenantUserId: not null, ArchivedAt: null }) { return; }
        }

        // Reconstruimos la conversacion como turnos (lo mas reciente al final). Si la conversacion tiene un
        // punto de REINICIO de contexto (cierre "olvidar cliente", no destructivo), solo consideramos los
        // mensajes POSTERIORES a esa marca: el agente saluda desde cero aunque el historial siga en la BD.
        var messagesQuery = _db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId);
        if (conv.AgentContextResetAt is DateTimeOffset resetAt)
        {
            messagesQuery = messagesQuery.Where(m => m.SentAt > resetAt);
        }
        var messages = await messagesQuery
            .OrderByDescending(m => m.SentAt)
            .Take(MaxTurns)
            .ToListAsync(cancellationToken);
        messages.Reverse();
        if (messages.Count == 0) { return; }

        // SentAt del ULTIMO entrante en ESTA foto: es hasta donde vamos a responder. Al final se persiste como
        // cursor (LastAnsweredInboundAt). Un entrante llegado DESPUES de la foto queda con SentAt mayor y una
        // corrida de respaldo lo vera "sin responder".
        var snapshotInboundAt = messages
            .Where(m => m.Direction == MessageDirection.Inbound)
            .Select(m => (DateTimeOffset?)m.SentAt)
            .Max();

        // ASESOR HUMANO: si el ULTIMO mensaje es una saliente de una PERSONA (tiene SentByTenantUserId; la saliente
        // del agente va con actor Guid.Empty -> SentByTenantUserId null), el agente se calla: el humano atiende.
        if (messages[^1].Direction == MessageDirection.Outbound && messages[^1].SentByTenantUserId is not null) { return; }

        // CURSOR ANTI-RAFAGA (reemplaza el viejo guard "ultimo = saliente -> return"): solo corremos si hay algun
        // entrante SIN responder (SentAt posterior al cursor). Asi, un mensaje llegado durante la corrida anterior
        // (que quedo despues de la saliente del agente por latencia del LLM) SI se procesa en la corrida de respaldo.
        var answeredCursor = conv.LastAnsweredInboundAt ?? DateTimeOffset.MinValue;
        var hasUnansweredInbound = messages.Any(m => m.Direction == MessageDirection.Inbound && m.SentAt > answeredCursor);
        if (!hasUnansweredInbound) { return; }

        // Reacciones automaticas (emoji), ANTES de llamar al LLM: cero tokens. Reacciona a ~N de cada
        // M mensajes del cliente con un emoji al azar. Un mensaje que ya tiene reaccion no recibe otra.
        if (agent.ReactionsEnabled)
        {
            await MaybeReactAsync(conv.TenantId, conversationId, lineId, conv.ContactPhone, conv.RemoteJid,
                agent.ReactionRatioN, agent.ReactionRatioM, agent.ReactionEmojis, agent.Id, cancellationToken);
        }

        var turns = messages.Select(m => new AiChatTurn(
            m.Direction == MessageDirection.Inbound ? "user" : "model",
            TurnText(m)))
            .ToList();

        // Adjuntos ENTRANTES no respondidos -> AL MODELO (Parte B, ADR-0104 + Fix 1 multi-archivo). Hasta hoy
        // solo se procesaba el ULTIMO mensaje: si el cliente mandaba VARIOS archivos en una rafaga (que el
        // despachador agrupa en UNA corrida), solo el ultimo llegaba como vision/documento/audio y los demas
        // quedaban como texto "(imagen)" sin analizar. Ahora se recolecta TODA la media de los mensajes
        // entrantes posteriores al ultimo saliente, en listas. Segun el tipo:
        //  - Imagen  -> lista de imagenes (el modelo las VE; se extraen sus campos por vision).
        //  - Documento con mime de imagen (jpeg/png/webp) -> se trata como IMAGEN (Fix 2): una factura
        //    adjuntada como archivo jpeg se lee igual que una foto de factura.
        //  - PDF/otro binario -> lista de documentos (Gemini los LEE por su ruta nativa generateContent).
        //  - Excel/CSV -> se EXTRAE a texto tabular y se anexa a SU turno (Gemini no acepta xlsx nativo).
        //  - Audio -> lista de notas de voz (se transcriben a texto en la capa de inferencia).
        var images = new List<AiInlineImage>();
        var documents = new List<AiInlineDocument>();
        var audios = new List<AiInlineAudio>();

        // Mensajes entrantes NO respondidos = los posteriores al ultimo saliente (toda la rafaga del cliente).
        var lastOutIdx = -1;
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            if (messages[i].Direction == MessageDirection.Outbound) { lastOutIdx = i; break; }
        }

        for (var i = lastOutIdx + 1; i < messages.Count; i++)
        {
            if (images.Count + documents.Count + audios.Count >= MaxInboundAttachments) { break; }
            var m = messages[i];
            if (m.MediaType == MessageMediaType.None || string.IsNullOrWhiteSpace(m.MediaUrl)) { continue; }

            if (m.MediaType == MessageMediaType.Image)
            {
                var b64 = await _assets.ReadBase64Async(m.MediaUrl, cancellationToken);
                if (!string.IsNullOrWhiteSpace(b64))
                {
                    images.Add(new AiInlineImage(b64, string.IsNullOrWhiteSpace(m.MediaMimeType) ? "image/jpeg" : m.MediaMimeType!));
                }
            }
            else if (m.MediaType == MessageMediaType.Document)
            {
                if (SpreadsheetText.IsSpreadsheet(m.MediaMimeType, m.MediaFileName))
                {
                    var b64 = await _assets.ReadBase64Async(m.MediaUrl, cancellationToken);
                    var extracted = SpreadsheetText.FromBase64(b64, m.MediaFileName);
                    if (!string.IsNullOrWhiteSpace(extracted))
                    {
                        var nombre = string.IsNullOrWhiteSpace(m.MediaFileName) ? "adjunto" : m.MediaFileName!.Trim();
                        turns[i] = turns[i] with { Text = turns[i].Text + $"\n\n[Contenido del archivo {nombre}]:\n{extracted}" };
                    }
                }
                else if (IsImageMime(m.MediaMimeType))
                {
                    // Fix 2: documento adjuntado como imagen (jpeg/png/webp) -> se lee como IMAGEN.
                    var b64 = await _assets.ReadBase64Async(m.MediaUrl, cancellationToken);
                    if (!string.IsNullOrWhiteSpace(b64))
                    {
                        images.Add(new AiInlineImage(b64, m.MediaMimeType!.Split(';')[0].Trim()));
                    }
                }
                else
                {
                    var b64 = await _assets.ReadBase64Async(m.MediaUrl, cancellationToken);
                    if (!string.IsNullOrWhiteSpace(b64))
                    {
                        documents.Add(new AiInlineDocument(b64,
                            string.IsNullOrWhiteSpace(m.MediaMimeType) ? "application/pdf" : m.MediaMimeType!,
                            string.IsNullOrWhiteSpace(m.MediaFileName) ? null : m.MediaFileName!.Trim()));
                    }
                }
            }
            else if (m.MediaType == MessageMediaType.Audio)
            {
                // Nota de voz -> se transcribe a texto para que el agente la ENTIENDA. El audio ya quedo guardado
                // en la conversacion/tarea por la ingesta. Se pasa CRUDO (p.ej. ogg/opus de WhatsApp): la capa de
                // inferencia limpia el mime y TRANSCODIFICA a wav si hace falta; si no se puede, cae a su fallback.
                var b64 = await _assets.ReadBase64Async(m.MediaUrl, cancellationToken);
                if (!string.IsNullOrWhiteSpace(b64))
                {
                    audios.Add(new AiInlineAudio(b64, string.IsNullOrWhiteSpace(m.MediaMimeType) ? "audio/ogg" : m.MediaMimeType!));
                }
            }
        }

        // Actor del sistema (el agente actua de forma autonoma); la auditoria queda sin usuario humano.
        var actor = Guid.Empty;

        var result = await _inference.RespondAsync(agent.Id, conversationId, turns, binding.AutoConfirm, actor,
            images.Count > 0 ? images : null,
            documents.Count > 0 ? documents : null,
            audios.Count > 0 ? audios : null,
            cancellationToken);

        // Bitacora: mensaje recibido + prompts/herramientas + respuesta.
        await LogAsync(conv.TenantId, conversationId, agent.Id, AiAgentRunLogKind.Inbound,
            "Mensaje recibido", messages[^1].Body, null, cancellationToken);

        if (result.DebugPrompts is not null)
        {
            foreach (var d in result.DebugPrompts)
            {
                var kind = d.Title.StartsWith("Herramienta", StringComparison.OrdinalIgnoreCase)
                    || d.Title.StartsWith("IA solicito", StringComparison.OrdinalIgnoreCase)
                    ? AiAgentRunLogKind.Tool : AiAgentRunLogKind.Prompt;
                await LogAsync(conv.TenantId, conversationId, agent.Id, kind, d.Title, d.Content, d.Response, cancellationToken);
            }
        }

        if (!result.Ok)
        {
            await LogAsync(conv.TenantId, conversationId, agent.Id, AiAgentRunLogKind.Error,
                "El agente no respondio", result.Error, null, cancellationToken);
            return;
        }

        // Enviar la respuesta por la linea (persiste el saliente y lo difunde).
        // Si el envio a WhatsApp falla, lo registramos en la bitacora (antes fallaba en SILENCIO:
        // el agente respondia pero el mensaje no llegaba al WhatsApp y no quedaba rastro del motivo).
        var textFailed = false;
        if (!string.IsNullOrWhiteSpace(result.Text))
        {
            var sent = await _chat.SendViaLineAsync(conversationId, lineId, result.Text!, actor, cancellationToken);
            if (!sent.Ok)
            {
                textFailed = true;
                await LogAsync(conv.TenantId, conversationId, agent.Id, AiAgentRunLogKind.Error,
                    "No se pudo enviar la respuesta al WhatsApp", sent.Error, null, cancellationToken);
            }
        }

        if (result.Attachments is { Count: > 0 })
        {
            // Los adjuntos que no se pudieron entregar se registran en la bitacora (antes fallaban en silencio).
            var failures = new List<string>();
            for (var i = 0; i < result.Attachments.Count; i++)
            {
                // Pausa breve entre adjuntos consecutivos para preservar el orden de llegada en WhatsApp.
                if (i > 0) { await Task.Delay(InterAttachmentDelayMs, cancellationToken); }
                var err = await SendAttachmentAsync(conversationId, lineId, result.Attachments[i], actor, cancellationToken);
                if (err is not null) { failures.Add(err); }
            }
            if (failures.Count > 0)
            {
                await LogAsync(conv.TenantId, conversationId, agent.Id, AiAgentRunLogKind.Error,
                    "No se pudieron enviar algunos adjuntos", string.Join("\n", failures), null, cancellationToken);
            }
        }

        // Solo marcamos "Respuesta enviada" si el texto SI salio (si fallo, ya quedo el Error arriba y
        // seria enganoso decir "enviada"). Sin texto (solo adjuntos) tambien se registra.
        if (!textFailed)
        {
            await LogAsync(conv.TenantId, conversationId, agent.Id, AiAgentRunLogKind.Reply,
                "Respuesta enviada", result.Text, AttachmentSummary(result.Attachments), cancellationToken);

            // Avanza el cursor anti-rafaga: quedamos "al dia" hasta el ultimo entrante de la foto. Un mensaje que
            // haya llegado despues (durante esta corrida) queda > cursor y lo toma la corrida de respaldo.
            if (snapshotInboundAt is DateTimeOffset answeredAt)
            {
                await _db.Conversations.Where(c => c.Id == conversationId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastAnsweredInboundAt, answeredAt), cancellationToken);
            }
        }
    }

    // Confirma la BAJA si el ultimo entrante la pide, aun no se ha respondido y el numero quedo en la lista negra por esa
    // razon. El cursor avanza ANTES de enviar: un fallo del proveedor deja la confirmacion sin salir (con rastro en la
    // bitacora del agente, si lo hay), pero nunca la repite.
    private async Task ConfirmOptOutAsync(Conversation conv, Guid lineId, Guid? agentId, CancellationToken cancellationToken)
    {
        var last = await _db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conv.Id && m.Direction == MessageDirection.Inbound)
            .OrderByDescending(m => m.SentAt)
            .Select(m => new { m.Body, m.SentAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (last is null || last.SentAt <= (conv.LastAnsweredInboundAt ?? DateTimeOffset.MinValue)
            || !AgentOptOut.IsOptOut(last.Body)) { return; }

        var optedOut = await _db.TenantBlockedNumbers.AsNoTracking()
            .Where(b => b.Note == AgentOptOut.BlockNote)
            .Select(b => b.Phone)
            .ToListAsync(cancellationToken);
        if (!AgentControlCommands.IsBlocked(conv.ContactPhone, optedOut)) { return; }

        await _db.Conversations.Where(c => c.Id == conv.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastAnsweredInboundAt, last.SentAt), cancellationToken);

        var sent = await _chat.SendViaLineAsync(conv.Id, lineId, AgentOptOut.ConfirmationText, Guid.Empty, cancellationToken);
        if (agentId is not Guid loggedAgent) { return; }
        await LogAsync(conv.TenantId, conv.Id, loggedAgent,
            sent.Ok ? AiAgentRunLogKind.Reply : AiAgentRunLogKind.Error,
            sent.Ok ? "Baja confirmada al cliente" : "No se pudo confirmar la baja al cliente",
            sent.Ok ? AgentOptOut.ConfirmationText : sent.Error, null, cancellationToken);
    }

    // Reaccion automatica (emoji) al ultimo mensaje entrante del cliente, sin pasar por el LLM.
    // Aplica la frecuencia N/M como probabilidad; elige el emoji al azar del stack configurado.
    private async Task MaybeReactAsync(Guid tenantId, Guid conversationId, Guid lineId, string phone, string? remoteJid,
        int ratioN, int ratioM, string? emojiCsv, Guid agentId, CancellationToken ct)
    {
        var emojis = (emojiCsv ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        if (emojis.Count == 0) { return; } // sin emojis configurados: nada que hacer.
        if (ratioM <= 0 || ratioN <= 0) { return; } // frecuencia invalida o cero: no reacciona.

        // Dado de N de cada M: si el numerador es menor que el denominador, tiramos el dado.
        if (ratioN < ratioM)
        {
            var roll = Random.Shared.Next(ratioM);
            if (roll >= ratioN) { return; } // le toco NO reaccionar esta vez.
        }

        // Ultimo mensaje entrante con id de WhatsApp y sin reaccion previa (rastreado para poder marcarlo).
        var lastInbound = await _db.Messages
            .Where(m => m.ConversationId == conversationId
                && m.Direction == MessageDirection.Inbound
                && m.ExternalId != null
                && m.Reaction == null)
            .OrderByDescending(m => m.SentAt)
            .FirstOrDefaultAsync(ct);
        if (lastInbound is null || string.IsNullOrWhiteSpace(lastInbound.ExternalId)) { return; }

        var emoji = emojis[Random.Shared.Next(emojis.Count)];
        var result = await _connector.SendReactionAsync(lineId, phone, lastInbound.ExternalId!, emoji, remoteJid, ct);
        if (result.Ok)
        {
            lastInbound.Reaction = emoji;
            await _db.SaveChangesAsync(ct);
            await LogAsync(tenantId, conversationId, agentId, AiAgentRunLogKind.Tool,
                $"Reaccion automatica {emoji}", "Sin consumo de IA (reaccion directa).", null, ct);
        }
        else
        {
            await LogAsync(tenantId, conversationId, agentId, AiAgentRunLogKind.Error,
                "No se pudo enviar la reaccion", result.Error, null, ct);
        }
    }

    // Devuelve null si el adjunto se envio bien, o un mensaje de error para la bitacora si fallo.
    private async Task<string?> SendAttachmentAsync(Guid conversationId, Guid lineId, AiChatAttachment a, Guid actor, CancellationToken ct)
    {
        switch (a.ResourceType)
        {
            case AgentResourceType.Text:
                if (!string.IsNullOrWhiteSpace(a.Detail)) { await _chat.SendViaLineAsync(conversationId, lineId, a.Detail!, actor, ct); }
                return null;
            case AgentResourceType.Location:
                var parts = (a.Detail ?? "").Split(',');
                if (parts.Length == 2
                    && double.TryParse(parts[0], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lat)
                    && double.TryParse(parts[1], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lng))
                {
                    await _chat.SendLocationViaLineAsync(conversationId, lineId, lat, lng, a.Name, actor, ct);
                    return null;
                }
                return $"El recurso de ubicacion \"{a.Name}\" no tiene coordenadas validas (esperado \"lat,lng\").";
            default:
                var b64 = await _assets.ReadBase64Async(a.FileUrl, ct);
                if (string.IsNullOrEmpty(b64))
                {
                    return $"El recurso \"{a.Name}\" no se pudo leer (archivo ausente o ilegible: {a.FileUrl ?? "sin ruta"}).";
                }
                var mt = a.ResourceType switch
                {
                    AgentResourceType.Image => MessageMediaType.Image,
                    AgentResourceType.Video => MessageMediaType.Video,
                    AgentResourceType.Audio => MessageMediaType.Audio,
                    _ => MessageMediaType.Document
                };
                var send = await _chat.SendMediaViaLineAsync(conversationId, lineId, mt, b64!, a.FileUrl ?? "", null, a.FileName, a.Detail, actor, ct);
                if (send.Ok) { return null; }
                // Pista comun: WhatsApp no admite SVG/GIF como imagen; solo JPEG o PNG.
                var hint = mt == MessageMediaType.Image && IsUnsupportedImage(a.FileUrl)
                    ? " WhatsApp no admite imagenes SVG/GIF; usa JPEG o PNG."
                    : string.Empty;
                return $"Evolution rechazo el recurso \"{a.Name}\" ({mt}). Detalle: {send.Error}.{hint}";
        }
    }

    // Formatos que WhatsApp no muestra como imagen (Baileys falla al procesarlos).
    private static bool IsUnsupportedImage(string? fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl)) { return false; }
        var ext = System.IO.Path.GetExtension(fileUrl).ToLowerInvariant();
        return ext is ".svg" or ".gif" or ".webp" or ".bmp" or ".tiff" or ".tif";
    }

    /// <summary>
    /// Texto del turno que ve el modelo. Para un ADJUNTO entrante con nombre ORIGINAL conocido (documentos:
    /// MediaFileName), lo anexa como "[archivo adjunto: &lt;nombre&gt;]" para que el agente pueda registrarlo
    /// (p.ej. la columna 'archivo' del contenedor). Sin nombre original (ej. imagenes), NO inventa uno: deja
    /// el texto tal cual (el modelo ya ve "(adjunto)" o el caption) y el agente usa el que mencione el cliente.
    /// </summary>
    private static string TurnText(Message m)
    {
        var baseText = string.IsNullOrWhiteSpace(m.Body)
            ? (m.MediaType == MessageMediaType.None ? "(mensaje vacio)" : "(adjunto)")
            : m.Body;
        if (m.MediaType == MessageMediaType.None || string.IsNullOrWhiteSpace(m.MediaFileName)) { return baseText; }
        return $"{baseText} [archivo adjunto: {m.MediaFileName!.Trim()}]";
    }

    // Fix 2: un Documento con mime de imagen (jpeg/png/webp/gif) se trata como imagen para la lectura/extraccion.
    private static bool IsImageMime(string? mime)
    {
        if (string.IsNullOrWhiteSpace(mime)) { return false; }
        var baseMime = mime.Split(';')[0].Trim();
        return baseMime.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
    }

    private async Task LogAsync(Guid tenantId, Guid conversationId, Guid agentId, AiAgentRunLogKind kind, string title, string? content, string? response, CancellationToken ct)
    {
        _db.AiAgentRunLogs.Add(new AiAgentRunLog
        {
            TenantId = tenantId,
            ConversationId = conversationId,
            AgentId = agentId,
            OccurredAt = DateTimeOffset.UtcNow,
            Kind = kind,
            Title = SurrogateText.SafeTruncate(title, 300)!,
            Content = content,
            Response = response
        });
        await _db.SaveChangesAsync(ct);
    }

    private static string? AttachmentSummary(IReadOnlyList<AiChatAttachment>? attachments)
        => attachments is { Count: > 0 } ? "Recursos: " + string.Join(", ", attachments.Select(a => $"{a.Name} ({a.ResourceType})")) : null;
}
