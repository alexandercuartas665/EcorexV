namespace Ecorex.Application.Workflows;

/// <summary>
/// Construye el enlace (deep-link) absoluto a una tarea para incluirlo en una notificacion. La URL base
/// (PublicBaseUrl) se configura por entorno; si no esta configurada, devuelve null (el mensaje sale sin enlace).
/// Vive detras de una interfaz porque las notificaciones se envian desde el motor (Application) y desde
/// workers, sin NavigationManager.
/// </summary>
public interface INotifyLinkBuilder
{
    /// <summary>Enlace absoluto que abre la actividad (p.ej. https://app.../actividades?task={id}); null si no hay URL base.</summary>
    string? BuildTaskLink(Guid taskId);

    /// <summary>Enlace absoluto de decision del cliente (p.ej. https://app.../d/{token}); null si no hay URL base.</summary>
    string? BuildDecisionLink(string token);

    /// <summary>Enlace absoluto de firma por link (p.ej. https://app.../firmar/{token}); null si no hay URL base.</summary>
    string? BuildSignatureLink(string token);

    /// <summary>Enlace absoluto de baja de correos (p.ej. https://app.../baja/{token}, ADR-0175); null si no hay
    /// URL base. Implementacion por defecto null para no romper dobles de prueba.</summary>
    string? BuildUnsubscribeLink(string token) => null;

    /// <summary>Enlace absoluto del portal de cotizacion del proveedor (p.ej. https://app.../cotizar/{token}); null si
    /// no hay URL base. Implementacion por defecto null para no romper dobles de prueba.</summary>
    string? BuildRfqLink(string token) => null;

    /// <summary>Enlace absoluto del portal de la ORDEN DE COMPRA para el proveedor (p.ej. https://app.../orden/{token});
    /// null si no hay URL base. Implementacion por defecto null para no romper dobles de prueba.</summary>
    string? BuildOcLink(string token) => null;

    /// <summary>Convierte una ruta relativa de la app (p.ej. /uploads/logo.png) en URL absoluta con la URL base
    /// publica; devuelve la misma URL si ya es absoluta y null si no hay URL base (ADR-0175: logos en correos).</summary>
    string? ToAbsoluteUrl(string? pathOrUrl) => pathOrUrl is not null && pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? pathOrUrl : null;

    /// <summary>URL publica del webhook de Retell (https://app.../api/voice/retell/webhook); null si no hay URL
    /// base configurada (en dev el flujo cae al sondeo get-call). Se registra por llamada en create-phone-call. Implementacion por defecto null para no romper
    /// dobles de prueba.</summary>
    string? BuildRetellWebhookUrl() => null;
}
