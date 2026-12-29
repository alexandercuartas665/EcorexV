using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Auth;

/// <summary>Empresa a la que una persona puede entrar. <see cref="Portal"/> no es null si alli es externa.</summary>
public sealed record SignInMembership(Guid TenantId, string TenantName, TenantRole TenantRole, ExternalPortal? Portal);

public interface ISignInMembershipService
{
    /// <summary>Empresas con acceso vigente, la mas antigua primero. No comprueba la cuenta: eso lo hace el ingreso.</summary>
    Task<IReadOnlyList<SignInMembership>> ListAsync(Guid platformUserId, CancellationToken cancellationToken = default);
}

public sealed class SignInMembershipService(IApplicationDbContext db, ExternalPortalRegistry portals) : ISignInMembershipService
{
    public async Task<IReadOnlyList<SignInMembership>> ListAsync(Guid platformUserId, CancellationToken cancellationToken = default)
    {
        // Sin filtro global: ocurre antes de saber a que empresa entra. Solo se leen los vinculos de esta persona.
        var rows = await db.TenantUsers.IgnoreQueryFilters().AsNoTracking()
            .Where(tu => tu.PlatformUserId == platformUserId && tu.Status == PlatformUserStatus.Active)
            .Join(db.Tenants, tu => tu.TenantId, t => t.Id,
                (tu, t) => new { tu.TenantId, t.Name, tu.TenantRole, tu.ExternalPortal, tu.AccessExpiresAt, tu.CreatedAt })
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return rows
            .Where(x => ExternalAccessRules.CanEnter(x.ExternalPortal, x.AccessExpiresAt, now, portals))
            .Select(x => new SignInMembership(x.TenantId, x.Name, x.TenantRole, portals.Find(x.ExternalPortal)))
            .ToList();
    }
}
