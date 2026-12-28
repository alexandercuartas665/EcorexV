using Ecorex.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>Accion sobre un usuario negada por seguridad. El mensaje se puede mostrar tal cual en pantalla.</summary>
public sealed class TenantUserDeniedException(string message) : Exception(message);

/// <summary>
/// La identidad (PlatformUser: correo y clave) es GLOBAL; una empresa solo administra su vinculo (TenantUser).
/// Una cuenta con rol de plataforma o vinculada a otra empresa no le pertenece a la empresa activa: su clave
/// solo la cambia su duena, desde "Mi cuenta" o "Recuperar contrasena".
/// </summary>
public static class SharedIdentity
{
    public static async Task<bool> IsSharedAsync(
        IApplicationDbContext db, Guid platformUserId, Guid tenantId, CancellationToken cancellationToken = default)
        => await db.PlatformUsers.IgnoreQueryFilters().AsNoTracking()
               .AnyAsync(p => p.Id == platformUserId && p.PlatformRole != null, cancellationToken)
           // Cuenta tambien un vinculo suspendido o eliminado: la otra empresa podria restaurarlo.
           || await db.TenantUsers.IgnoreQueryFilters().AsNoTracking()
               .AnyAsync(tu => tu.PlatformUserId == platformUserId && tu.TenantId != tenantId, cancellationToken);
}
