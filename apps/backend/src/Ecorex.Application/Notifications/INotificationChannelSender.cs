namespace Ecorex.Application.Notifications;

/// <summary>
/// Resultado de un envio de WhatsApp por plantilla: si se logro (<see cref="Ok"/>) y, si no, el MOTIVO que
/// devolvio el proveedor (Meta/YCloud) para poder registrarlo. Antes el envio solo devolvia un bool y la
/// razon de rechazo se descartaba, asi que un "no llego" quedaba invisible. Convierte implicitamente a bool
/// para no romper a los llamadores que solo miran el exito (<c>if (!ok)</c>).
/// </summary>
public readonly record struct WhatsAppSendOutcome(bool Ok, string? Error, string? MessageId = null)
{
    public static implicit operator bool(WhatsAppSendOutcome outcome) => outcome.Ok;
}

/// <summary>Canal de una notificacion saliente. Compartido por el Cierre del agente (ADR-0099) y las
/// reglas de notificacion por nodo de flujo (ADR-0100).</summary>
public enum NotifyChannel
{
    Correo = 0,
    WhatsApp = 1,        // plantilla HSM a un telefono (YCloud)
    WhatsAppGrupo = 2,   // texto plano a un grupo de Evolution ("...@g.us")
    Telegram = 3         // texto a un chat/grupo de Telegram (bot del tenant)
}

/// <summary>
/// Envio de bajo nivel por canal (correo / WhatsApp plantilla / WhatsApp grupo / Telegram). Centraliza lo
/// comun a todos los motores de notificacion: mapeo de variables de plantilla HSM, carga del token del bot
/// de Telegram del tenant, y las llamadas a los servicios de canal. Best-effort: NUNCA lanza; devuelve
/// false si no se pudo enviar (el llamador decide si registra el fallo). No compone el cuerpo ni resuelve
/// destinatarios: eso es responsabilidad de cada motor (Cierre / nodo).
/// </summary>
public interface INotificationChannelSender
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);

    /// <summary>Correo con adjuntos (p.ej. el PDF del formulario que entrega el paso del flujo: la Orden de compra).
    /// Por defecto ignora los adjuntos (implementaciones de prueba).</summary>
    Task<bool> SendEmailWithAttachmentsAsync(string toEmail, string subject, string htmlBody,
        IReadOnlyList<Common.EmailAttachment>? attachments, CancellationToken cancellationToken = default)
        => SendEmailAsync(toEmail, subject, htmlBody, cancellationToken);

    /// <summary>Plantilla HSM (YCloud) a un telefono. Los <paramref name="tokens"/> se mapean a las variables
    /// de la plantilla POR NOMBRE (segun su VariablesJson). Devuelve Ok=false y el MOTIVO del proveedor si no
    /// se pudo enviar (falta el telefono/plantilla, o Meta/YCloud lo rechazo).</summary>
    Task<WhatsAppSendOutcome> SendWhatsAppTemplateAsync(Guid lineId, string phone, string templateName, string? language,
        IReadOnlyDictionary<string, string> tokens, Guid actorUserId,
        // Adjunto opcional (Evolution): documento que se manda EN EL MISMO mensaje que la plantilla (el cuerpo
        // va como caption), en vez de una notificacion aparte. Ej. la cotizacion por tarea.
        string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null,
        // Header de MEDIA por envio (YCloud/Cloud): si la plantilla tiene encabezado Documento/Imagen/Video y su
        // archivo es DINAMICO (p.ej. el PDF de la cotizacion), se pasan aqui el tipo ("document"/"image"/"video")
        // y la URL PUBLICA del archivo; sobreescriben el header fijo de la plantilla. Null = usar el de la plantilla.
        string? headerMediaTypeOverride = null, string? headerMediaUrlOverride = null,
        // Nombre visible del documento del header (solo aplica a header de DOCUMENTO): sin el, WhatsApp lo
        // muestra como "Sin titulo". Ej. el nombre de la cotizacion adjunta.
        string? headerMediaFileNameOverride = null,
        // Enlaces de decision por ETIQUETA de boton (ADR botones dinamicos): mapa buttonLabel -> URL del enlace
        // /d/{token} de la tarea. Si la plantilla tiene botones URL con variable, se casan por texto del boton y
        // se inyecta el sufijo correspondiente como parametro del boton en el envio. Null = sin botones dinamicos.
        IReadOnlyDictionary<string, string>? decisionLinksByButtonLabel = null,
        CancellationToken cancellationToken = default);

    /// <summary>Texto plano a un grupo de Evolution (jid "...@g.us") desde una linea Evolution.</summary>
    Task<bool> SendWhatsAppGroupAsync(Guid lineId, string groupJid, string text, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Adjunta un DOCUMENTO (base64) a un telefono desde la linea, con caption opcional. Lo usan las
    /// reglas de nodo y el reenvio del agente para mandar el PDF de un formulario (ej. la cotizacion). Evolution lo
    /// envia como archivo; YCloud publica el archivo a una URL publica (ECOREX_PUBLIC_BASE_URL) y lo manda por URL
    /// -mensaje de sesion: requiere la ventana de 24h abierta-. Devuelve false si no se pudo (y registra el motivo).</summary>
    Task<bool> SendWhatsAppDocumentAsync(Guid lineId, string phone, string base64, string? mimeType, string? fileName,
        string? caption, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Texto a un chat/grupo de Telegram usando el bot del tenant activo (token cifrado). Devuelve
    /// false si el tenant no tiene bot habilitado o el chat es vacio.</summary>
    Task<bool> SendTelegramAsync(string chatId, string text, CancellationToken cancellationToken = default);
}
