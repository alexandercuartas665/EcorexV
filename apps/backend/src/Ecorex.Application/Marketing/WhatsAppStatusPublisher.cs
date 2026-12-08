using Ecorex.Application.Admin;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Publica una pieza como ESTADO de WhatsApp desde una linea Evolution (ADR-0217), con el mismo payload probado de
/// la herramienta MCP publicar_estado: POST /message/sendStatus/{instance}, a la audiencia de WhatsAppStatusAudience.
/// - Solo texto: un estado de texto con color de fondo.
/// - Con medios: cada imagen/video sale como un estado aparte, en orden; el texto va como pie del primero.
/// Evolution DESCARGA el medio por URL (un data: URI base64 no adjunta el medio al estado), asi que cada medio se
/// expone por la ruta publica /mk/{archivo} con la URL base publica del entorno (ECOREX_PUBLIC_BASE_URL), que
/// debe ser https y alcanzable desde internet.
/// No toca la logica compartida de lineas: usa la llamada cruda IWhatsAppConnectorService.EvolutionCallAsync.
/// </summary>
public sealed class WhatsAppStatusPublisher : IMarketingChannelPublisher
{
    private const string DefaultBackground = "#25D366";

    private readonly IWhatsAppConnectorService _connector;
    private readonly INotifyLinkBuilder _links;

    public WhatsAppStatusPublisher(IWhatsAppConnectorService connector, INotifyLinkBuilder links)
    {
        _connector = connector;
        _links = links;
    }

    public MarketingChannel Channel => MarketingChannel.WhatsAppEstado;

    public async Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
    {
        if (request.WhatsAppLineId is not Guid lineId)
        {
            return Fail(request.PartesYaPublicadas, "La publicacion no tiene linea de WhatsApp.");
        }

        // Antes de la primera parte: la linea queda suscrita a los acuses para contar las vistas (ADR-0219).
        // Best-effort: si falla, el estado se publica igual (solo no se contarian las vistas).
        if (request.PartesYaPublicadas == 0)
        {
            try { await _connector.EnsureEvolutionWebhookAsync(lineId, ct); }
            catch (Exception) when (!ct.IsCancellationRequested) { }
        }

        if (request.Medios.Count == 0 && request.PartesYaPublicadas >= 1)
        {
            return new MarketingPublishResult(true, 1, Array.Empty<string>(), null);
        }

        // Audiencia armada en ECOREX (numero propio primero, solo personas). Null => allContacts como antes.
        IReadOnlyList<string>? audiencia = null;
        try { audiencia = await WhatsAppStatusAudience.ResolveAllAsync(_connector, lineId, ct); }
        catch (Exception) when (!ct.IsCancellationRequested) { }

        if (request.Medios.Count == 0)
        {
            var raw = await SendAsync(lineId, "text", request.Texto, string.Empty, request.ColorFondo, audiencia, ct);
            return raw.Ok
                ? new MarketingPublishResult(true, 1, Ids(raw), null)
                : Fail(0, ErrorDe(raw));
        }

        var partes = request.PartesYaPublicadas;
        var ids = new List<string>();
        for (var i = partes; i < request.Medios.Count; i++)
        {
            var m = request.Medios[i];
            var url = _links.ToAbsoluteUrl(MarketingService.PublicMediaPath(m.FileId, m.FileName));
            var urlError = ValidarUrlPublica(url);
            if (urlError is not null) { return new MarketingPublishResult(false, partes, ids, urlError); }

            var type = m.Kind == MarketingAssetKind.Video ? "video" : "image";
            var caption = i == 0 ? request.Texto : string.Empty;
            var raw = await SendAsync(lineId, type, url!, caption, request.ColorFondo, audiencia, ct);
            if (!raw.Ok)
            {
                return new MarketingPublishResult(false, partes, ids, $"Parte {i + 1} de {request.Medios.Count} ({m.FileName}): {ErrorDe(raw)}");
            }
            partes++;
            ids.AddRange(Ids(raw));
        }
        return new MarketingPublishResult(true, partes, ids, null);
    }

    /// <summary>La URL del medio debe ser https y publica (el canal -Evolution o Meta- la descarga). Null si sirve.</summary>
    internal static string? ValidarUrlPublica(string? url, string quien = "Evolution")
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return $"Falta la URL publica del sistema (ECOREX_PUBLIC_BASE_URL): {quien} necesita descargar el medio desde internet.";
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return $"La URL publica del medio debe ser https ({url}).";
        }
        if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return $"La URL publica del medio apunta a {uri.Host}: {quien} no la puede descargar. Configura ECOREX_PUBLIC_BASE_URL con un dominio publico.";
        }
        return null;
    }

    private Task<EvolutionRawResult> SendAsync(Guid lineId, string type, string content, string caption, string? background,
        IReadOnlyList<string>? audiencia, CancellationToken ct)
        => _connector.EvolutionCallAsync(lineId, "POST", "/message/sendStatus/{instance}",
            BuildPayload(type, content, caption, background, audiencia), requireConnected: true, cancellationToken: ct);

    /// <summary>
    /// Cuerpo de sendStatus. caption siempre string (null da HTTP 400). Con audiencia: statusJidList (nunca vacio) y
    /// allContacts=false. Sin audiencia: allContacts=true y SIN statusJidList (esta Evolution rechaza el array vacio
    /// con "statusJidList does not meet minimum length of 1"), como el fix de la tool MCP publicar_estado (59adb3a4).
    /// </summary>
    internal static Dictionary<string, object?> BuildPayload(string type, string content, string caption, string? background,
        IReadOnlyList<string>? audiencia)
    {
        var usarLista = audiencia is { Count: > 0 };
        var payload = new Dictionary<string, object?>
        {
            ["type"] = type,
            ["content"] = content,
            ["caption"] = caption,
            ["backgroundColor"] = string.IsNullOrWhiteSpace(background) ? DefaultBackground : background,
            ["font"] = 1,
            ["allContacts"] = !usarLista
        };
        if (usarLista) { payload["statusJidList"] = audiencia; }
        return payload;
    }

    private static IReadOnlyList<string> Ids(EvolutionRawResult raw)
        => string.IsNullOrWhiteSpace(raw.MessageId) ? Array.Empty<string>() : new[] { raw.MessageId! };

    private static string ErrorDe(EvolutionRawResult raw)
    {
        if (!string.IsNullOrWhiteSpace(raw.Error)) { return raw.Error!; }
        var body = raw.Body ?? string.Empty;
        if (body.Length > 200) { body = body[..200]; }
        return $"Evolution respondio HTTP {raw.StatusCode}. {body}".Trim();
    }

    private static MarketingPublishResult Fail(int partes, string error) => new(false, partes, Array.Empty<string>(), error);
}
