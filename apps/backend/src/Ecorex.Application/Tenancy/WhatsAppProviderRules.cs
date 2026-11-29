using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Reglas por proveedor de linea de WhatsApp, centralizadas (ADR-0215). Antes cada consumidor repetia
/// <c>p is YCloud or Cloud</c>; con Gupshup esa lista crece y un sitio olvidado dejaba a la linea nueva
/// mandando texto libre en frio (Meta lo rechaza fuera de la ventana de 24h).
/// </summary>
public static class WhatsAppProviderRules
{
    /// <summary>Linea por la API OFICIAL de Meta (directo o via BSP): aplica la ventana de 24h y el primer
    /// contacto en frio exige una plantilla HSM APROBADA. Evolution/Emulator no tienen esas reglas.</summary>
    public static bool IsMetaLine(WhatsAppProvider? provider) =>
        provider is WhatsAppProvider.Cloud or WhatsAppProvider.YCloud or WhatsAppProvider.Gupshup;

    /// <summary>BSP con plantillas gestionadas por API (importar / sincronizar estado): YCloud y Gupshup.</summary>
    public static bool IsBsp(WhatsAppProvider? provider) =>
        provider is WhatsAppProvider.YCloud or WhatsAppProvider.Gupshup;

    /// <summary>Etiqueta corta para mensajes y la UI.</summary>
    public static string Label(WhatsAppProvider? provider) => provider switch
    {
        WhatsAppProvider.Cloud => "Meta Cloud",
        WhatsAppProvider.YCloud => "YCloud",
        WhatsAppProvider.Gupshup => "Gupshup",
        WhatsAppProvider.Emulator => "Emulador",
        WhatsAppProvider.Evolution => "Evolution",
        _ => "WhatsApp"
    };
}
