using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

public sealed record TenantUserDto(
    Guid Id,
    Guid PlatformUserId,
    string Email,
    TenantRole TenantRole,
    PlatformUserStatus Status,
    // Ola 3 UI (cambio aditivo): nombre legible para los dropdowns de asignado.
    // Sale de PlatformUser.DisplayName; si el usuario no lo tiene configurado queda
    // null y la UI deriva un nombre de la parte local del email (capitalizada).
    string? DisplayName = null,
    // Telefono de contacto del usuario/asesor (TenantUser.Phone). Lo usan las
    // notificaciones de WhatsApp (aviso de tarea asignada / alerta de cierre).
    string? Phone = null,
    // ADR-0270: portal al que esta limitado (null = interno) y ultimo dia con acceso, en la hora de la empresa.
    string? ExternalPortal = null,
    DateOnly? AccessLastDay = null);

public sealed record InviteTenantUserRequest(
    string Email,
    TenantRole Role,
    string? Password = null,
    string? DisplayName = null,
    string? Phone = null,
    // ADR-0270: con portal el usuario nace externo, sin pasar por un momento con acceso interno.
    string? ExternalPortal = null,
    DateOnly? AccessLastDay = null);

public sealed record ChangeTenantUserRoleRequest(TenantRole Role);

public sealed record ChangeTenantUserStatusRequest(PlatformUserStatus Status);
