using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Application.Tenancy;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Audiencia de un ESTADO de WhatsApp publicado por Evolution (ADR-0219). En vez de allContacts=true se arma la lista
/// en ECOREX, porque Evolution 2.3.7 con allContacts toma TODOS los contactos con nombre, incluidos grupos (@g.us),
/// listas de difusion (@broadcast) y bots (@bot), y los envia en lotes de 10 en paralelo ignorando los errores: un
/// destino invalido puede tumbar un lote completo sin aviso. Ademas el numero PROPIO de la linea va PRIMERO: asi cae
/// en el primer lote (el unico que Evolution envia de forma sincrona) y el telefono principal recibe su propio estado,
/// que es donde WhatsApp muestra "Visto por".
/// </summary>
public static class WhatsAppStatusAudience
{
    /// <summary>
    /// Normaliza un jid de contacto a "digitos@s.whatsapp.net" o "digitos@lid" (sin sufijo de dispositivo ":NN").
    /// Null si no es una persona (grupo, difusion, bot, canal) o no tiene forma valida.
    /// </summary>
    public static string? NormalizePersonJid(string? jid)
    {
        if (string.IsNullOrWhiteSpace(jid)) { return null; }
        var j = jid.Trim().ToLowerInvariant();
        var at = j.IndexOf('@');
        if (at <= 0) { return null; }
        var user = j[..at];
        var domain = j[(at + 1)..];
        if (domain != "s.whatsapp.net" && domain != "lid") { return null; }
        var colon = user.IndexOf(':');
        if (colon >= 0) { user = user[..colon]; }
        if (user.Length < 5 || !user.All(char.IsAsciiDigit)) { return null; }
        return user + "@" + domain;
    }

    /// <summary>Lista final: el numero propio primero (si se conoce) y luego los contactos persona, sin repetidos.</summary>
    public static IReadOnlyList<string> Build(IEnumerable<string?> contactJids, string? ownerJid)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var own = NormalizePersonJid(ownerJid);
        if (own is not null && seen.Add(own)) { result.Add(own); }
        foreach (var raw in contactJids)
        {
            var j = NormalizePersonJid(raw);
            if (j is not null && seen.Add(j)) { result.Add(j); }
        }
        return result;
    }

    /// <summary>
    /// ADR-0276: numero de telefono ("+" y digitos) a partir del ownerJid de la instancia. Solo jids de telefono
    /// (@s.whatsapp.net); un @lid no es un numero y devuelve null.
    /// </summary>
    public static string? NumeroDesdeOwnerJid(string? ownerJid)
    {
        var j = NormalizePersonJid(ownerJid);
        if (j is null || !j.EndsWith("@s.whatsapp.net", StringComparison.Ordinal)) { return null; }
        var digitos = j[..j.IndexOf('@')];
        return digitos.Length is >= 8 and <= 15 ? "+" + digitos : null;
    }

    /// <summary>Numero propio de la linea (ownerJid de la instancia Evolution) o null si no se pudo leer.</summary>
    public static async Task<string?> ResolveOwnerJidAsync(IWhatsAppConnectorService connector, Guid lineId, CancellationToken ct)
    {
        var raw = await connector.EvolutionCallAsync(lineId, "GET", "/instance/fetchInstances?instanceName={instance}", null,
            requireConnected: true, cancellationToken: ct);
        if (!raw.Ok || string.IsNullOrWhiteSpace(raw.Body)) { return null; }
        try
        {
            var node = JsonNode.Parse(raw.Body);
            var first = node is JsonArray arr ? arr.FirstOrDefault() : node;
            var owner = first?["ownerJid"] ?? first?["instance"]?["owner"];
            return owner is JsonValue v && v.TryGetValue<string>(out var s) ? NormalizePersonJid(s) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Audiencia completa de la linea (para "todos los contactos"): numero propio + contactos persona de Evolution.
    /// Null si no se pudieron leer los contactos; el llamador vuelve a allContacts=true (comportamiento previo).
    /// </summary>
    public static async Task<IReadOnlyList<string>?> ResolveAllAsync(IWhatsAppConnectorService connector, Guid lineId, CancellationToken ct)
    {
        var raw = await connector.EvolutionCallAsync(lineId, "POST", "/chat/findContacts/{instance}", new { where = new { } },
            requireConnected: true, cancellationToken: ct);
        if (!raw.Ok || string.IsNullOrWhiteSpace(raw.Body)) { return null; }
        List<string?> jids;
        try
        {
            jids = (JsonNode.Parse(raw.Body) as JsonArray ?? new JsonArray())
                .Select(c => (c?["remoteJid"] ?? c?["id"]) is JsonValue v && v.TryGetValue<string>(out var s) ? s : null)
                .ToList();
        }
        catch (JsonException) { return null; }
        var owner = await ResolveOwnerJidAsync(connector, lineId, ct);
        var list = Build(jids, owner);
        return list.Count == 0 ? null : list;
    }
}
