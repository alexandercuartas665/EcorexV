using System.Text.Json;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>
/// ADR-0276: lee el objeto <c>referral</c> que Meta Cloud (<c>messages[].referral</c>) y YCloud
/// (<c>whatsappInboundMessage.referral</c>) adjuntan al mensaje entrante cuando el cliente escribio desde un anuncio
/// "Clic a WhatsApp". Documentado en snake_case: <c>source_id</c> (id del anuncio), <c>source_type</c> ("ad" o
/// "post"), <c>source_url</c>, <c>headline</c>, <c>body</c>, <c>ctwa_clid</c>. Se aceptan tambien los nombres en
/// camelCase por tolerancia. Solo cuenta como anuncio si <c>source_type</c> es "ad" (o no viene y hay id); una
/// publicacion organica ("post") no marca origen. Nunca lanza: un dato raro devuelve (null, null) y el mensaje del
/// cliente entra igual.
/// </summary>
public static class WhatsAppReferral
{
    /// <summary>(id del anuncio, titulo) o (null, null) si el mensaje no viene de un anuncio.</summary>
    public static (string? Id, string? Titulo) Leer(JsonElement mensaje)
    {
        try
        {
            if (mensaje.ValueKind != JsonValueKind.Object
                || !mensaje.TryGetProperty("referral", out var r) || r.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }
            var tipo = Texto(r, "source_type") ?? Texto(r, "sourceType");
            if (tipo is not null && !string.Equals(tipo, "ad", StringComparison.OrdinalIgnoreCase)) { return (null, null); }
            var id = Texto(r, "source_id") ?? Texto(r, "sourceId");
            if (id is null && tipo is null) { return (null, null); }
            var titulo = Texto(r, "headline") ?? Texto(r, "body");
            return (id ?? "anuncio", titulo);
        }
        catch (InvalidOperationException)
        {
            // Texto con medio emoji suelto u otra rareza: se ignora el origen, el mensaje sigue.
            return (null, null);
        }
    }

    private static string? Texto(JsonElement e, string campo)
    {
        if (!e.TryGetProperty(campo, out var v)) { return null; }
        var s = v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            _ => null
        };
        return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}
