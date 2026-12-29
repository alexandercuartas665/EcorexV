using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Gestion de usuarios dentro del tenant activo (modulo 1.2). Todas las operaciones quedan
/// acotadas al tenant del contexto (filtro global de consulta + estampado en alta).
/// </summary>
public interface ITenantUserService
{
    /// <summary>Usuarios vigentes del tenant (excluye los eliminados logicamente).</summary>
    Task<IReadOnlyList<TenantUserDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Nombre COMPLETO (DisplayName del PlatformUser) por su Id, FRESCO de la BD (no del claim,
    /// que puede estar viejo). null si no existe o no tiene nombre. Lo usa el default dinamico
    /// CurrentUser del formulario para autollenar "emitido por" con el nombre real, no el login.</summary>
    Task<string?> ResolveDisplayNameAsync(Guid platformUserId, CancellationToken cancellationToken = default);

    /// <summary>TenantUser.Id del usuario del tenant activo dado su PlatformUserId (claim). null si no es
    /// miembro. Lo usa el acceso por cargo de secciones (ADR-0082) para resolver los cargos del usuario.</summary>
    Task<Guid?> ResolveTenantUserIdAsync(Guid platformUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual que <see cref="ListAsync(CancellationToken)"/> pero permite incluir los usuarios
    /// eliminados (Status = Removed). Solo la pantalla de administracion de usuarios los pide,
    /// para poder restaurarlos; los selectores de asignacion NUNCA deben verlos.
    /// </summary>
    Task<IReadOnlyList<TenantUserDto>> ListAsync(bool includeRemoved, CancellationToken cancellationToken = default);

    /// <summary>Devuelve null si no hay tenant activo o si el usuario ya es miembro del tenant. Dar, quitar o tocar
    /// un administrador exige serlo: si no, esta accion y las tres siguientes lanzan <see cref="TenantUserDeniedException"/>.</summary>
    Task<TenantUserDto?> InviteAsync(InviteTenantUserRequest request, Guid actorUserId, CancellationToken cancellationToken = default);

    Task<TenantUserDto?> ChangeRoleAsync(Guid tenantUserId, TenantRole role, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ADR-0270: limita el usuario a un portal externo registrado, o lo devuelve a interno con portal null. Solo un
    /// administrador; si no se puede, lanza <see cref="TenantUserDeniedException"/> con el motivo. El cambio llega a las
    /// sesiones abiertas en 1-2 minutos.
    /// </summary>
    Task<TenantUserDto?> SetExternalAccessAsync(Guid tenantUserId, string? portalKey, DateOnly? lastDay, Guid actorUserId, CancellationToken cancellationToken = default);

    Task<TenantUserDto?> SetStatusAsync(Guid tenantUserId, PlatformUserStatus status, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// El admin del tenant fija una clave nueva para un usuario del tenant (hashea con PBKDF2,
    /// actualiza PlatformUser.PasswordHash y, si estaba Invited, lo pasa a Active). Audita.
    /// Devuelve null si el usuario no existe en el tenant; lanza ArgumentException si la clave
    /// es vacia o tiene menos de 6 caracteres. NUNCA registra la clave en claro. Lanza
    /// <see cref="TenantUserDeniedException"/> si la cuenta es de plataforma o tambien esta en otra empresa.
    /// </summary>
    Task<TenantUserDto?> ResetPasswordAsync(Guid tenantUserId, string newPassword, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Edita el DisplayName del PlatformUser y el telefono (TenantUser.Phone) de un usuario del
    /// tenant (ambos opcionales; null o vacio los deja sin valor). El telefono alimenta las
    /// notificaciones de WhatsApp. Audita. Devuelve null si el usuario no existe en el tenant.
    /// </summary>
    Task<TenantUserDto?> UpdateProfileAsync(Guid tenantUserId, string? displayName, string? phone, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Elimina" un usuario del tenant como BAJA LOGICA (Status = Removed): no borra la fila
    /// porque de ella cuelgan tareas, notas y auditoria. Exige que quien opera sea Owner/Admin
    /// del tenant y aplica dos salvaguardas: nadie se elimina a si mismo y no se puede eliminar
    /// al ultimo propietario/administrador activo. Audita la accion.
    /// Devuelve (false, motivo) si alguna validacion falla.
    /// </summary>
    Task<(bool Ok, string? Error)> RemoveAsync(Guid tenantUserId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deshace la baja logica: devuelve el usuario a Active. Mismo candado de rol que
    /// <see cref="RemoveAsync"/>. Audita.
    /// </summary>
    Task<(bool Ok, string? Error)> RestoreAsync(Guid tenantUserId, Guid actorUserId, CancellationToken cancellationToken = default);
}
