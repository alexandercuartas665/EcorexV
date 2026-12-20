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

    /// <summary>
    /// ADR-0255: la app es de TikTok API for Business (business-api.tiktok.com, cuentas de empresa) y no de TikTok for
    /// Developers. Cambia el canje del acceso, el perfil, la publicacion y el estado. ClientKey = App ID y
    /// ClientSecret = Secret de esa app. Al cambiarlo, las cuentas conectadas deben reconectarse.
    /// </summary>
    public bool ApiNegocios { get; set; }

    /// <summary>
    /// ADR-0255: prefijo de URL de los medios (https://dominio/mk/) registrado en TikTok API for Business para que
    /// TikTok acepte descargar videos y fotos de ECOREX. Null = aun no se registra.
    /// </summary>
    public string? PropiedadUrl { get; set; }

    /// <summary>Nombre del archivo de firma que TikTok pide servir bajo el prefijo (no es secreto: es publico).</summary>
    public string? PropiedadArchivo { get; set; }

    /// <summary>Contenido del archivo de firma (no es secreto: TikTok lo lee publicamente).</summary>
    public string? PropiedadFirma { get; set; }

    /// <summary>TikTok confirmo la propiedad del prefijo (property_status = 1).</summary>
    public bool PropiedadVerificada { get; set; }
}
