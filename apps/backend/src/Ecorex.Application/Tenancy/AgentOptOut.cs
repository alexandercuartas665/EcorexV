using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Retiro voluntario (opt-out) por WhatsApp: el cliente responde BAJA y su numero entra a la lista negra del tenant
/// (ningun agente le responde ni lo reactiva, y las campanas de WhatsApp lo omiten). Reglas puras;
/// el bloqueo lo hace <see cref="ChatIngestService"/> al recibir el mensaje y la confirmacion la envia <see cref="AgentConversationService"/>.
/// </summary>
public static partial class AgentOptOut
{
    /// <summary>Nota con la que queda el numero en la lista negra (distingue el retiro de un bloqueo manual).</summary>
    public const string BlockNote = "El cliente pidio BAJA por WhatsApp";

    /// <summary>Dias durante los que responder BAJA a una campana de WhatsApp cuenta como retiro.</summary>
    public const int CampaignDays = 90;

    /// <summary>Unico mensaje que recibe el cliente despues de pedir la baja.</summary>
    public const string ConfirmationText =
        "Listo, no volverás a recibir mensajes automáticos de nuestra parte. Gracias por avisarnos.";

    private static readonly HashSet<string> Phrases = new(StringComparer.Ordinal)
    {
        "baja", "la baja", "de baja", "dar de baja", "darme de baja", "dame de baja", "deme de baja", "denme de baja",
        "quiero baja", "quiero la baja", "quiero darme de baja", "deseo darme de baja", "solicito baja", "solicito la baja"
    };

    /// <summary>
    /// True solo si el mensaje ENTERO es una peticion de baja (tolera mayusculas, tildes, signos, emojis y cortesias
    /// como "por favor" o "gracias"). Una frase que apenas contiene la palabra ("la presion esta baja") no cuenta.
    /// </summary>
    public static bool IsOptOut(string? body)
    {
        if (string.IsNullOrWhiteSpace(body) || body.Length > 80) { return false; }
        var sb = new StringBuilder(body.Length);
        foreach (var ch in body.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) { continue; }
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        var text = Courtesy().Replace(Spaces().Replace(sb.ToString(), " "), " ");
        return Phrases.Contains(Spaces().Replace(text, " ").Trim());
    }

    /// <summary>
    /// True si el texto que ENVIAMOS le ofrece al cliente la palabra BAJA (en mayusculas y como palabra suelta). Se exige
    /// para no confundir el retiro con una respuesta legitima, p. ej. la prioridad "alta, media o baja".
    /// </summary>
    public static bool OffersOptOut(string? outboundBody)
        => !string.IsNullOrEmpty(outboundBody) && OfferWord().IsMatch(outboundBody);

    [GeneratedRegex(@"\b(por favor|porfavor|porfa|muchas gracias|gracias|hola|buenos dias|buenas tardes|buenas noches|buenas)\b")]
    private static partial Regex Courtesy();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\bBAJA\b")]
    private static partial Regex OfferWord();
}
