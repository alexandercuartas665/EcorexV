using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Auth;

/// <summary>Roles vigentes de una sesion que sigue teniendo acceso.</summary>
public sealed record SessionAccess(PlatformRole? PlatformRole, TenantRole? TenantRole);

/// <summary>Vuelve a comprobar, con la sesion ya iniciada, lo mismo que exige el ingreso.</summary>
public interface ISessionAccessService
{
    /// <summary>null = la sesion ya no vale: cuenta o vinculo con la empresa suspendido, bloqueado o eliminado.</summary>
    Task<SessionAccess?> GetAsync(Guid platformUserId, Guid? tenantId, CancellationToken cancellationToken = default);
}

public sealed class SessionAccessService(IApplicationDbContext db) : ISessionAccessService
{
    public async Task<SessionAccess?> GetAsync(Guid platformUserId, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        var user = await db.PlatformUsers.AsNoTracking()
            .Where(u => u.Id == platformUserId && u.Status == PlatformUserStatus.Active)
            .Select(u => new { u.PlatformRole })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null) { return null; }
        if (tenantId is null) { return user.PlatformRole is null ? null : new SessionAccess(user.PlatformRole, null); }

        // Sin filtro global: corre antes de que haya un usuario en el contexto. La empresa sale de la propia sesion.
        var member = await db.TenantUsers.IgnoreQueryFilters().AsNoTracking()
            .Where(tu => tu.PlatformUserId == platformUserId && tu.TenantId == tenantId && tu.Status == PlatformUserStatus.Active)
            .Select(tu => new { tu.TenantRole })
            .FirstOrDefaultAsync(cancellationToken);
        return member is null ? null : new SessionAccess(user.PlatformRole, member.TenantRole);
    }
}
