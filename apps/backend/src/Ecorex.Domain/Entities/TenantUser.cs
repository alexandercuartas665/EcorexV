using Ecorex.Domain.Common;
using Ecorex.Domain.Enums;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Vinculo entre un PlatformUser y un tenant, con rol interno. Entidad TENANT-SCOPED:
/// recibe filtro global de consulta por TenantId.
/// </summary>
public class TenantUser : TenantEntity
{
    public Guid PlatformUserId { get; set; }
    public PlatformUser? PlatformUser { get; set; }

    public string Email { get; set; } = null!;
    public TenantRole TenantRole { get; set; } = TenantRole.Advisor;
    public PlatformUserStatus Status { get; set; } = PlatformUserStatus.Active;

    /// <summary>Codigo o documento del asesor/vendedor dentro de este tenant (maestro de vendedores 000124). Opcional.</summary>
    public string? DocumentCode { get; set; }

    /// <summary>Telefono de contacto del asesor/vendedor. Opcional.</summary>
    public string? Phone { get; set; }

    /// <summary>Firma de correo del usuario (HTML corto, editable en Mi cuenta). Alimenta la variable
    /// {firma} de las plantillas de correo cuando este usuario es el asesor del contacto (ADR-0175).</summary>
    public string? FirmaHtml { get; set; }

    /// <summary>Alcance de leads del asesor (los admin/owner/supervisor ven todo por rol).</summary>
    public LeadVisibility LeadVisibility { get; set; } = LeadVisibility.OwnOnly;

    /// <summary>
    /// Vista del menu configurable asignada a este usuario (Ola 1 del menu por perfil).
    /// Null = usa la vista IsDefault del tenant. FK NO ACTION (no arrastra al usuario por cascada).
    /// </summary>
    public Guid? MenuViewId { get; set; }
    public MenuView? MenuView { get; set; }

    /// <summary>
    /// Rol de permisos (Ola B1) asignado a este usuario. Null = sin rol de permisos finos; el
    /// enforcement (Ola B2) igual permite todo a Owner/Admin por su TenantRole. FK NO ACTION
    /// (borrar un rol no arrastra al usuario; la app bloquea el borrado si tiene usuarios).
    /// Distinto de <see cref="TenantRole"/> (poder organico): ver ADR-0032.
    /// </summary>
    public Guid? RolId { get; set; }
    public Rol? Rol { get; set; }

    /// <summary>
    /// Clave del portal al que esta limitado este usuario (ADR-0270). Null = interno. Si tiene valor es externo: no
    /// tiene permisos de modulos y solo puede consultar las rutas de ese portal.
    /// </summary>
    public string? ExternalPortal { get; set; }

    /// <summary>Desde este instante el usuario ya no puede entrar a esta empresa. Null = sin vencimiento.</summary>
    public DateTimeOffset? AccessExpiresAt { get; set; }

    /// <summary>Token de invitacion para que el asesor complete su registro (clave + foto). Null si ya activo.</summary>
    public string? InvitationToken { get; set; }
    public DateTimeOffset? InvitationExpiresAt { get; set; }
}
