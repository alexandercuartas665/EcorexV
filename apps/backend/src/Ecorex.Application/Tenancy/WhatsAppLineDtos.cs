using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

public sealed record WhatsAppLineDto(
    Guid Id,
    string InstanceName,
    string? PhoneNumber,
    WhatsAppLineStatus Status,
    Guid? AssignedToTenantUserId,
    DateTimeOffset? LastConnectedAt,
    DateTimeOffset? LastStatusAt,
    WhatsAppProvider Provider = WhatsAppProvider.Evolution,
    string? CloudPhoneNumberId = null,
    string? CloudBusinessAccountId = null,
    bool HasCloudToken = false,
    string? YCloudPhoneNumberId = null,
    string? YCloudWabaId = null,
    bool HasYCloudApiKey = false,
    string? GupshupMode = null,
    string? GupshupAppId = null,
    string? GupshupAppName = null,
    string? GupshupSourcePhone = null,
    bool HasGupshupApiKey = false);

public sealed record CreateWhatsAppLineRequest(
    string InstanceName,
    string? PhoneNumber = null,
    WhatsAppProvider Provider = WhatsAppProvider.Evolution,
    string? CloudPhoneNumberId = null,
    string? CloudAccessToken = null,
    string? CloudBusinessAccountId = null,
    string? YCloudApiKey = null,
    string? YCloudPhoneNumberId = null,
    string? YCloudWabaId = null,
    string? GupshupMode = null,
    string? GupshupAppId = null,
    string? GupshupAppName = null,
    string? GupshupSourcePhone = null,
    string? GupshupApiKey = null);

/// <summary>URL del webhook de una linea Gupshup (ADR-0215) para pegarla en el panel de Gupshup (self-serve).
/// <paramref name="Error"/> no nulo cuando no hay URL publica (modo produccion) ni tunel activo (desarrollo).</summary>
public sealed record GupshupWebhookInfo(string? Url, string? Error);

public sealed record ChangeLineStatusRequest(WhatsAppLineStatus Status);

public sealed record AssignLineRequest(Guid? TenantUserId);
