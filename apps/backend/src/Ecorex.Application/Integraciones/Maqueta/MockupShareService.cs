using System.Security.Cryptography;
using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.Common.Auth;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Integraciones.Maqueta;

/// <summary>Estado de un enlace para la UI.</summary>
public enum MockupShareStatus { Active, Expired, Revoked }

/// <summary>Enlace para la UI de Owner/Admin. <see cref="Token"/> es null si ya no se puede descifrar.</summary>
public sealed record MockupShareLinkDto(
    Guid Id, string? Label, string? Token, DateTimeOffset ExpiresAt, DateTime ExpiresAtLocal, MockupShareStatus Status,
    bool IsLocked, int VisitCount, DateTimeOffset? LastVisitAt, string? CreatedByName, DateTimeOffset CreatedAt,
    bool AllowSuggestions = false);

/// <summary>Enlace vigente resuelto por su token (visitante anonimo).</summary>
/// <param name="AllowSuggestions">El visitante puede dejar sugerencias (ADR-0261).</param>
/// <param name="AccessStamp">Huella de la clave vigente: al cambiarla, los accesos ya dados dejan de servir.</param>
public sealed record MockupShareTarget(Guid LinkId, Guid TenantId, string Slug, string AccessStamp, DateTimeOffset ExpiresAt,
    bool AllowSuggestions = false, string ProjectName = "");

public enum MockupShareLookup { NotFound, Expired, Ok }

public enum MockupShareUnlock { Ok, WrongPassword, Locked, Unavailable }

/// <summary>
/// Enlaces publicos de maquetas con clave y vencimiento (ADR-0259). Crear, listar, cambiar y desactivar es de Owner/Admin
/// y corre bajo el filtro del tenant; abrir un enlace es anonimo y se resuelve SOLO por el hash exacto del token.
/// </summary>
public interface IMockupShareService
{
    Task<IReadOnlyList<MockupShareLinkDto>> ListAsync(Guid projectId, bool isOwnerOrAdmin, CancellationToken ct = default);

    /// <summary>Crea el enlace. <paramref name="lastDay"/> es el ultimo dia que abre, en la zona horaria de la empresa.</summary>
    Task<TaskCoreResult<MockupShareLinkDto>> CreateAsync(Guid projectId, string? label, string password, DateOnly lastDay,
        string? createdByName, bool isOwnerOrAdmin, bool allowSuggestions = false, CancellationToken ct = default);

    /// <summary>Cambia el vencimiento y, si viene, la clave (los que ya habian entrado tienen que escribir la nueva).
    /// <paramref name="allowSuggestions"/> null = queda como estaba.</summary>
    Task<TaskCoreResult<bool>> UpdateAsync(Guid linkId, string? label, DateOnly lastDay, string? newPassword,
        bool isOwnerOrAdmin, bool? allowSuggestions = null, CancellationToken ct = default);

    Task<TaskCoreResult<bool>> RevokeAsync(Guid linkId, bool isOwnerOrAdmin, CancellationToken ct = default);

    /// <summary>Hoy en la zona horaria de la empresa.</summary>
    Task<DateOnly> TodayAsync(CancellationToken ct = default);

    /// <summary>Resuelve el token de un visitante anonimo (cruza tenants solo por el hash exacto).</summary>
    Task<(MockupShareLookup Result, MockupShareTarget? Target)> ResolveAsync(string token, CancellationToken ct = default);

    /// <summary>Comprueba la clave contando los fallos: tras <see cref="MockupShareService.MaxFailedAttempts"/> se bloquea un rato.</summary>
    Task<MockupShareUnlock> UnlockAsync(string token, string? password, CancellationToken ct = default);
}

public sealed class MockupShareService : IMockupShareService
{
    public const int MinPasswordLength = 6;
    public const int MaxPasswordLength = 100;
    public const int MaxDays = 365;
    public const int MaxFailedAttempts = 10;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    private const string AuditReason = "maqueta-enlace";

    /// <summary>Sin caracteres que se confunden al dictarlos (0/O, 1/l/I).</summary>
    private const string PasswordAlphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IPasswordHasher _hasher;
    private readonly ISecretProtector _secrets;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    public MockupShareService(IApplicationDbContext db, ITenantContext tenant, IPasswordHasher hasher, ISecretProtector secrets,
        IAuditWriter audit, TimeProvider? clock = null)
    {
        _db = db;
        _tenant = tenant;
        _hasher = hasher;
        _secrets = secrets;
        _audit = audit;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>Clave sugerida: 10 caracteres faciles de dictar.</summary>
    public static string SuggestPassword() => RandomNumberGenerator.GetString(PasswordAlphabet, 10);

    public static string HashToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<IReadOnlyList<MockupShareLinkDto>> ListAsync(Guid projectId, bool isOwnerOrAdmin, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return Array.Empty<MockupShareLinkDto>(); }
        var rows = await _db.MockupShareLinks.AsNoTracking()
            .Where(l => l.MockupProjectId == projectId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);
        var zone = await ZoneAsync(ct);
        return rows.Select(l => ToDto(l, zone)).ToList();
    }

    public async Task<TaskCoreResult<MockupShareLinkDto>> CreateAsync(Guid projectId, string? label, string password, DateOnly lastDay,
        string? createdByName, bool isOwnerOrAdmin, bool allowSuggestions = false, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return TaskCoreResult<MockupShareLinkDto>.Forbidden("Solo Owner/Admin comparte maquetas."); }
        if (_tenant.TenantId is not Guid tenantId) { return TaskCoreResult<MockupShareLinkDto>.Invalid("No hay tenant activo."); }
        if (CheckPassword(password) is { } badPassword) { return TaskCoreResult<MockupShareLinkDto>.Invalid(badPassword); }
        var zone = await ZoneAsync(ct);
        if (CheckLastDay(lastDay, zone) is { } badDay) { return TaskCoreResult<MockupShareLinkDto>.Invalid(badDay); }

        var project = await _db.MockupProjects.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId && p.DeletedAt == null, ct);
        if (project is null) { return TaskCoreResult<MockupShareLinkDto>.NotFound("Proyecto no encontrado."); }
        if (project.CurrentVersionId is null) { return TaskCoreResult<MockupShareLinkDto>.Invalid("La maqueta aun no tiene versiones: sube el ZIP antes de compartirla."); }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var link = new MockupShareLink
        {
            TenantId = tenantId,
            MockupProjectId = project.Id,
            Label = Clean(label, 150),
            TokenHash = HashToken(token),
            TokenProtected = _secrets.Protect(token),
            PasswordHash = _hasher.Hash(password.Trim()),
            ExpiresAt = EndOfDay(lastDay, zone),
            CreatedByName = Clean(createdByName, 150),
            AllowSuggestions = allowSuggestions,
            SuggestionsNotifyUserId = allowSuggestions ? _tenant.UserId : null
        };
        _db.MockupShareLinks.Add(link);
        _audit.Write(_tenant.UserId ?? Guid.Empty, "maqueta.enlace.create", nameof(MockupShareLink), link.Id,
            previousValue: null, newValue: new { project.Slug, link.Label, link.ExpiresAt, link.AllowSuggestions }, tenantId: tenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<MockupShareLinkDto>.Ok(ToDto(link, zone));
    }

    public async Task<TaskCoreResult<bool>> UpdateAsync(Guid linkId, string? label, DateOnly lastDay, string? newPassword,
        bool isOwnerOrAdmin, bool? allowSuggestions = null, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return TaskCoreResult<bool>.Forbidden("Solo Owner/Admin comparte maquetas."); }
        var changesPassword = !string.IsNullOrWhiteSpace(newPassword);
        if (changesPassword && CheckPassword(newPassword) is { } badPassword) { return TaskCoreResult<bool>.Invalid(badPassword); }
        var zone = await ZoneAsync(ct);
        if (CheckLastDay(lastDay, zone) is { } badDay) { return TaskCoreResult<bool>.Invalid(badDay); }
        var link = await _db.MockupShareLinks.FirstOrDefaultAsync(l => l.Id == linkId, ct);
        if (link is null) { return TaskCoreResult<bool>.NotFound("Enlace no encontrado."); }
        if (link.RevokedAt is not null) { return TaskCoreResult<bool>.Invalid("El enlace esta desactivado: crea uno nuevo."); }

        var previous = new { link.Label, link.ExpiresAt, link.AllowSuggestions };
        link.Label = Clean(label, 150);
        link.ExpiresAt = EndOfDay(lastDay, zone);
        if (allowSuggestions is bool allow && allow != link.AllowSuggestions)
        {
            link.AllowSuggestions = allow;
            link.SuggestionsNotifyUserId = allow ? _tenant.UserId : null;
        }
        if (changesPassword)
        {
            link.PasswordHash = _hasher.Hash(newPassword!.Trim());
            link.FailedAttempts = 0;
            link.LockedUntil = null;
        }
        _audit.Write(_tenant.UserId ?? Guid.Empty, "maqueta.enlace.update", nameof(MockupShareLink), link.Id,
            previousValue: previous, newValue: new { link.Label, link.ExpiresAt, link.AllowSuggestions, claveCambiada = changesPassword }, tenantId: link.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> RevokeAsync(Guid linkId, bool isOwnerOrAdmin, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return TaskCoreResult<bool>.Forbidden("Solo Owner/Admin comparte maquetas."); }
        var link = await _db.MockupShareLinks.FirstOrDefaultAsync(l => l.Id == linkId, ct);
        if (link is null) { return TaskCoreResult<bool>.NotFound("Enlace no encontrado."); }
        if (link.RevokedAt is not null) { return TaskCoreResult<bool>.Ok(true); }
        link.RevokedAt = _clock.GetUtcNow();
        _audit.Write(_tenant.UserId ?? Guid.Empty, "maqueta.enlace.revoke", nameof(MockupShareLink), link.Id,
            previousValue: null, newValue: new { link.Label }, tenantId: link.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<DateOnly> TodayAsync(CancellationToken ct = default) => Today(await ZoneAsync(ct));

    public async Task<(MockupShareLookup Result, MockupShareTarget? Target)> ResolveAsync(string token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, ct);
        if (row is null) { return (MockupShareLookup.NotFound, null); }
        if (row.ExpiresAt <= _clock.GetUtcNow()) { return (MockupShareLookup.Expired, null); }
        return (MockupShareLookup.Ok, new MockupShareTarget(row.Id, row.TenantId, row.Slug, HashToken(row.PasswordHash), row.ExpiresAt,
            row.AllowSuggestions, row.ProjectName));
    }

    public async Task<MockupShareUnlock> UnlockAsync(string token, string? password, CancellationToken ct = default)
    {
        var row = await FindAsync(token, ct);
        var now = _clock.GetUtcNow();
        if (row is null || row.ExpiresAt <= now) { return MockupShareUnlock.Unavailable; }

        // Contadores con UPDATE atomico y el intento reservado ANTES de comprobar la clave: varias peticiones a la vez
        // no pueden probar mas claves que el tope. El Id sale del hash exacto del token, por eso no cruza empresas.
        var link = _db.MockupShareLinks.IgnoreQueryFilters().Where(l => l.Id == row.Id);
        await link.Where(l => l.LockedUntil != null && l.LockedUntil <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.FailedAttempts, 0).SetProperty(l => l.LockedUntil, (DateTimeOffset?)null), ct);
        var reserved = await link.Where(l => l.LockedUntil == null && l.FailedAttempts < MaxFailedAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.FailedAttempts, l => l.FailedAttempts + 1), ct);
        if (reserved > 0 && password is { Length: > 0 and <= MaxPasswordLength } && _hasher.Verify(row.PasswordHash, password.Trim()))
        {
            await link.ExecuteUpdateAsync(s => s.SetProperty(l => l.FailedAttempts, 0).SetProperty(l => l.LockedUntil, (DateTimeOffset?)null)
                .SetProperty(l => l.VisitCount, l => l.VisitCount + 1).SetProperty(l => l.LastVisitAt, (DateTimeOffset?)now), ct);
            return MockupShareUnlock.Ok;
        }
        var until = now + LockDuration;
        await link.Where(l => l.LockedUntil == null && l.FailedAttempts >= MaxFailedAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.LockedUntil, (DateTimeOffset?)until), ct);
        return reserved > 0 ? MockupShareUnlock.WrongPassword : MockupShareUnlock.Locked;
    }

    // ---------------------------------------------------------------------------------------------------------

    private sealed record Row(Guid Id, Guid TenantId, string Slug, string PasswordHash, DateTimeOffset ExpiresAt, bool AllowSuggestions, string ProjectName);

    /// <summary>
    /// UNICO punto cross-tenant del modulo: el visitante anonimo no trae empresa, asi que se ignora el filtro global pero
    /// solo por igualdad del hash del token presentado (192 bits al azar: no se puede enumerar).
    /// </summary>
    private async Task<Row?> FindAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64) { return null; }
        var hash = HashToken(token);
        return await _db.MockupShareLinks.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.TokenHash == hash && l.RevokedAt == null && l.MockupProject!.DeletedAt == null)
            .Select(l => new Row(l.Id, l.TenantId, l.MockupProject!.Slug, l.PasswordHash, l.ExpiresAt, l.AllowSuggestions, l.MockupProject.Name))
            .FirstOrDefaultAsync(ct);
    }

    private MockupShareLinkDto ToDto(MockupShareLink l, TimeZoneInfo zone)
    {
        var now = _clock.GetUtcNow();
        var status = l.RevokedAt is not null ? MockupShareStatus.Revoked : l.ExpiresAt <= now ? MockupShareStatus.Expired : MockupShareStatus.Active;
        string? token = null;
        if (status == MockupShareStatus.Active)
        {
            try { token = _secrets.Unprotect(l.TokenProtected); }
            catch (CryptographicException) { /* llaves de otro entorno: el enlace sigue sirviendo, pero no se puede recopiar */ }
        }
        // ExpiresAt es la medianoche del dia SIGUIENTE; se muestra el ultimo minuto que abre.
        var local = TimeZoneInfo.ConvertTime(l.ExpiresAt, zone).DateTime.AddMinutes(-1);
        return new MockupShareLinkDto(l.Id, l.Label, token, l.ExpiresAt, local, status, l.LockedUntil > now, l.VisitCount, l.LastVisitAt,
            l.CreatedByName, l.CreatedAt, l.AllowSuggestions);
    }

    private async Task<TimeZoneInfo> ZoneAsync(CancellationToken ct)
    {
        var id = _tenant.TenantId is Guid tenantId
            ? await _db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct)
            : null;
        return ScheduledJobRecurrence.ResolveTimeZone(id);
    }

    private DateOnly Today(TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), zone).DateTime);

    private static DateTimeOffset EndOfDay(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.AddDays(1).ToDateTime(TimeOnly.MinValue);
        // Zonas que adelantan el reloj justo a medianoche: esa hora no existe, se usa la siguiente.
        if (zone.IsInvalidTime(local)) { local = local.AddHours(1); }
        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }

    private string? CheckLastDay(DateOnly lastDay, TimeZoneInfo zone)
    {
        var today = Today(zone);
        if (lastDay < today) { return "El vencimiento no puede ser una fecha pasada."; }
        return lastDay > today.AddDays(MaxDays) ? $"El vencimiento no puede pasar de {MaxDays} dias." : null;
    }

    private static string? CheckPassword(string? password)
    {
        var length = (password ?? string.Empty).Trim().Length;
        return length is < MinPasswordLength or > MaxPasswordLength
            ? $"La clave debe tener entre {MinPasswordLength} y {MaxPasswordLength} caracteres."
            : null;
    }

    private static string? Clean(string? value, int max)
    {
        var v = value?.Trim();
        return string.IsNullOrEmpty(v) ? null : v.Length > max ? v[..max] : v;
    }
}
