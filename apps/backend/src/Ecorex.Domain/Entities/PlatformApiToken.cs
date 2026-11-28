using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Token de la API de PLATAFORMA (ADR-0213). Bearer opaco que un operador de plataforma emite desde el Super Admin
/// ("Tokens de plataforma") para que un script o una IA publique cerebros plantilla y suba maquetas a una empresa SIN
/// abrir la consola. NO es tenant-scoped (no hay TenantId ni filtro global): es metadato de plataforma, como
/// <see cref="BrainTemplate"/>. Toda accion hecha con el token se ejecuta y se AUDITA como el
/// <see cref="PlatformUserId"/> que lo emitio; si ese usuario deja de ser operador o se inactiva, el token deja de
/// resolver. El valor en claro se muestra UNA vez; aqui SOLO se guarda su hash SHA-256 (hex).
/// </summary>
public sealed class PlatformApiToken : BaseEntity
{
    /// <summary>Operador de plataforma dueno del token (el actor de la auditoria).</summary>
    public Guid PlatformUserId { get; set; }

    public PlatformUser? PlatformUser { get; set; }

    /// <summary>Nombre legible para reconocerlo en el listado (ej. "IA cerebros").</summary>
    public string Name { get; set; } = null!;

    /// <summary>SHA-256 (hex, 64 chars) del token en claro. UNICO: por el se resuelve el actor.</summary>
    public string TokenHash { get; set; } = null!;

    /// <summary>Alcance. v1 solo <see cref="ScopePlatformPublish"/>.</summary>
    public string Scope { get; set; } = ScopePlatformPublish;

    /// <summary>Cuando se revoco (UTC). null = activo. Un token revocado no resuelve (401).</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Ultima vez que se uso con exito (UTC).</summary>
    public DateTimeOffset? LastUsedAt { get; set; }

    /// <summary>
    /// Publicacion de plataforma: importar/publicar cerebros plantilla y subir maquetas a una empresa
    /// (/api/platform/...). Un token de tenant (TenantApiToken) NUNCA se acepta aqui ni al reves.
    /// </summary>
    public const string ScopePlatformPublish = "platform:publish";
}
