using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>Estado de entrega de un saliente, neutro de proveedor (YCloud / Gupshup).</summary>
/// <param name="Status">Estado en minuscula ("sent"/"delivered"/"read"/"failed"...).</param>
/// <param name="MatchIds">Ids con los que se busca el saliente en Message.ExternalId (wamid y/o id del proveedor).</param>
/// <param name="RecipientPhone">Destinatario (para la nota visible del fallo en su conversacion).</param>
/// <param name="ErrorRaw">Subarbol de error crudo (solo para el log del fallo).</param>
public sealed record WaDeliveryEvent(
    string Status, bool IsFailure, string? ErrorCode, string? ErrorMessage,
    IReadOnlyList<string> MatchIds, string? RecipientPhone, string? ErrorRaw);

/// <summary>Media entrante ya guardada como adjunto local.</summary>
public sealed record WaInboundMedia(string MessageType, MessageMediaType MediaType, string Url, string Mime);

/// <summary>
/// Pasos COMUNES de los webhooks de BSP (YCloud y Gupshup, ADR-0215): aplicar estados de entrega a los salientes
/// (con nota visible del fallo) y descargar la media entrante a /uploads/chat. Extraido del webhook de YCloud sin
/// cambiar su comportamiento, para que Gupshup no lo duplique.
/// </summary>
public static class WhatsAppWebhookShared
{
    /// <summary>Rango de avance del estado: no se retrocede (read &gt; delivered &gt; sent).</summary>
    public static int StatusRank(string? st) => (st ?? "").ToLowerInvariant() switch
    {
        "sent" => 1,
        "delivered" => 2,
        "read" => 3,
        _ => 0
    };

    /// <summary>Motivo VISIBLE del fallo: "codigo X - texto", "codigo X", el texto, o "sin detalle de Meta".</summary>
    public static string FailureReason(string? code, string? message) =>
        !string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(message) ? $"codigo {code} - {message}"
        : !string.IsNullOrWhiteSpace(code) ? $"codigo {code}"
        : !string.IsNullOrWhiteSpace(message) ? message!
        : "sin detalle de Meta";

    /// <summary>
    /// Aplica los estados al saliente correlacionado (por cualquiera de sus ids) y, en fallos, deja una nota visible
    /// en la conversacion del destinatario (una sola vez por mensaje). <paramref name="resolveLine"/> da la linea del
    /// evento (solo se usa en fallos, para ubicar la conversacion). Guarda si hubo cambios. Devuelve los conteos.
    /// </summary>
    public static async Task<(int Updated, int Recorded)> ApplyDeliveryAsync(
        IApplicationDbContext db, ILogger log, string providerLabel, IEnumerable<WaDeliveryEvent> events,
        Func<WaDeliveryEvent, Task<WhatsAppLine?>> resolveLine, CancellationToken ct)
    {
        var updated = 0; var recorded = 0;
        foreach (var s in events)
        {
            if (string.IsNullOrWhiteSpace(s.Status)) { continue; }
            var uiStatus = s.IsFailure ? "failed" : s.Status.Trim().ToLowerInvariant();
            var reason = FailureReason(s.ErrorCode, s.ErrorMessage);

            // 1) Actualizar el saliente (no se retrocede el estado; failed siempre marca). Sin saliente correlacionado
            //    (notificaciones de flujo que no persisten Message) la NOTA de abajo es el registro del fallo.
            var alreadyFailed = false;
            var correlated = false;
            if (s.MatchIds.Count > 0)
            {
                var ids = s.MatchIds.ToList();
                var msg = await db.Messages.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => ids.Contains(x.ExternalId!) && x.Direction == MessageDirection.Outbound, ct);
                if (msg is not null)
                {
                    correlated = true;
                    alreadyFailed = msg.DeliveryStatus == "failed";
                    if (uiStatus == "failed")
                    {
                        msg.DeliveryStatus = "failed";
                        msg.DeliveryError = reason;
                    }
                    else if (StatusRank(uiStatus) > StatusRank(msg.DeliveryStatus))
                    {
                        msg.DeliveryStatus = uiStatus;
                    }
                    updated++;
                }
            }

            // 2) Fallo: log del evento crudo + nota visible en la conversacion (una sola vez por mensaje).
            if (!s.IsFailure) { continue; }
            log.LogWarning(
                "Webhook {Provider} FALLO de entrega. id={Id} to={To} estado={Status} codigo={Code} motivo={Msg} errorRaw={Raw}",
                providerLabel, s.MatchIds.FirstOrDefault(), s.RecipientPhone, s.Status, s.ErrorCode, s.ErrorMessage ?? "(sin detalle)",
                s.ErrorRaw ?? "(sin payload de error)");
            if (alreadyFailed) { continue; }

            var digits = new string((s.RecipientPhone ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length == 0) { continue; }
            var stLine = await resolveLine(s);
            if (stLine is null) { continue; }

            var conv = await db.Conversations.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.WhatsAppLineId == stLine.Id && c.ContactPhone == digits, ct);
            var nowU = DateTimeOffset.UtcNow;
            if (conv is null)
            {
                conv = new Conversation
                {
                    TenantId = stLine.TenantId,
                    ContactPhone = digits,
                    WhatsAppLineId = stLine.Id,
                    LastMessageAt = nowU
                };
                db.Conversations.Add(conv);
            }
            else { conv.LastMessageAt = nowU; }

            db.Messages.Add(new Message
            {
                TenantId = stLine.TenantId,
                ConversationId = conv.Id,
                Direction = MessageDirection.Outbound,
                Body = $"\u26A0 El WhatsApp al cliente NO se entrego (estado {providerLabel}: {s.Status}). Motivo: {reason}.",
                MessageType = "text",
                DeliveryStatus = correlated ? null : "failed",
                DeliveryError = correlated ? null : reason,
                SentByName = "Sistema (WhatsApp)",
                SentAt = nowU
            });
            recorded++;
        }
        if (updated > 0 || recorded > 0) { await db.SaveChangesAsync(ct); }
        return (updated, recorded);
    }

    /// <summary>Media entrante -> tipo de contenido del dominio.</summary>
    public static MessageMediaType MapMediaKind(string? kind) => kind switch
    {
        "image" => MessageMediaType.Image,
        "video" => MessageMediaType.Video,
        "audio" => MessageMediaType.Audio,
        "document" => MessageMediaType.Document,
        _ => MessageMediaType.None
    };

    /// <summary>Extension del archivo local segun el mime (para servirlo con el tipo correcto).</summary>
    public static string ExtForMime(string mime) => mime switch
    {
        _ when mime.Contains("png") => ".png",
        _ when mime.Contains("webp") => ".webp",
        _ when mime.Contains("jpeg") || mime.Contains("jpg") => ".jpg",
        _ when mime.Contains("gif") => ".gif",
        _ when mime.Contains("pdf") => ".pdf",
        _ when mime.Contains("mp4") => ".mp4",
        _ when mime.Contains("ogg") => ".ogg",
        _ when mime.Contains("mpeg") || mime.Contains("mp3") => ".mp3",
        _ when mime.Contains("wav") => ".wav",
        _ => ".bin"
    };

    /// <summary>Descarga la media entrante (URL publica del proveedor) a wwwroot/uploads/chat/{prefix}-*.ext. Null si
    /// falla (el caller ingiere como texto con el caption) y deja el motivo en el log.</summary>
    public static async Task<WaInboundMedia?> DownloadMediaAsync(
        IHttpClientFactory httpClientFactory, IWebHostEnvironment env, ILogger log, string providerLabel, string filePrefix,
        string link, string? mime, string? kind, CancellationToken ct)
    {
        try
        {
            var http = httpClientFactory.CreateClient();
            var bytes = await http.GetByteArrayAsync(link, ct);
            var effMime = string.IsNullOrWhiteSpace(mime) ? "application/octet-stream" : mime!;
            var dir = Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "chat");
            Directory.CreateDirectory(dir);
            var fname = $"{filePrefix}-{Guid.NewGuid():N}{ExtForMime(effMime)}";
            await File.WriteAllBytesAsync(Path.Combine(dir, fname), bytes, ct);
            return new WaInboundMedia(kind ?? "text", MapMediaKind(kind), $"/uploads/chat/{fname}", effMime);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Webhook {Provider}: no se pudo descargar la media entrante ({Kind}) de {Link}; se ingiere como texto.",
                providerLabel, kind, link);
            return null;
        }
    }
}
