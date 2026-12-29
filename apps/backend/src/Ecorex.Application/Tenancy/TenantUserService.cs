using Ecorex.Application.Auth;
using Ecorex.Application.Common;
using Ecorex.Application.Common.Auth;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

public sealed class TenantUserService : ITenantUserService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditWriter _audit;
    private readonly ExternalPortalRegistry _portals;

    public TenantUserService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        IPasswordHasher passwordHasher,
        IAuditWriter audit,
        ExternalPortalRegistry portals)
    {
        _db = db;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
        _audit = audit;
        _portals = portals;
    }

    // Lista de los selectores de responsable: sin usuarios externos (ADR-0270), que no atienden tareas de la empresa.
    public async Task<IReadOnlyList<TenantUserDto>> ListAsync(CancellationToken cancellationToken = default) =>
        (await ListAsync(includeRemoved: false, cancellationToken)).Where(u => u.ExternalPortal is null).ToList();

    public async Task<string?> ResolveDisplayNameAsync(Guid platformUserId, CancellationToken cancellationToken = default)
        => await _db.PlatformUsers.AsNoTracking().IgnoreQueryFilters()
            .Where(u => u.Id == platformUserId)
            .Select(u => u.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Guid?> ResolveTenantUserIdAsync(Guid platformUserId, CancellationToken cancellationToken = default)
    {
        if (platformUserId == Guid.Empty) { return null; }
        // Filtro global: solo resuelve el TenantUser del tenant activo (aislamiento por construccion).
        var id = await _db.TenantUsers.AsNoTracking()
            .Where(tu => tu.PlatformUserId == platformUserId)
            .Select(tu => (Guid?)tu.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return id;
    }

    public async Task<IReadOnlyList<TenantUserDto>> ListAsync(bool includeRemoved, CancellationToken cancellationToken = default)
    {
        // El filtro global del DbContext limita por el tenant del contexto.
        // DisplayName viene del PlatformUser (join aditivo, ola 3): los dropdowns de
        // asignado muestran el nombre legible en vez del email.
        var query = _db.TenantUsers.AsNoTracking();
        if (!includeRemoved)
        {
            // Baja logica: un usuario eliminado no debe aparecer en ningun selector de asignacion.
            query = query.Where(u => u.Status != PlatformUserStatus.Removed);
        }

        var rows = await query
            .OrderBy(u => u.Email)
            .Join(_db.PlatformUsers.AsNoTracking(),
                tu => tu.PlatformUserId, pu => pu.Id,
                (tu, pu) => new { User = tu, pu.DisplayName })
            .ToListAsync(cancellationToken);
        var zone = rows.Any(r => r.User.AccessExpiresAt is not null) ? await TenantZoneAsync(cancellationToken) : null;
        return rows.Select(r => Map(r.User, r.DisplayName, zone)).ToList();
    }

    public async Task<TenantUserDto?> InviteAsync(InviteTenantUserRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return null;
        }

        await RequireAdminForAsync(request.Role, request.Role, actorUserId, cancellationToken);
        if (request.ExternalPortal is not null)
        {
            await RequireAdminAsync(actorUserId, cancellationToken);
            RequirePortal(request.ExternalPortal);
            if (TenantRoleKind.IsAdmin(request.Role)) { throw new TenantUserDeniedException(ExternalAdminError); }
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var platformUser = await _db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (platformUser is null)
        {
            platformUser = new PlatformUser
            {
                Email = email,
                DisplayName = request.DisplayName?.Trim(),
                EmailVerified = false,
                AuthProvider = "local",
                Status = string.IsNullOrEmpty(request.Password) ? PlatformUserStatus.Invited : PlatformUserStatus.Active,
                PasswordHash = string.IsNullOrEmpty(request.Password) ? null : _passwordHasher.Hash(request.Password)
            };
            _db.PlatformUsers.Add(platformUser);
        }

        // Filtro global: solo ve miembros del tenant activo.
        var alreadyMember = await _db.TenantUsers.AnyAsync(tu => tu.PlatformUserId == platformUser.Id, cancellationToken);
        if (alreadyMember)
        {
            return null;
        }

        var tenantUser = new TenantUser
        {
            TenantId = tenantId,
            PlatformUserId = platformUser.Id,
            Email = email,
            TenantRole = request.Role,
            Status = PlatformUserStatus.Active,
            Phone = NormalizePhone(request.Phone),
            ExternalPortal = request.ExternalPortal
        };
        TimeZoneInfo? zone = null;
        if (request.ExternalPortal is not null)
        {
            if (platformUser.PlatformRole is not null) { throw new TenantUserDeniedException(ExternalOperatorError); }
            if (request.AccessLastDay is DateOnly lastDay)
            {
                zone = await TenantZoneAsync(cancellationToken);
                tenantUser.AccessExpiresAt = ExternalAccessRules.ExpiryFor(lastDay, zone);
            }
        }
        _db.TenantUsers.Add(tenantUser);

        _audit.Write(actorUserId, "tenant-user.invite", nameof(TenantUser), tenantUser.Id,
            previousValue: null,
            newValue: new { email, request.Role, request.ExternalPortal, request.AccessLastDay },
            tenantId: tenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return Map(tenantUser, zone: zone);
    }

    public async Task<TenantUserDto?> SetExternalAccessAsync(Guid tenantUserId, string? portalKey, DateOnly? lastDay, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(actorUserId, cancellationToken);
        var tenantUser = await _db.TenantUsers.Include(tu => tu.PlatformUser)
            .FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (tenantUser is null) { return null; }

        if (portalKey is not null)
        {
            // Un portal que dejo de existir se puede conservar (no da acceso), pero no elegir de nuevo.
            if (portalKey != tenantUser.ExternalPortal) { RequirePortal(portalKey); }
            if (TenantRoleKind.IsAdmin(tenantUser.TenantRole)) { throw new TenantUserDeniedException(ExternalAdminError); }
            if (tenantUser.PlatformUser?.PlatformRole is not null) { throw new TenantUserDeniedException(ExternalOperatorError); }
        }

        var zone = await TenantZoneAsync(cancellationToken);
        DateTimeOffset? expiresAt = portalKey is not null && lastDay is DateOnly day ? ExternalAccessRules.ExpiryFor(day, zone) : null;
        if (tenantUser.ExternalPortal != portalKey || tenantUser.AccessExpiresAt != expiresAt)
        {
            _audit.Write(actorUserId, "tenant-user.set-external-access", nameof(TenantUser), tenantUser.Id,
                previousValue: new { tenantUser.ExternalPortal, tenantUser.AccessExpiresAt },
                newValue: new { ExternalPortal = portalKey, AccessExpiresAt = expiresAt },
                tenantId: tenantUser.TenantId);
            tenantUser.ExternalPortal = portalKey;
            tenantUser.AccessExpiresAt = expiresAt;
            await _db.SaveChangesAsync(cancellationToken);
        }
        return Map(tenantUser, tenantUser.PlatformUser?.DisplayName, zone);
    }

    public async Task<TenantUserDto?> ChangeRoleAsync(Guid tenantUserId, TenantRole role, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var tenantUser = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (tenantUser is null)
        {
            return null;
        }

        var previous = tenantUser.TenantRole;
        if (previous != role)
        {
            if (tenantUser.ExternalPortal is not null && TenantRoleKind.IsAdmin(role)) { throw new TenantUserDeniedException(ExternalAdminError); }
            await RequireAdminForAsync(previous, role, actorUserId, cancellationToken);
            tenantUser.TenantRole = role;
            _audit.Write(actorUserId, "tenant-user.change-role", nameof(TenantUser), tenantUser.Id,
                previousValue: new { Role = previous },
                newValue: new { Role = role },
                tenantId: tenantUser.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(tenantUser);
    }

    public async Task<TenantUserDto?> SetStatusAsync(Guid tenantUserId, PlatformUserStatus status, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var tenantUser = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (tenantUser is null)
        {
            return null;
        }

        var previous = tenantUser.Status;
        if (previous != status)
        {
            await RequireAdminForAsync(tenantUser.TenantRole, tenantUser.TenantRole, actorUserId, cancellationToken);
            tenantUser.Status = status;
            _audit.Write(actorUserId, "tenant-user.set-status", nameof(TenantUser), tenantUser.Id,
                previousValue: new { Status = previous },
                newValue: new { Status = status },
                tenantId: tenantUser.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(tenantUser);
    }

    public async Task<TenantUserDto?> ResetPasswordAsync(Guid tenantUserId, string newPassword, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            throw new ArgumentException("La clave debe tener al menos 6 caracteres.", nameof(newPassword));
        }

        // Filtro global: solo alcanza usuarios del tenant activo.
        var tenantUser = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (tenantUser is null)
        {
            return null;
        }

        var platformUser = await _db.PlatformUsers.FirstOrDefaultAsync(pu => pu.Id == tenantUser.PlatformUserId, cancellationToken);
        if (platformUser is null)
        {
            return null;
        }

        await RequireAdminForAsync(tenantUser.TenantRole, tenantUser.TenantRole, actorUserId, cancellationToken);
        if (await SharedIdentity.IsSharedAsync(_db, platformUser.Id, tenantUser.TenantId, cancellationToken))
        {
            throw new TenantUserDeniedException(
                "Esta cuenta no es solo de tu empresa. La persona debe cambiar su clave con \"Recuperar contrasena\" en el inicio de sesion.");
        }

        platformUser.PasswordHash = _passwordHasher.Hash(newPassword);
        // Un usuario invitado que ya recibe clave del admin queda activo (puede iniciar sesion).
        var reactivated = false;
        if (platformUser.Status == PlatformUserStatus.Invited)
        {
            platformUser.Status = PlatformUserStatus.Active;
            reactivated = true;
        }
        if (tenantUser.Status == PlatformUserStatus.Invited)
        {
            tenantUser.Status = PlatformUserStatus.Active;
            reactivated = true;
        }

        // Auditoria SIN la clave (solo el hecho y si reactivo la cuenta).
        _audit.Write(actorUserId, "tenant-user.reset-password", nameof(TenantUser), tenantUser.Id,
            previousValue: null,
            newValue: new { Reactivated = reactivated },
            tenantId: tenantUser.TenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return Map(tenantUser, platformUser.DisplayName);
    }

    public async Task<TenantUserDto?> UpdateProfileAsync(Guid tenantUserId, string? displayName, string? phone, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var tenantUser = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (tenantUser is null)
        {
            return null;
        }

        var platformUser = await _db.PlatformUsers.FirstOrDefaultAsync(pu => pu.Id == tenantUser.PlatformUserId, cancellationToken);
        if (platformUser is null)
        {
            return null;
        }

        var normalized = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        var normalizedPhone = NormalizePhone(phone);
        var previousName = platformUser.DisplayName;
        var previousPhone = tenantUser.Phone;
        var changed = false;

        if (previousName != normalized)
        {
            platformUser.DisplayName = normalized;
            changed = true;
        }
        if (previousPhone != normalizedPhone)
        {
            tenantUser.Phone = normalizedPhone;
            changed = true;
        }

        if (changed)
        {
            _audit.Write(actorUserId, "tenant-user.update-profile", nameof(TenantUser), tenantUser.Id,
                previousValue: new { DisplayName = previousName, Phone = previousPhone },
                newValue: new { DisplayName = normalized, Phone = normalizedPhone },
                tenantId: tenantUser.TenantId);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(tenantUser, normalized);
    }

    public async Task<(bool Ok, string? Error)> RemoveAsync(Guid tenantUserId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var (actor, roleError) = await ResolveAdminActorAsync(actorUserId, cancellationToken);
        if (actor is null) { return (false, roleError); }

        // Filtro global: solo alcanza usuarios del tenant activo.
        var target = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (target is null) { return (false, "El usuario no pertenece a esta empresa."); }

        // Salvaguarda 1: nadie se elimina a si mismo (se quedaria operando con una cuenta dada de baja).
        if (target.Id == actor.Id || target.PlatformUserId == actor.PlatformUserId)
        {
            return (false, "No puedes eliminarte a ti mismo.");
        }

        if (target.Status == PlatformUserStatus.Removed)
        {
            return (false, "El usuario ya estaba eliminado.");
        }

        // Salvaguarda 2: la empresa no puede quedarse sin quien la administre.
        if (target.TenantRole is TenantRole.Owner or TenantRole.Admin)
        {
            var targetId = target.Id;
            var otherAdmins = await _db.TenantUsers.CountAsync(tu =>
                tu.Id != targetId
                && (tu.TenantRole == TenantRole.Owner || tu.TenantRole == TenantRole.Admin)
                && tu.Status == PlatformUserStatus.Active,
                cancellationToken);
            if (otherAdmins == 0)
            {
                return (false, "No se puede eliminar al ultimo propietario/administrador activo de la empresa.");
            }
        }

        var previous = target.Status;
        // Baja LOGICA: la fila sobrevive porque de ella cuelgan tareas, notas y auditoria.
        target.Status = PlatformUserStatus.Removed;
        // Una invitacion pendiente de un usuario eliminado no debe poder canjearse.
        target.InvitationToken = null;
        target.InvitationExpiresAt = null;

        _audit.Write(actorUserId, "tenant-user.remove", nameof(TenantUser), target.Id,
            previousValue: new { Status = previous, target.Email, target.TenantRole },
            newValue: new { Status = PlatformUserStatus.Removed },
            tenantId: target.TenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> RestoreAsync(Guid tenantUserId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var (actor, roleError) = await ResolveAdminActorAsync(actorUserId, cancellationToken);
        if (actor is null) { return (false, roleError); }

        var target = await _db.TenantUsers.FirstOrDefaultAsync(tu => tu.Id == tenantUserId, cancellationToken);
        if (target is null) { return (false, "El usuario no pertenece a esta empresa."); }
        if (target.Status != PlatformUserStatus.Removed) { return (false, "El usuario no esta eliminado."); }

        target.Status = PlatformUserStatus.Active;

        _audit.Write(actorUserId, "tenant-user.restore", nameof(TenantUser), target.Id,
            previousValue: new { Status = PlatformUserStatus.Removed },
            newValue: new { Status = PlatformUserStatus.Active },
            tenantId: target.TenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    /// <summary>
    /// Candado de rol en el SERVIDOR: la baja de usuarios solo la puede ejecutar un Owner/Admin
    /// del tenant activo. La UI tambien oculta la accion, pero eso es cosmetico; aqui esta el
    /// permiso real (defensa en profundidad, mismo patron que LeadService.PurgeArchivedHistory).
    /// </summary>
    private async Task<(TenantUser? Actor, string? Error)> ResolveAdminActorAsync(Guid actorUserId, CancellationToken cancellationToken)
    {
        // El actor se identifica por su PlatformUserId; se prefiere el del contexto de ejecucion.
        var platformUserId = _tenantContext.UserId ?? actorUserId;
        if (platformUserId == Guid.Empty) { return (null, "No hay un usuario autenticado."); }

        var actor = await _db.TenantUsers.AsNoTracking()
            .FirstOrDefaultAsync(tu => tu.PlatformUserId == platformUserId, cancellationToken);
        if (actor is null || actor.TenantRole is not (TenantRole.Owner or TenantRole.Admin))
        {
            return (null, "Solo un administrador de la empresa puede eliminar usuarios.");
        }

        return (actor, null);
    }

    /// <summary>
    /// Candado en el SERVIDOR: dar o quitar el rol de administrador, y tocar la clave o el estado de un
    /// administrador, exige que quien opera sea Owner/Admin de la empresa u operador de plataforma.
    /// </summary>
    private async Task RequireAdminForAsync(TenantRole current, TenantRole next, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (!TenantRoleKind.IsAdmin(current) && !TenantRoleKind.IsAdmin(next)) { return; }
        await RequireAdminAsync(actorUserId, cancellationToken);
    }

    private async Task RequireAdminAsync(Guid actorUserId, CancellationToken cancellationToken)
    {
        var platformUserId = _tenantContext.UserId ?? actorUserId;
        var allowed = platformUserId != Guid.Empty
            && (await _db.TenantUsers.AsNoTracking().AnyAsync(tu => tu.PlatformUserId == platformUserId
                    && tu.Status == PlatformUserStatus.Active
                    && (tu.TenantRole == TenantRole.Owner || tu.TenantRole == TenantRole.Admin), cancellationToken)
                || await _db.PlatformUsers.AsNoTracking().AnyAsync(p => p.Id == platformUserId
                    && p.Status == PlatformUserStatus.Active && p.PlatformRole != null, cancellationToken));
        if (!allowed)
        {
            throw new TenantUserDeniedException("Solo un administrador de la empresa puede hacer este cambio.");
        }
    }

    private const string ExternalAdminError = "Un administrador no puede ser usuario externo. Primero cambiale el rol.";
    private const string ExternalOperatorError = "Un operador de la plataforma no puede ser usuario externo.";

    private void RequirePortal(string key)
    {
        if (_portals.Find(key) is null) { throw new TenantUserDeniedException("Ese portal externo no existe."); }
    }

    private async Task<TimeZoneInfo> TenantZoneAsync(CancellationToken cancellationToken)
    {
        var id = _tenantContext.TenantId is Guid tenantId
            ? await _db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(cancellationToken)
            : null;
        try { return TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(id) ? "America/Bogota" : id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT");
        }
    }

    private static TenantUserDto Map(TenantUser u, string? displayName = null, TimeZoneInfo? zone = null) =>
        new(u.Id, u.PlatformUserId, u.Email, u.TenantRole, u.Status, displayName, u.Phone, u.ExternalPortal,
            u.AccessExpiresAt is DateTimeOffset end && zone is not null ? ExternalAccessRules.LastDayOf(end, zone) : null);

    /// <summary>
    /// Limpia el telefono para WhatsApp: recorta y descarta separadores comunes (espacios, guiones,
    /// parentesis, puntos), conservando un '+' inicial si lo trae. No antepone indicativo: el envio
    /// lo canoniza a MSISDN. Vacio -> null (el campo es opcional).
    /// </summary>
    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) { return null; }
        var trimmed = phone.Trim();
        var hasPlus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) { return null; }
        return hasPlus ? "+" + digits : digits;
    }
}
