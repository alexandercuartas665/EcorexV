using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Platform;

/// <summary>Operador de plataforma con el que se ejecuta una llamada a /api/platform (ADR-0213).</summary>
/// <param name="PlatformUserId">Dueno del token: actor de toda la auditoria.</param>
/// <param name="DisplayName">Nombre para la bitacora (se le agrega "(via API de plataforma)").</param>
/// <param name="TokenId">Token usado.</param>
public sealed record PlatformActor(Guid PlatformUserId, string DisplayName, Guid TokenId);

/// <summary>Metadatos de un token de plataforma (nunca el valor).</summary>
public sealed record PlatformTokenDto(
    Guid Id, string Name, string Scope, Guid PlatformUserId, string? OwnerName, DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt, DateTimeOffset? RevokedAt)
{
    public bool IsActive => RevokedAt is null;
}

/// <summary>Resultado de emitir: el valor EN CLARO viaja solo aqui, una unica vez.</summary>
public sealed record IssuedPlatformToken(PlatformTokenDto Token, string PlainToken);

/// <summary>
/// Tokens de la API de PLATAFORMA (ADR-0213): los emite un operador de plataforma desde el Super Admin para que un
/// script o una IA publique cerebros plantilla y suba maquetas a una empresa sin abrir la consola. Solo se guarda el
/// hash SHA-256. Es metadato de plataforma (sin tenant). Emitir y revocar se AUDITAN.
/// </summary>
public interface IPlatformApiTokenService
{
    /// <summary>Todos los tokens de plataforma (activos y revocados), mas recientes primero.</summary>
    Task<IReadOnlyList<PlatformTokenDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Emite un token para el operador. Devuelve el valor en claro UNA sola vez.</summary>
    Task<IssuedPlatformToken> IssueAsync(Guid platformUserId, string name, string scope = PlatformApiToken.ScopePlatformPublish,
        CancellationToken ct = default);

    /// <summary>Revoca un token (idempotente). false si no existe.</summary>
    Task<bool> RevokeAsync(Guid tokenId, Guid actorPlatformUserId, CancellationToken ct = default);

    /// <summary>
    /// Resuelve un Bearer en claro a su operador. Exige token activo, del alcance pedido, y un PlatformUser ACTIVO con
    /// rol de plataforma (igual que la policy PlatformOperator). Marca LastUsedAt. null = no autorizado (401).
    /// </summary>
    Task<PlatformActor?> ResolveAsync(string plainToken, string scope, CancellationToken ct = default);
}

public sealed class PlatformApiTokenService : IPlatformApiTokenService
{
    /// <summary>Tope de tokens de plataforma activos por operador (evita llaves olvidadas).</summary>
    public const int MaxActivePerUser = 10;

    private const string AuditReason = "platform-token";

    private readonly IApplicationDbContext _db;
    private readonly IAuditWriter _audit;

    public PlatformApiTokenService(IApplicationDbContext db, IAuditWriter audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PlatformTokenDto>> ListAsync(CancellationToken ct = default)
    {
        var rows = await _db.PlatformApiTokens.AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                T = t,
                Owner = t.PlatformUser != null ? (t.PlatformUser.DisplayName ?? t.PlatformUser.Email) : null
            })
            .ToListAsync(ct);
        return rows.Select(r => ToDto(r.T, r.Owner)).ToList();
    }

    public async Task<IssuedPlatformToken> IssueAsync(Guid platformUserId, string name, string scope = PlatformApiToken.ScopePlatformPublish,
        CancellationToken ct = default)
    {
        if (scope != PlatformApiToken.ScopePlatformPublish)
        {
            throw new InvalidOperationException("Alcance de token de plataforma no permitido.");
        }
        var clean = (name ?? string.Empty).Trim();
        if (clean.Length == 0) { clean = "API de plataforma"; }
        if (clean.Length > 150) { clean = clean[..150]; }

        var user = await _db.PlatformUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == platformUserId, ct)
            ?? throw new InvalidOperationException("Usuario de plataforma no encontrado.");
        if (user.Status != PlatformUserStatus.Active || user.PlatformRole is null)
        {
            throw new InvalidOperationException("Solo un operador de plataforma activo puede emitir tokens de plataforma.");
        }

        var active = await _db.PlatformApiTokens.CountAsync(t => t.PlatformUserId == platformUserId && t.RevokedAt == null, ct);
        if (active >= MaxActivePerUser)
        {
            throw new InvalidOperationException($"Ya tienes {MaxActivePerUser} tokens de plataforma activos. Revoca alguno antes de crear otro.");
        }

        var plain = ApiTokenHasher.Generate();
        var entity = new PlatformApiToken
        {
            PlatformUserId = platformUserId,
            Name = clean,
            TokenHash = ApiTokenHasher.Hash(plain),
            Scope = scope
        };
        _db.PlatformApiTokens.Add(entity);
        _audit.Write(platformUserId, "platform.token.issue", nameof(PlatformApiToken), entity.Id,
            previousValue: null, newValue: new { entity.Name, entity.Scope }, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return new IssuedPlatformToken(ToDto(entity, user.DisplayName ?? user.Email), plain);
    }

    public async Task<bool> RevokeAsync(Guid tokenId, Guid actorPlatformUserId, CancellationToken ct = default)
    {
        var tok = await _db.PlatformApiTokens.FirstOrDefaultAsync(t => t.Id == tokenId, ct);
        if (tok is null) { return false; }
        if (tok.RevokedAt is null)
        {
            tok.RevokedAt = DateTimeOffset.UtcNow;
            _audit.Write(actorPlatformUserId, "platform.token.revoke", nameof(PlatformApiToken), tok.Id,
                previousValue: null, newValue: new { tok.Name, dueno = tok.PlatformUserId }, reason: AuditReason);
            await _db.SaveChangesAsync(ct);
        }
        return true;
    }

    public async Task<PlatformActor?> ResolveAsync(string plainToken, string scope, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(plainToken)) { return null; }
        var hash = ApiTokenHasher.Hash(plainToken.Trim());

        var tok = await _db.PlatformApiTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null && t.Scope == scope, ct);
        if (tok is null) { return null; }

        var user = await _db.PlatformUsers.AsNoTracking()
            .Where(u => u.Id == tok.PlatformUserId)
            .Select(u => new { u.Status, u.PlatformRole, u.DisplayName, u.Email })
            .FirstOrDefaultAsync(ct);
        // Igual que la policy PlatformOperator (claim platform_role): sin rol de plataforma o inactivo -> no resuelve.
        if (user is null || user.Status != PlatformUserStatus.Active || user.PlatformRole is null) { return null; }

        tok.LastUsedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var display = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName!;
        return new PlatformActor(tok.PlatformUserId, display, tok.Id);
    }

    private static PlatformTokenDto ToDto(PlatformApiToken t, string? owner)
        => new(t.Id, t.Name, t.Scope, t.PlatformUserId, owner, t.CreatedAt, t.LastUsedAt, t.RevokedAt);
}
