using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Admin;

/// <summary>Vista de la app de TikTok de la plataforma para el Super Admin (sin exponer el Client Secret).</summary>
public sealed record TikTokAppConfigDto(string? ClientKey, bool HasSecret, bool Auditada, bool IsEnabled, bool ApiNegocios = false,
    string? PropiedadUrl = null, bool PropiedadVerificada = false);

public sealed record SaveTikTokAppConfigRequest(string? ClientKey, string? ClientSecret, bool Auditada, bool IsEnabled, bool ApiNegocios = false);

/// <summary>Credenciales en claro de la app de TikTok (uso interno; nunca se devuelven al cliente ni se loggean).</summary>
public sealed record TikTokAppCredentials(string ClientKey, string ClientSecret, bool Auditada, bool IsEnabled, bool ApiNegocios = false);

/// <summary>Archivo de firma que TikTok lee bajo el prefijo /mk/ para verificar el dominio (ADR-0255). Es publico.</summary>
public sealed record TikTokArchivoFirma(string Archivo, string Firma);

public interface ITikTokAppConfigService
{
    Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default);

    Task<string?> SaveAsync(SaveTikTokAppConfigRequest request, Guid actorUserId, CancellationToken ct = default);

    /// <summary>Client Key + secret descifrado (habilitada o no). Null si no esta configurada.</summary>
    Task<TikTokAppCredentials?> GetCredentialsAsync(CancellationToken ct = default);

    /// <summary>
    /// ADR-0255 (solo app de TikTok API for Business): registra en TikTok el prefijo de URL de los medios
    /// (<paramref name="prefijo"/>, p. ej. https://app.dominio/mk/), deja servido el archivo de firma y pide a TikTok
    /// que lo verifique. Null si quedo verificado; si no, el motivo.
    /// </summary>
    Task<string?> VerificarPrefijoAsync(string prefijo, Guid actorUserId, CancellationToken ct = default);

    /// <summary>Archivo de firma pendiente o vigente (para servirlo en /mk/{archivo}). Null si no hay.</summary>
    Task<TikTokArchivoFirma?> ArchivoFirmaAsync(CancellationToken ct = default);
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
    private readonly ITikTokApiClient _api;

    public TikTokAppConfigService(IApplicationDbContext db, ISecretProtector secretProtector, IAuditWriter audit, ITikTokApiClient api)
    {
        _db = db;
        _secretProtector = secretProtector;
        _audit = audit;
        _api = api;
    }

    public async Task<TikTokAppConfigDto?> GetAsync(CancellationToken ct = default)
    {
        var cfg = await _db.TikTokAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        return cfg is null ? null
            : new TikTokAppConfigDto(cfg.ClientKey, !string.IsNullOrEmpty(cfg.ClientSecretEncrypted), cfg.Auditada, cfg.IsEnabled,
                cfg.ApiNegocios, cfg.PropiedadUrl, cfg.PropiedadVerificada);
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
        var keyAnterior = cfg.ClientKey;
        cfg.ClientKey = string.IsNullOrEmpty(key) ? null : key;
        if (!string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            cfg.ClientSecretEncrypted = _secretProtector.Protect(request.ClientSecret.Trim());
        }
        if (request.IsEnabled && (cfg.ClientKey is null || string.IsNullOrEmpty(cfg.ClientSecretEncrypted)))
        {
            return "Para habilitar el boton se necesitan el Client Key y el Client Secret.";
        }
        if (cfg.ApiNegocios != request.ApiNegocios || !string.Equals(keyAnterior, cfg.ClientKey, StringComparison.Ordinal))
        {
            // Otra app u otro tipo de app: la verificacion del dominio era de la anterior.
            cfg.PropiedadUrl = null;
            cfg.PropiedadArchivo = null;
            cfg.PropiedadFirma = null;
            cfg.PropiedadVerificada = false;
        }
        cfg.Auditada = request.Auditada;
        cfg.IsEnabled = request.IsEnabled;
        cfg.ApiNegocios = request.ApiNegocios;

        _audit.Write(actorUserId, isNew ? "tiktok.app.create" : "tiktok.app.update", nameof(TikTokAppConfig), cfg.Id,
            previousValue: null,
            newValue: new { cfg.ClientKey, cfg.Auditada, cfg.IsEnabled, cfg.ApiNegocios, hasSecret = !string.IsNullOrEmpty(cfg.ClientSecretEncrypted) });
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
        return new TikTokAppCredentials(cfg.ClientKey!, secret, cfg.Auditada, cfg.IsEnabled, cfg.ApiNegocios);
    }

    public async Task<TikTokArchivoFirma?> ArchivoFirmaAsync(CancellationToken ct = default)
    {
        var cfg = await _db.TikTokAppConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        return cfg is { ApiNegocios: true } && !string.IsNullOrWhiteSpace(cfg.PropiedadArchivo) && !string.IsNullOrWhiteSpace(cfg.PropiedadFirma)
            ? new TikTokArchivoFirma(cfg.PropiedadArchivo!, cfg.PropiedadFirma!) : null;
    }

    public async Task<string?> VerificarPrefijoAsync(string prefijo, Guid actorUserId, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(prefijo, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !uri.AbsolutePath.EndsWith('/')
            || uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return "TikTok solo verifica un prefijo publico en https que termine en / (abre esta pantalla desde el dominio de produccion).";
        }
        var creds = await GetCredentialsAsync(ct);
        if (creds is null) { return "Primero guarda el App ID y el Secret de la app de TikTok."; }
        if (!creds.ApiNegocios) { return "La verificacion por ECOREX es solo para apps de TikTok API for Business."; }
        var cfg = await _db.TikTokAppConfigs.FirstAsync(ct);
        var url = uri.ToString();

        // 1) Registra el prefijo (si ya estaba registrado en TikTok, la consulta de verificacion devuelve la firma).
        TikTokResult? info = null;
        if (cfg.PropiedadUrl != url || string.IsNullOrWhiteSpace(cfg.PropiedadArchivo))
        {
            var add = await _api.SendAsync(TikTokApi.PropiedadRequest(TikTokApi.BizPropertyAddUrl, creds, url), ct);
            info = add.Ok ? add : await _api.SendAsync(TikTokApi.PropiedadRequest(TikTokApi.BizPropertyVerifyUrl, creds, url), ct);
            var archivo = TikTokApi.Propiedad(info.Body, "file_name");
            var firma = TikTokApi.Propiedad(info.Body, "signature");
            if (!info.Ok && (archivo is null || firma is null))
            {
                return "TikTok no registro el prefijo: " + add.Describe();
            }
            if (!TikTokApi.NombreArchivoFirmaValido(archivo) || string.IsNullOrWhiteSpace(firma))
            {
                return "TikTok no devolvio el archivo de firma para verificar el prefijo.";
            }
            cfg.PropiedadUrl = url;
            cfg.PropiedadArchivo = archivo;
            cfg.PropiedadFirma = firma;
            cfg.PropiedadVerificada = TikTokApi.Propiedad(info.Body, "property_status") == "1";
            await _db.SaveChangesAsync(ct);
        }

        // 2) Con el archivo ya servido en /mk/{archivo}, pide a TikTok que lo lea.
        string? error = null;
        if (!cfg.PropiedadVerificada)
        {
            var ver = await _api.SendAsync(TikTokApi.PropiedadRequest(TikTokApi.BizPropertyVerifyUrl, creds, url), ct);
            cfg.PropiedadVerificada = ver.Ok && TikTokApi.Propiedad(ver.Body, "property_status") == "1";
            if (!cfg.PropiedadVerificada)
            {
                error = "TikTok aun no confirma el prefijo (" + (ver.Ok ? "no pudo leer el archivo de firma" : ver.Describe())
                    + "). Revisa que " + url + cfg.PropiedadArchivo + " abra desde internet e intenta de nuevo.";
            }
        }
        _audit.Write(actorUserId, "tiktok.app.url-property", nameof(TikTokAppConfig), cfg.Id, previousValue: null,
            newValue: new { cfg.PropiedadUrl, cfg.PropiedadArchivo, cfg.PropiedadVerificada });
        await _db.SaveChangesAsync(ct);
        return error;
    }
}
