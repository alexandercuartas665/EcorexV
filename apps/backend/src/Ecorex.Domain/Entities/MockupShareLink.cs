using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Enlace PUBLICO de una maqueta (ADR-0259): /mq/{token} abre la version ACTUAL del proyecto sin cuenta de ECOREX, con
/// clave y fecha de vencimiento. El token se busca por su hash SHA-256; ademas se guarda cifrado para poder volver a
/// copiar el enlace. La clave solo se guarda como hash: no se puede recuperar, solo cambiar.
/// </summary>
public class MockupShareLink : TenantEntity
{
    public Guid MockupProjectId { get; set; }

    public MockupProject? MockupProject { get; set; }

    /// <summary>Para quien es (solo lo ve el equipo): "Cliente VISAL", "Comite"...</summary>
    public string? Label { get; set; }

    /// <summary>SHA-256 (hex minusculas, 64) del token opaco del enlace.</summary>
    public string TokenHash { get; set; } = null!;

    /// <summary>Token cifrado (ISecretProtector), solo para que Owner/Admin vuelva a copiar el enlace.</summary>
    public string TokenProtected { get; set; } = null!;

    /// <summary>Hash PBKDF2 de la clave.</summary>
    public string PasswordHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Desactivado a mano. No se borra: queda el rastro de a quien se compartio.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Claves malas seguidas; al llegar al tope el enlace se bloquea hasta <see cref="LockedUntil"/>.</summary>
    public int FailedAttempts { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>Entradas con la clave correcta.</summary>
    public int VisitCount { get; set; }

    public DateTimeOffset? LastVisitAt { get; set; }

    public string? CreatedByName { get; set; }

    /// <summary>Quien abre el enlace puede dejar sugerencias de cambio (ADR-0262).</summary>
    public bool AllowSuggestions { get; set; }

    /// <summary>PlatformUser que activo las sugerencias: a esa persona le avisa la campana.</summary>
    public Guid? SuggestionsNotifyUserId { get; set; }
}
