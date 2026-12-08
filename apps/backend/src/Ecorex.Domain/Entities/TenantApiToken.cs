using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Token de acceso de la API REST de configuracion (FASE 1), por-tenant. Es un Bearer opaco que
/// un administrador del tenant emite desde el panel para que una sesion EXTERNA (script, WebFetch)
/// configure Contenedores/Conectores/Agentes sin la UI Blazor. El token en claro se muestra UNA
/// sola vez al emitirlo; aqui SOLO se guarda su hash SHA-256 (hex), nunca el valor. La resolucion
/// del tenant a partir del Bearer es la unica lectura cross-tenant (por hash opaco); una vez
/// resuelto, el filtro global de tenant aisla todo el trabajo. TENANT-SCOPED.
/// </summary>
public class TenantApiToken : TenantEntity, ISoftDeletable
{
    /// <summary>Nombre legible para identificar el token en el listado (ej. "script Siigo").</summary>
    public string Name { get; set; } = null!;

    /// <summary>SHA-256 (hex, 64 chars) del token en claro. UNICO: por el se resuelve el tenant.</summary>
    public string TokenHash { get; set; } = null!;

    /// <summary>
    /// Alcance del token. "admin" = API de configuracion (/api/config, ADR-0058). "mcp:tableros" = token
    /// PERSONAL del servidor MCP de tableros (ADR-0159): solo sirve en /api/mcp/tableros y actua como
    /// <see cref="TenantUserId"/>. Un token de un alcance NUNCA se acepta en la API del otro.
    /// </summary>
    public string Scope { get; set; } = ScopeAdmin;

    /// <summary>
    /// Dueno del token cuando es PERSONAL (ADR-0159). null = token de tenant (API de configuracion).
    /// Con valor, toda accion hecha con el token se ejecuta COMO ese usuario: ve solo lo que el ve
    /// (tableros restringidos, alcance "mis tareas") y la bitacora/auditoria queda a su nombre.
    /// </summary>
    public Guid? TenantUserId { get; set; }

    /// <summary>Alcance de la API de configuracion (token de tenant, emitido por Owner/Admin).</summary>
    public const string ScopeAdmin = "admin";

    /// <summary>Alcance del servidor MCP de tableros (token personal de usuario).</summary>
    public const string ScopeMcpTableros = "mcp:tableros";

    /// <summary>Alcance del servidor MCP de WhatsApp por linea Evolution (ADR-0164, token personal de usuario):
    /// solo sirve en /api/mcp/whatsapp/{lineId}. Un token de tableros no abre WhatsApp ni al reves.</summary>
    public const string ScopeMcpWhatsApp = "mcp:whatsapp";

    /// <summary>Alcance de la integracion de la maqueta (ADR-0176, token personal de usuario): solo sirve en
    /// POST /api/maqueta/solicitudes; las tarjetas caen en el tenant del usuario y quedan creadas a su nombre. Tambien abre
    /// la subida de versiones (ADR-0179) y el servidor MCP de maquetas /api/mcp/maquetas (ADR-0182).</summary>
    public const string ScopeMaqueta = "integ:maqueta";

    /// <summary>Cuando se revoco (UTC). null = activo. Un token revocado no resuelve tenant (401).</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Ultima vez que se uso con exito (UTC), para auditoria operativa.</summary>
    public DateTimeOffset? LastUsedAt { get; set; }

    // --- ISoftDeletable (Conectar IA: el usuario puede ELIMINAR de su lista un token ya revocado; la fila queda
    //     marcada y la auditoria conserva la emision/revocacion/eliminacion). Solo se elimina un token revocado. ---
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}
