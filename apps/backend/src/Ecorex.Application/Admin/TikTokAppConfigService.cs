using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Admin;

/// <summary>Vista de la app de TikTok de la plataforma para el Super Admin (sin exponer el Client Secret).</summary>
public sealed record TikTokAppConfigDto(string? ClientKey, bool HasSecret, bool Auditada, bool IsEnabled);

public sealed record SaveTikTokAppConfigRequest(string? ClientKey, string? ClientSecret, bool Auditada, bool IsEnabled);

/// <summary>Credenciales en claro de la app de TikTok (uso interno; nunca se devuelven al cliente ni se loggean).</summary>
public sealed record TikTokAppCredentials(string ClientKey, string ClientSecret, bool Auditada, bool IsEnabled);

public interface ITikTokAppConfigService
{
    Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default);

    Task<string?> SaveAsync(SaveTikTokAppConfigRequest request, Guid actorUserId, CancellationToken ct = default);

    /// <summary>Client Key + secret descifrado (habilitada o no). Null si no esta configurada.</summary>
    Task<TikTokAppCredentials?> GetCredentialsAsync(CancellationToken ct = default);
}

/// <summary>
/// App de TikTok de la plataforma (ADR-0229), singleton global que edita el Super Admin. El Client Secret se cifra
/// con ISecretProtector y solo se re-cifra si llega un valor nuevo; cada cambio queda en la auditoria inmutable.
/// </summary>
public sealed class TikTokAppConfigService : ITikTokAppConfigService
{
    private readonly IApplicationDbContext _db;
    private readonly ISecretProtector _secretProtector;
    private readonly IAuditWriter _audit;

    public TikTokAppConfigService(IApplicationDbContext db, ISecretProtector secretProtector, IAuditWriter audit)
    {
        _db = db;
        _secretProtector = secretProtector;
        _audit = audit;
    }

    public async Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default)
    {
        var cfg = await _db.TikTokAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        return cfg is null ? null
            : new TikTokAppConfigDto(cfg.ClientKey, !string.IsNullOrEmpty(cfg.ClientSecretEncrypted), cfg.Auditada, cfg.IsEnabled);
    }

    public async Task<string?> SaveAsync(SaveTikTokAppConfigRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var key = request.ClientKey?.Trim();
        if (!string.IsNullOrEmpty(key) && (key.Length > 100 || !key.All(char.IsLetterOrDigit)))
        {
            return "El Client Key de TikTok solo lleva letras y numeros.";
        }

        var cfg = await _db.TikTokAppConfigs.FirstOrDefaultAsync(ct);
        var isNew = cfg is null;
        if (cfg is null)
        {
            cfg = new TikTokAppConfig();
            _db.TikTokAppConfigs.Add(cfg);
        }
        cfg.ClientKey = string.IsNullOrEmpty(key) ? null : key;
        if (!string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            cfg.ClientSecretEncrypted = _secretProtector.Protect(request.ClientSecret.Trim());
        }
        if (request.IsEnabled && (cfg.ClientKey is null || string.IsNullOrEmpty(cfg.ClientSecretEncrypted)))
        {
            return "Para habilitar el boton se necesitan el Client Key y el Client Secret.";
        }
        cfg.Auditada = request.Auditada;
        cfg.IsEnabled = request.IsEnabled;

        _audit.Write(actorUserId, isNew ? "tiktok.app.create" : "tiktok.app.update", nameof(TikTokAppConfig), cfg.Id,
            previousValue: null,
            newValue: new { cfg.ClientKey, cfg.Auditada, cfg.IsEnabled, hasSecret = !string.IsNullOrEmpty(cfg.ClientSecretEncrypted) });
        await _db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<TikTokAppCredentials?> GetCredentialsAsync(CancellationToken ct = default)
    {
        var cfg = await _db.TikTokAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (cfg is null || string.IsNullOrWhiteSpace(cfg.ClientKey) || string.IsNullOrEmpty(cfg.ClientSecretEncrypted))
        {
            return null;
        }
        string secret;
        try { secret = _secretProtector.Unprotect(cfg.ClientSecretEncrypted); }
        catch { return null; }
        return new TikTokAppCredentials(cfg.ClientKey!, secret, cfg.Auditada, cfg.IsEnabled);
    }
}
