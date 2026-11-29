using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

public sealed class WhatsAppLineService : IWhatsAppLineService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _timeProvider;
    private readonly ISecretProtector _secretProtector;

    public WhatsAppLineService(IApplicationDbContext db, ITenantContext tenantContext, IAuditWriter audit, TimeProvider timeProvider, ISecretProtector secretProtector)
    {
        _db = db;
        _tenantContext = tenantContext;
        _audit = audit;
        _timeProvider = timeProvider;
        _secretProtector = secretProtector;
    }

    public async Task<IReadOnlyList<WhatsAppLineDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _db.WhatsAppLines
            .AsNoTracking()
            .OrderBy(l => l.InstanceName)
            .Select(l => new WhatsAppLineDto(l.Id, l.InstanceName, l.PhoneNumber, l.Status, l.AssignedToTenantUserId, l.LastConnectedAt, l.LastStatusAt,
                l.Provider, l.CloudPhoneNumberId, l.CloudBusinessAccountId, l.CloudAccessTokenEncrypted != null,
                l.YCloudPhoneNumberId, l.YCloudWabaId, l.YCloudApiKeyEncrypted != null,
                l.GupshupMode, l.GupshupAppId, l.GupshupAppName, l.GupshupSourcePhone, l.GupshupApiKeyEncrypted != null))
            .ToListAsync(cancellationToken);
    }

    public async Task<WhatsAppLineDto?> CreateAsync(CreateWhatsAppLineRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return null;
        }

        var line = new WhatsAppLine
        {
            TenantId = tenantId,
            InstanceName = request.InstanceName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Status = WhatsAppLineStatus.Created,
            LastStatusAt = _timeProvider.GetUtcNow(),
            Provider = request.Provider,
            CloudPhoneNumberId = request.Provider == WhatsAppProvider.Cloud ? Clean(request.CloudPhoneNumberId) : null,
            CloudBusinessAccountId = request.Provider == WhatsAppProvider.Cloud ? Clean(request.CloudBusinessAccountId) : null,
            CloudAccessTokenEncrypted = request.Provider == WhatsAppProvider.Cloud && !string.IsNullOrWhiteSpace(request.CloudAccessToken)
                ? _secretProtector.Protect(request.CloudAccessToken.Trim())
                : null,
            YCloudPhoneNumberId = request.Provider == WhatsAppProvider.YCloud ? YCloudNumber(request.YCloudPhoneNumberId) : null,
            YCloudWabaId = request.Provider == WhatsAppProvider.YCloud ? Clean(request.YCloudWabaId) : null,
            YCloudApiKeyEncrypted = request.Provider == WhatsAppProvider.YCloud && !string.IsNullOrWhiteSpace(request.YCloudApiKey)
                ? _secretProtector.Protect(request.YCloudApiKey.Trim())
                : null
        };
        if (request.Provider == WhatsAppProvider.Gupshup)
        {
            // ADR-0215: modo de cuenta + app + emisor; API key/token y el secreto del webhook cifrados en reposo.
            line.GupshupMode = GupshupModes.Normalize(request.GupshupMode);
            line.GupshupAppId = Clean(request.GupshupAppId);
            line.GupshupAppName = line.GupshupMode == GupshupModes.SelfServe ? Clean(request.GupshupAppName) : null;
            line.GupshupSourcePhone = YCloudNumber(request.GupshupSourcePhone);
            line.GupshupApiKeyEncrypted = string.IsNullOrWhiteSpace(request.GupshupApiKey)
                ? null
                : _secretProtector.Protect(request.GupshupApiKey.Trim());
            line.GupshupWebhookTokenEncrypted = _secretProtector.Protect(GupshupWebhook.NewToken());
        }
        _db.WhatsAppLines.Add(line);

        _audit.Write(actorUserId, "whatsapp-line.create", nameof(WhatsAppLine), line.Id,
            previousValue: null,
            newValue: new { line.InstanceName, line.PhoneNumber, Provider = line.Provider.ToString() },
            tenantId: tenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return Map(line);
    }

    public async Task<WhatsAppLineDto?> ChangeStatusAsync(Guid lineId, WhatsAppLineStatus status, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return null;
        }

        var previous = line.Status;
        if (previous != status)
        {
            var now = _timeProvider.GetUtcNow();
            line.Status = status;
            line.LastStatusAt = now;
            if (status == WhatsAppLineStatus.Connected)
            {
                line.LastConnectedAt = now;
            }

            _audit.Write(actorUserId, "whatsapp-line.change-status", nameof(WhatsAppLine), line.Id,
                previousValue: new { Status = previous },
                newValue: new { Status = status },
                tenantId: line.TenantId);

            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(line);
    }

    public async Task<WhatsAppLineDto?> RenameAsync(Guid lineId, string newName, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var trimmed = newName?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return null;
        }
        if (trimmed.Length > 120)
        {
            trimmed = trimmed[..120];
        }

        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return null;
        }

        var previous = line.InstanceName;
        if (previous != trimmed)
        {
            // Solo la etiqueta: no se toca proveedor, telefono ni estado de sesion (no requiere reconectar).
            line.InstanceName = trimmed;
            _audit.Write(actorUserId, "whatsapp-line.rename", nameof(WhatsAppLine), line.Id,
                previousValue: new { InstanceName = previous },
                newValue: new { InstanceName = trimmed },
                tenantId: line.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(line);
    }

    public async Task<WhatsAppLineDto?> AssignAsync(Guid lineId, Guid? tenantUserId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var line = await _db.WhatsAppLines.FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null)
        {
            return null;
        }

        if (tenantUserId is Guid userId)
        {
            // El filtro global garantiza que solo se valida contra usuarios del tenant activo.
            var belongs = await _db.TenantUsers.AnyAsync(tu => tu.Id == userId, cancellationToken);
            if (!belongs)
            {
                return null;
            }
        }

        line.AssignedToTenantUserId = tenantUserId;
        _audit.Write(actorUserId, "whatsapp-line.assign", nameof(WhatsAppLine), line.Id,
            previousValue: null,
            newValue: new { AssignedToTenantUserId = tenantUserId },
            tenantId: line.TenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return Map(line);
    }

    public async Task<GupshupWebhookInfo> GetGupshupWebhookAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        // CON filtro global: solo lineas del tenant activo.
        var line = await _db.WhatsAppLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lineId, cancellationToken);
        if (line is null || line.Provider != WhatsAppProvider.Gupshup)
        {
            return new GupshupWebhookInfo(null, "La linea no es de Gupshup.");
        }
        if (string.IsNullOrWhiteSpace(line.GupshupWebhookTokenEncrypted))
        {
            return new GupshupWebhookInfo(null, "La linea no tiene secreto de webhook; vuelve a crearla.");
        }
        string token;
        try { token = _secretProtector.Unprotect(line.GupshupWebhookTokenEncrypted!); }
        catch { return new GupshupWebhookInfo(null, "No se pudo leer el secreto del webhook de la linea."); }
        var publicBase = await GupshupWebhook.PublicBaseAsync(_db, cancellationToken);
        return publicBase is null
            ? new GupshupWebhookInfo(null, "No hay URL publica de webhooks: configurala en Webhooks (produccion) o activa el tunel (desarrollo).")
            : new GupshupWebhookInfo(GupshupWebhook.BuildUrl(publicBase, line.Id, token), null);
    }

    internal static WhatsAppLineDto Map(WhatsAppLine l) =>
        new(l.Id, l.InstanceName, l.PhoneNumber, l.Status, l.AssignedToTenantUserId, l.LastConnectedAt, l.LastStatusAt,
            l.Provider, l.CloudPhoneNumberId, l.CloudBusinessAccountId, !string.IsNullOrEmpty(l.CloudAccessTokenEncrypted),
            l.YCloudPhoneNumberId, l.YCloudWabaId, !string.IsNullOrEmpty(l.YCloudApiKeyEncrypted),
            l.GupshupMode, l.GupshupAppId, l.GupshupAppName, l.GupshupSourcePhone, !string.IsNullOrEmpty(l.GupshupApiKeyEncrypted));

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // El webhook de YCloud entrega el numero de negocio ('to') SOLO con digitos: se guarda igual ("+57 312..." ->
    // "57312...") para que la linea reciba sus mensajes entrantes y estados.
    internal static string? YCloudNumber(string? s)
    {
        var digits = new string((s ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }
}
