using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// App de Meta de la PLATAFORMA (ADR-0227) para el boton "Conectar con Facebook" del Estudio de contenido.
/// GLOBAL y singleton, la configura el Super Admin. El App Secret se guarda cifrado (ISecretProtector), nunca se
/// expone ni se loggea; tambien firma el appsecret_proof de las llamadas a la Graph API de las paginas conectadas
/// por OAuth.
/// </summary>
public class MetaAppConfig : BaseEntity
{
    /// <summary>App ID de Meta (numerico). No es secreto.</summary>
    public string? AppId { get; set; }

    /// <summary>App Secret cifrado en reposo.</summary>
    public string? AppSecretEncrypted { get; set; }

    /// <summary>config_id de Facebook Login for Business. Vacio = se piden los permisos con scope.</summary>
    public string? LoginConfigId { get; set; }

    /// <summary>Version de la Graph API (ej. "v27.0").</summary>
    public string GraphVersion { get; set; } = "v27.0";

    /// <summary>Si el boton "Conectar con Facebook" esta habilitado para las empresas.</summary>
    public bool IsEnabled { get; set; }
}
