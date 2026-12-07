using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Admin;

/// <summary>Vista de la app de Meta de la plataforma para el Super Admin (sin exponer el App Secret).</summary>
public sealed record MetaAppConfigDto(string? AppId, bool HasSecret, string? LoginConfigId, string GraphVersion, bool IsEnabled);

public sealed record SaveMetaAppConfigRequest(string? AppId, string? AppSecret, string? LoginConfigId, string? GraphVersion, bool IsEnabled);

/// <summary>Credenciales en claro de la app de Meta (uso interno; nunca se devuelven al cliente ni se loggean).</summary>
public sealed record MetaAppCredentials(string AppId, string AppSecret, string? LoginConfigId, string GraphVersion, bool IsEnabled);

public interface IMetaAppConfigService
{
    Task<MetaAppConfigDto?> GetAsync(CancellationToken ct = default);

    Task<string?> SaveAsync(SaveMetaAppConfigRequest request, Guid actorUserId, CancellationToken ct = default);

    /// <summary>App ID + secret descifrado (habilitada o no). Null si no esta configurada.</summary>
    Task<MetaAppCredentials?> GetCredentialsAsync(CancellationToken ct = default);

    /// <summary>Version de la Graph API a usar (la configurada o la por defecto).</summary>
    Task<string> GraphVersionAsync(CancellationToken ct = default);
}

/// <summary>
/// App de Meta de la plataforma (ADR-0223), singleton global que edita el Super Admin. El App Secret se cifra con
/// ISecretProtector y solo se re-cifra si llega un valor nuevo; cada cambio queda en la auditoria inmutable.
/// </summary>
public sealed class MetaAppConfigService : IMetaAppConfigService
{
    private readonly IApplicationDbContext _db;
    private readonly ISecretProtector _secretProtector;
    private readonly IAuditWriter _audit;

    public MetaAppConfigService(IApplicationDbContext db, ISecretProtector secretProtector, IAuditWriter audit)
    {
        _db = db;
        _secretProtector = secretProtector;
        _audit = audit;
    }

    public async Task<MetaAppConfigDto?> GetAsync(CancellationToken ct = default)
    {
        var cfg = await _db.MetaAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        return cfg is null ? null
            : new MetaAppConfigDto(cfg.AppId, !string.IsNullOrEmpty(cfg.AppSecretEncrypted), cfg.LoginConfigId, cfg.GraphVersion, cfg.IsEnabled);
    }

    public async Task<string?> SaveAsync(SaveMetaAppConfigRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var appId = request.AppId?.Trim();
        if (!string.IsNullOrEmpty(appId) && !appId.All(char.IsDigit))
        {
            return "El App ID de Meta es numerico.";
        }
        var configId = request.LoginConfigId?.Trim();
        if (!string.IsNullOrEmpty(configId) && !configId.All(char.IsDigit))
        {
            return "El config_id de Facebook Login for Business es numerico.";
        }

        var cfg = await _db.MetaAppConfigs.FirstOrDefaultAsync(ct);
        var isNew = cfg is null;
        if (cfg is null)
        {
            cfg = new MetaAppConfig();
            _db.MetaAppConfigs.Add(cfg);
        }
        cfg.AppId = string.IsNullOrEmpty(appId) ? null : appId;
        cfg.LoginConfigId = string.IsNullOrEmpty(configId) ? null : configId;
        cfg.GraphVersion = MetaGraph.NormalizarVersion(request.GraphVersion);
        if (!string.IsNullOrWhiteSpace(request.AppSecret))
        {
            cfg.AppSecretEncrypted = _secretProtector.Protect(request.AppSecret.Trim());
        }
        if (request.IsEnabled && (cfg.AppId is null || string.IsNullOrEmpty(cfg.AppSecretEncrypted)))
        {
            return "Para habilitar el boton se necesitan el App ID y el App Secret.";
        }
        cfg.IsEnabled = request.IsEnabled;

        _audit.Write(actorUserId, isNew ? "meta.app.create" : "meta.app.update", nameof(MetaAppConfig), cfg.Id,
            previousValue: null,
            newValue: new { cfg.AppId, cfg.LoginConfigId, cfg.GraphVersion, cfg.IsEnabled, hasSecret = !string.IsNullOrEmpty(cfg.AppSecretEncrypted) });
        await _db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<MetaAppCredentials?> GetCredentialsAsync(CancellationToken ct = default)
    {
        var cfg = await _db.MetaAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (cfg is null || string.IsNullOrWhiteSpace(cfg.AppId) || string.IsNullOrEmpty(cfg.AppSecretEncrypted))
        {
            return null;
        }
        string secret;
        try { secret = _secretProtector.Unprotect(cfg.AppSecretEncrypted); }
        catch { return null; }
        return new MetaAppCredentials(cfg.AppId!, secret, cfg.LoginConfigId, MetaGraph.NormalizarVersion(cfg.GraphVersion), cfg.IsEnabled);
    }

    public async Task<string> GraphVersionAsync(CancellationToken ct = default)
    {
        var v = await _db.MetaAppConfigs.AsNoTracking().Select(x => x.GraphVersion).FirstOrDefaultAsync(ct);
        return MetaGraph.NormalizarVersion(v);
    }
}
