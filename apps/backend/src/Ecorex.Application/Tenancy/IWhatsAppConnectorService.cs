namespace Ecorex.Application.Tenancy;

/// <summary>
/// Conecta las lineas WhatsApp del tenant activo con el servidor Evolution (maestro de la
/// plataforma o propio de la agencia): crea instancias, entrega el QR, refresca el estado y
/// desconecta. Resuelve el servidor efectivo segun la eleccion de la agencia.
/// </summary>
public interface IWhatsAppConnectorService
{
    /// <summary>
    /// MCP de WhatsApp (ADR-0164): llamada GENERICA a Evolution sobre la instancia de la LINEA. pathTemplate usa
    /// "{instance}" (se sustituye por el nombre real de la instancia, escapado). Solo lineas Evolution del tenant
    /// ACTUAL (filtro global: una linea de otro tenant no existe). requireConnected exige la linea Conectada.
    /// Implementacion por defecto = no soportado (los dobles de prueba no necesitan implementarla).
    /// </summary>
    Task<Admin.EvolutionRawResult> EvolutionCallAsync(Guid lineId, string method, string pathTemplate, object? body,
        bool requireConnected = true, CancellationToken cancellationToken = default)
        => Task.FromResult(new Admin.EvolutionRawResult(false, 0, string.Empty, null, "Llamada a Evolution no soportada por este conector."));

    Task<EvolutionServerSettingDto> GetServerAsync(CancellationToken cancellationToken = default);

    /// <summary>Define si la agencia usa el servidor maestro o uno propio (URL + API key). Null si no hay tenant.</summary>
    Task<EvolutionServerSettingDto?> SetServerAsync(SetEvolutionServerRequest request, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Crea/recupera la instancia de la linea en Evolution y devuelve el QR para escanear.</summary>
    Task<LineConnectResult> ConnectLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ADR-0276: guarda el numero de las lineas de Evolution CONECTADAS que no lo tienen, leyendolo del ownerJid de la
    /// instancia (sin volver a escanear el QR). Nunca pisa un numero ya guardado. Devuelve cuantas se completaron.
    /// Implementacion por defecto = no hace nada (los dobles de prueba no necesitan implementarla).
    /// </summary>
    Task<int> CompletarNumerosEvolutionAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

    /// <summary>
    /// Marca como desconectadas las lineas de Evolution que figuran conectadas pero cuya instancia ya no existe en el
    /// servidor. No toca ninguna otra: ni por una falla de red ni por un corte pasajero. Devuelve cuantas marco.
    /// </summary>
    Task<int> MarcarLineasInexistentesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

    /// <summary>Consulta el estado real en Evolution y actualiza el estado de la linea. Null si la linea no existe.</summary>
    Task<WhatsAppLineDto?> RefreshAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Cierra sesion y elimina la instancia; deja la linea como desconectada.</summary>
    Task<bool> DisconnectAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Elimina la linea por completo: borra la instancia en Evolution y quita la fila del tenant.</summary>
    Task<bool> DeleteLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>(Re)aplica el webhook configurado a todas las lineas conectadas. Devuelve cuantas se actualizaron.</summary>
    Task<int> ApplyWebhookToConnectedLinesAsync(Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// (Re)aplica el webhook vigente (eventos actuales) a UNA linea Evolution. Idempotente; false si no aplica
    /// (no es Evolution, no hay webhook o servidor configurado, o Evolution rechazo). Lo usa el estudio de
    /// contenido antes de publicar un estado para que la linea reporte sus vistas (ADR-0219).
    /// </summary>
    Task<bool> EnsureEvolutionWebhookAsync(Guid lineId, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <summary>
    /// Envia un mensaje de prueba desde la linea a un numero (con codigo de pais). Si se pasa remoteJid
    /// (jid completo del contacto, con @s.whatsapp.net o @lid), se usa como destino; si no, se reconstruye
    /// desde los digitos. Imprescindible para contactos por LID, cuyo numero no es un telefono real.
    /// </summary>
    Task<LineSendResult> SendTestAsync(Guid lineId, string phone, string text, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default);

    /// <summary>ADR-0092: envia una PLANTILLA aprobada (HSM) desde la linea a un numero, para el primer
    /// contacto en frio (ventana de 24h cerrada). Solo YCloud (Emulator = exito sintetico; Cloud/Evolution no
    /// soportados en este corte). <paramref name="bodyParams"/> = variables del cuerpo en orden.
    /// <paramref name="headerMediaType"/> ("image"/"document"/"video") + <paramref name="headerMediaUrl"/> (URL publica)
    /// para plantillas con header de media; ambos null para header de texto o sin header.</summary>
    Task<LineSendResult> SendTemplateAsync(Guid lineId, string phone, string templateName, string language, IReadOnlyList<string> bodyParams, Guid actorUserId, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default);

    /// <summary>Envia un adjunto (imagen/video/audio/documento) en base64 desde la linea al numero. Ver remoteJid en SendTestAsync.</summary>
    Task<LineSendResult> SendMediaAsync(Guid lineId, string phone, Domain.Enums.MessageMediaType mediaType, string base64, string? mimeType, string? fileName, string? caption, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default);

    /// <summary>Envia una ubicacion desde la linea al numero. Ver remoteJid en SendTestAsync.</summary>
    Task<LineSendResult> SendLocationAsync(Guid lineId, string phone, double latitude, double longitude, string? name, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default);

    /// <summary>Elimina un mensaje PARA TODOS en WhatsApp (solo lineas Evolution). messageId = id de WhatsApp del mensaje. Ver remoteJid en SendTestAsync.</summary>
    Task<LineSendResult> DeleteMessageForEveryoneAsync(Guid lineId, string phone, string messageId, string? remoteJid = null, CancellationToken cancellationToken = default);

    /// <summary>Envia una reaccion (emoji) al mensaje entrante identificado por externalId (lineas Evolution y YCloud). Lo usa el dispatcher del agente. Ver remoteJid en SendTestAsync.</summary>
    Task<LineSendResult> SendReactionAsync(Guid lineId, string phone, string externalMessageId, string emoji, string? remoteJid = null, CancellationToken cancellationToken = default);

    /// <summary>Descarga la media ENTRANTE de un mensaje (imagen) a base64. Solo lineas Evolution. Lo usa el webhook.</summary>
    Task<Ecorex.Application.Admin.EvolutionMediaResult> FetchInboundMediaAsync(Guid lineId, string messageKeyId, CancellationToken cancellationToken = default);

    /// <summary>ADR-0139: CONSULTA (solo lectura) el estado de un saliente por su id de proveedor (<paramref name="externalId"/>:
    /// el wamid de Meta o el id de YCloud guardado al enviar), para recuperar el MOTIVO REAL de Meta cuando el webhook
    /// de estado llego "failed" sin detalle. Solo lineas YCloud; no reenvia nada. Resultado con estado + codigo/texto
    /// de error de Meta, o Error no nulo si no se pudo consultar (linea no YCloud, sin API key, HTTP, etc.).</summary>
    Task<WhatsAppDeliveryProbeResult> ProbeDeliveryStatusAsync(Guid lineId, string externalId, CancellationToken cancellationToken = default);
}

/// <summary>Resultado de consultar el estado de un saliente (ADR-0139). <paramref name="Ok"/>=la consulta se pudo hacer;
/// <paramref name="Status"/> el estado del proveedor; <paramref name="ErrorCode"/>/<paramref name="ErrorMessage"/> el
/// motivo de Meta si fallo; <paramref name="Error"/> no nulo = fallo la consulta (no el mensaje).</summary>
public sealed record WhatsAppDeliveryProbeResult(bool Ok, string? Status, string? ErrorCode, string? ErrorMessage, string? Error);
