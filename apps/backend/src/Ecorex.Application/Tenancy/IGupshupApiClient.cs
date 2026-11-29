using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Cliente HTTP de Gupshup (BSP oficial de WhatsApp, ADR-0215). Soporta los dos tipos de cuenta:
/// <list type="bullet">
/// <item>Self-serve (api.gupshup.io, header <c>apikey</c>, form-urlencoded): envio por /wa/api/v1/msg y
/// /wa/api/v1/template/msg (plantilla por UUID de Gupshup), listado de plantillas por app.</item>
/// <item>Partner (partner.gupshup.io, header <c>Authorization</c> con token de app): envio v3 en formato Meta,
/// crear/listar plantillas, suscripcion del webhook y saldo.</item>
/// </list>
/// Recibe las credenciales YA descifradas (<see cref="GupshupCreds"/>): no conoce la entidad ni el
/// ISecretProtector. Los errores HTTP se devuelven en el resultado, sin throw.
/// </summary>
public interface IGupshupApiClient
{
    /// <summary>Valida las credenciales. Self-serve: lista 1 plantilla de la app (valida key + App ID).
    /// Partner: consulta el saldo de la app.</summary>
    Task<GupshupCheckResult> CheckAsync(GupshupCreds creds, CancellationToken cancellationToken = default);

    Task<GupshupSendResult> SendTextAsync(GupshupCreds creds, string toPhone, string text, CancellationToken cancellationToken = default);

    /// <summary>Media por URL PUBLICA (Gupshup la descarga al enviar).</summary>
    Task<GupshupSendResult> SendMediaAsync(GupshupCreds creds, string toPhone, MessageMediaType kind, string mediaUrl, string? caption, string? fileName, CancellationToken cancellationToken = default);

    /// <summary>Plantilla HSM aprobada. Self-serve exige <paramref name="templateId"/> (UUID de Gupshup, el
    /// ProviderTemplateId que deja el import); partner la envia por nombre + idioma (formato Meta).</summary>
    Task<GupshupSendResult> SendTemplateAsync(GupshupCreds creds, string toPhone, string templateName, string? templateId, string language,
        IReadOnlyList<string> bodyParams, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null,
        IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default);

    /// <summary>Reaccion (emoji) a un mensaje entrante. Solo partner (v3); self-serve devuelve error.</summary>
    Task<GupshupSendResult> SendReactionAsync(GupshupCreds creds, string toPhone, string messageId, string emoji, CancellationToken cancellationToken = default);

    /// <summary>Plantillas de la app con su estado y contenido (para importar y sincronizar).</summary>
    Task<GupshupTemplateListResult> ListTemplatesAsync(GupshupCreds creds, CancellationToken cancellationToken = default);

    /// <summary>Crea/somete una plantilla a Meta. Solo partner (self-serve se crea en el panel de Gupshup).</summary>
    Task<GupshupTemplateResult> CreateTemplateAsync(GupshupCreds creds, GupshupTemplateDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Registra (o reemplaza) la suscripcion del webhook de la app hacia <paramref name="callbackUrl"/>.
    /// Solo partner (self-serve se configura a mano en el panel).</summary>
    Task<GupshupResult> SetWebhookAsync(GupshupCreds creds, string callbackUrl, CancellationToken cancellationToken = default);
}

/// <summary>Credenciales ya descifradas de una linea Gupshup.</summary>
/// <param name="Mode">"selfserve" | "partner" (<see cref="GupshupModes"/>).</param>
/// <param name="SourcePhone">Numero emisor, solo digitos con codigo de pais.</param>
/// <param name="Secret">API key (self-serve) o token de app / Universal Token (partner).</param>
public sealed record GupshupCreds(string Mode, string AppId, string? AppName, string SourcePhone, string Secret)
{
    public bool IsPartner => Mode == GupshupModes.Partner;
}

public sealed record GupshupCheckResult(bool IsValid, string? Detail, string? Error);

public sealed record GupshupSendResult(bool IsSuccess, string? MessageId, string? Error);

public sealed record GupshupResult(bool IsSuccess, string? Error);

public sealed record GupshupTemplateResult(bool IsSuccess, string? Id, string? Status, string? Error);

public sealed record GupshupTemplateListResult(bool IsSuccess, IReadOnlyList<WhatsAppRemoteTemplate> Items, string? Error);

/// <summary>Plantilla lista para crearse en Gupshup (partner). Ver <see cref="GupshupPayloads.BuildDraft"/>.</summary>
/// <param name="TemplateType">TEXT | IMAGE | DOCUMENT | VIDEO.</param>
/// <param name="Content">Cuerpo con placeholders posicionales {{1}}..{{n}}.</param>
/// <param name="Example">El cuerpo con los valores de ejemplo sustituidos (lo exige Meta para revisar).</param>
/// <param name="ButtonsJson">Botones en el formato de Gupshup (JSON) o null.</param>
/// <param name="HeaderMediaUrl">URL publica del archivo de ejemplo del header de media (se sube para obtener el handle).</param>
public sealed record GupshupTemplateDraft(
    string ElementName, string LanguageCode, string Category, string TemplateType,
    string Content, string Example, string? Header, string? Footer, string? ButtonsJson, string? HeaderMediaUrl);
