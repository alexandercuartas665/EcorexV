using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// App de TikTok de la PLATAFORMA (ADR-0229) para el boton "Conectar con TikTok" del Estudio de contenido.
/// GLOBAL y singleton, la configura el Super Admin. El Client Secret se guarda cifrado (ISecretProtector), nunca
/// se expone ni se loggea; sirve para canjear el codigo OAuth y renovar los tokens de las cuentas conectadas.
/// </summary>
public class TikTokAppConfig : BaseEntity
{
    /// <summary>Client Key de la app de TikTok. No es secreto.</summary>
    public string? ClientKey { get; set; }

    /// <summary>Client Secret cifrado en reposo.</summary>
    public string? ClientSecretEncrypted { get; set; }

    /// <summary>
    /// La app ya paso la auditoria de TikTok. Mientras no, TikTok solo deja publicar en privado (SELF_ONLY) y la
    /// pantalla de publicacion lo advierte.
    /// </summary>
    public bool Auditada { get; set; }

    /// <summary>Si el boton "Conectar con TikTok" esta habilitado para las empresas.</summary>
    public bool IsEnabled { get; set; }
}
