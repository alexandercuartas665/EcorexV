using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

public sealed record ConversationDto(
    Guid Id,
    string ContactPhone,
    string? ContactName,
    Guid? LeadId,
    DateTimeOffset? LastMessageAt,
    Guid? WhatsAppLineId = null,
    // ADR-0276: titulo del anuncio de Meta por el que llego el cliente (null si no llego por anuncio).
    string? OrigenAnuncio = null);

public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    MessageDirection Direction,
    string Body,
    string MessageType,
    DateTimeOffset SentAt,
    MessageMediaType MediaType = MessageMediaType.None,
    string? MediaUrl = null,
    string? MediaMimeType = null,
    string? SentByName = null,
    string? Reaction = null,
    // Estado de entrega del saliente (sent/delivered/read/failed) y el motivo si fallo. Para mostrar en la bandeja
    // si el mensaje llego o no (lo avanza el webhook de estado de YCloud por wamid). Null en entrantes.
    string? DeliveryStatus = null,
    string? DeliveryError = null);

/// <summary>Payload normalizado del webhook entrante (lo produce el Evolution Connector).</summary>
/// <param name="WhatsAppLineId">Linea que recibio el mensaje (se deduce del nombre de instancia). Necesaria para
/// separar conversaciones por (linea, contacto) y para que el agente de IA responda por la linea correcta.</param>
public sealed record IngestMessageRequest(
    string ContactPhone,
    string? ContactName,
    string ExternalMessageId,
    string Body,
    string? MessageType = null,
    DateTimeOffset? SentAt = null,
    Guid? WhatsAppLineId = null,
    MessageMediaType MediaType = MessageMediaType.None,
    string? MediaUrl = null,
    string? MediaMimeType = null,
    string? RemoteJid = null,
    // Nombre ORIGINAL del archivo entrante (ej. "Productos.xlsx"), cuando el canal lo entrega (documentos).
    string? MediaFileName = null,
    // ADR-0276: el cliente escribio desde un anuncio "Clic a WhatsApp" (id del anuncio de Meta y su titulo).
    string? AdSourceId = null,
    string? AdTitle = null);

public sealed record SendMessageRequest(string Body);

/// <summary>Resultado de enviar un mensaje por una linea WhatsApp (Evolution real).</summary>
public sealed record ChatSendResult(bool Ok, MessageDto? Message, string? Error);

/// <summary>Resultado de vaciar el historial: cuantas conversaciones y mensajes se borraron.</summary>
public sealed record ChatClearResult(int Conversations, int Messages);

/// <summary>Estado "sin responder" de una conversacion: mensajes entrantes tras la ultima respuesta y desde cuando espera.</summary>
public sealed record LeadChatStateDto(int UnansweredCount, DateTimeOffset WaitingSince);

/// <summary>
/// ADR-0125 v2: un soporte (adjunto del cliente) que NO encontro tarea destino (SupportStatus=Pending). Alimenta la
/// BANDEJA de soportes sin tarea para que un humano lo archive en la tarea correcta o lo descarte.
/// </summary>
public sealed record ClientSupportItemDto(
    Guid MessageId,
    Guid ConversationId,
    string? ContactPhone,
    string? ContactName,
    string? FileName,
    string? MediaUrl,
    string? MediaMimeType,
    DateTimeOffset ReceivedAt);

/// <summary>Resultado de rutear/descartar un soporte de la bandeja.</summary>
public sealed record ClientSupportResult(bool Ok, string? Error);
