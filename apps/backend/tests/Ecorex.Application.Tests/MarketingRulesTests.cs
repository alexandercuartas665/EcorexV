using System.Reflection;
using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Marketing;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0217: reglas puras del Estudio de contenido y el publicador de estados de WhatsApp (Evolution).</summary>
public sealed class MarketingRulesTests
{
    [Theory]
    [InlineData(MarketingPostStatus.Idea, MarketingPostStatus.EnDesarrollo, true)]
    [InlineData(MarketingPostStatus.EnDesarrollo, MarketingPostStatus.Listo, true)]
    [InlineData(MarketingPostStatus.Listo, MarketingPostStatus.Idea, true)]
    [InlineData(MarketingPostStatus.Archivado, MarketingPostStatus.Listo, true)]
    [InlineData(MarketingPostStatus.Publicado, MarketingPostStatus.Archivado, true)]
    [InlineData(MarketingPostStatus.Listo, MarketingPostStatus.Programado, false)]
    [InlineData(MarketingPostStatus.Listo, MarketingPostStatus.Publicado, false)]
    [InlineData(MarketingPostStatus.Programado, MarketingPostStatus.Listo, false)]
    [InlineData(MarketingPostStatus.Publicado, MarketingPostStatus.Listo, false)]
    public void ValidarMovimiento(MarketingPostStatus desde, MarketingPostStatus hacia, bool permitido)
        => Assert.Equal(permitido, MarketingRules.ValidarMovimiento(desde, hacia) is null);

    [Theory]
    [InlineData(MarketingPostStatus.Idea, false)]
    [InlineData(MarketingPostStatus.EnDesarrollo, false)]
    [InlineData(MarketingPostStatus.Archivado, false)]
    [InlineData(MarketingPostStatus.Listo, true)]
    [InlineData(MarketingPostStatus.Programado, true)]
    [InlineData(MarketingPostStatus.Publicado, true)]
    public void Programable(MarketingPostStatus estado, bool esperado)
        => Assert.Equal(esperado, MarketingRules.Programable(estado));

    [Fact]
    public void EstadoSegunPublicaciones()
    {
        Assert.Equal(MarketingPostStatus.Programado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Listo,
            new[] { MarketingPublicationStatus.Programada }));
        // Una fallida mantiene la pieza en Programado (bandera roja), aunque otra haya salido.
        Assert.Equal(MarketingPostStatus.Programado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Programado,
            new[] { MarketingPublicationStatus.Publicada, MarketingPublicationStatus.Fallida }));
        Assert.Equal(MarketingPostStatus.Publicado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Programado,
            new[] { MarketingPublicationStatus.Publicada, MarketingPublicationStatus.Cancelada }));
        Assert.Equal(MarketingPostStatus.Listo, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Programado,
            new[] { MarketingPublicationStatus.Cancelada }));
        // Ya habia salido (marcada a mano): cancelar lo de la otra red la deja en Publicado, no en Listo.
        Assert.Equal(MarketingPostStatus.Publicado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Programado,
            new[] { MarketingPublicationStatus.Cancelada }, yaPublicada: true));
        Assert.Equal(MarketingPostStatus.Programado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Publicado,
            new[] { MarketingPublicationStatus.Programada }, yaPublicada: true));
        Assert.Equal(MarketingPostStatus.Archivado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Archivado,
            new[] { MarketingPublicationStatus.Publicada }));
        Assert.Equal(MarketingPostStatus.Idea, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Idea,
            Array.Empty<MarketingPublicationStatus>()));
    }

    [Fact]
    public void ComponerTexto_YHashtags()
    {
        Assert.Equal("#marca #oferta #verano", MarketingRules.NormalizarHashtags("marca, #oferta  verano #Marca"));
        Assert.Equal("Hola\n\n#a #b\n\nhttps://x.co", MarketingRules.ComponerTexto(" Hola ", "a b", " https://x.co "));
        Assert.Equal("#a", MarketingRules.ComponerTexto(null, "#a", "  "));
        Assert.Equal(string.Empty, MarketingRules.ComponerTexto(null, null, null));
    }

    [Theory]
    [InlineData("foto.JPG", MarketingAssetKind.Imagen)]
    [InlineData("clip.mp4", MarketingAssetKind.Video)]
    [InlineData("clip.mov", MarketingAssetKind.Video)]
    [InlineData("doc.pdf", null)]
    [InlineData("svg.svg", null)]
    public void TipoPorExtension(string nombre, MarketingAssetKind? esperado)
        => Assert.Equal(esperado, MarketingRules.TipoPorExtension(nombre));

    [Fact]
    public void MimeImagen_PorContenido()
    {
        Assert.Equal("image/png", MarketingRules.MimeImagen(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));
        Assert.Equal("image/jpeg", MarketingRules.MimeImagen(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
        Assert.Equal("image/webp", MarketingRules.MimeImagen("RIFF0000WEBP"u8.ToArray()));
        Assert.Null(MarketingRules.MimeImagen("<svg></svg>"u8.ToArray()));
    }

    [Fact]
    public void ValidarParaCanal_EstadosWhatsApp()
    {
        var png = new MarketingPublishItem(MarketingAssetKind.Imagen, Guid.NewGuid(), "a.png", "image/png", 100);
        var webp = new MarketingPublishItem(MarketingAssetKind.Imagen, Guid.NewGuid(), "a.webp", "image/webp", 100);
        var mp4 = new MarketingPublishItem(MarketingAssetKind.Video, Guid.NewGuid(), "a.mp4", "video/mp4", 1000);
        var mov = new MarketingPublishItem(MarketingAssetKind.Video, Guid.NewGuid(), "a.mov", "video/quicktime", 1000);
        var enorme = new MarketingPublishItem(MarketingAssetKind.Video, Guid.NewGuid(), "a.mp4", "video/mp4", MarketingRules.MaxVideoEstadoBytes + 1);

        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "hola", Array.Empty<MarketingPublishItem>()));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "", new[] { png, mp4 }));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "", Array.Empty<MarketingPublishItem>()));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "x", new[] { webp }));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "x", new[] { mov }));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.WhatsAppEstado, "x", new[] { enorme }));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, "x", new[] { png }));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("http://app.ejemplo.com/mk/a.png", false)]
    [InlineData("https://localhost:5234/mk/a.png", false)]
    [InlineData("https://127.0.0.1/mk/a.png", false)]
    [InlineData("https://app.ejemplo.com/mk/a.png", true)]
    public void UrlPublica(string? url, bool valida)
        => Assert.Equal(valida, WhatsAppStatusPublisher.ValidarUrlPublica(url) is null);

    // ------------------------------- Publicador de estados -------------------------------

    [Fact]
    public async Task Publicador_SoloTexto_UnEstadoDeTexto()
    {
        var (pub, calls) = Publicador("https://app.ejemplo.com");
        var proxy = _lastProxy!;
        var linea = Guid.NewGuid();
        var r = await pub.PublishAsync(new MarketingPublishRequest(Guid.NewGuid(), MarketingChannel.WhatsAppEstado, linea,
            "Buenos dias", "#112233", Array.Empty<MarketingPublishItem>(), 0));
        Assert.True(r.Ok, r.Error);
        // Antes de publicar, la linea se suscribe a los acuses (vistas del estado, ADR-0219).
        Assert.Equal(new[] { linea }, proxy.WebhookEnsured);
        Assert.Equal(1, r.PartesPublicadas);
        var c = Assert.Single(calls);
        Assert.Equal("/message/sendStatus/{instance}", c.Path);
        Assert.Equal("text", c.Body.GetProperty("type").GetString());
        Assert.Equal("Buenos dias", c.Body.GetProperty("content").GetString());
        Assert.Equal("#112233", c.Body.GetProperty("backgroundColor").GetString());
        Assert.True(c.Body.GetProperty("allContacts").GetBoolean());
        // Esta Evolution rechaza statusJidList vacio: para todos el campo va AUSENTE.
        Assert.False(c.Body.TryGetProperty("statusJidList", out _));
    }

    [Fact]
    public async Task Publicador_ConContactos_ListaPropiaConNumeroPropioPrimeroYSinGrupos()
    {
        const string contactos = """
            [{"remoteJid":"573001112233@s.whatsapp.net"},{"remoteJid":"120363000000000001@g.us"},
             {"remoteJid":"status@broadcast"},{"remoteJid":"13135550002@bot"},{"remoteJid":"143890195693574@lid"},
             {"remoteJid":"573217626882@s.whatsapp.net"},{"remoteJid":"573001112233:12@s.whatsapp.net"},{"id":"573009998877@s.whatsapp.net"}]
            """;
        var (pub, calls) = Publicador("https://app.ejemplo.com", contactsJson: contactos,
            instancesJson: """[{"name":"x","ownerJid":"573217626882@s.whatsapp.net"}]""");
        var r = await pub.PublishAsync(new MarketingPublishRequest(Guid.NewGuid(), MarketingChannel.WhatsAppEstado, Guid.NewGuid(),
            "Hola", null, Array.Empty<MarketingPublishItem>(), 0));
        Assert.True(r.Ok, r.Error);
        var c = Assert.Single(calls);
        Assert.False(c.Body.GetProperty("allContacts").GetBoolean());
        var lista = c.Body.GetProperty("statusJidList").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal(new[]
        {
            "573217626882@s.whatsapp.net", // propio primero (cae en el primer lote de Evolution)
            "573001112233@s.whatsapp.net",
            "143890195693574@lid",
            "573009998877@s.whatsapp.net"
        }, lista);
    }

    [Theory]
    [InlineData("573001112233@s.whatsapp.net", "573001112233@s.whatsapp.net")]
    [InlineData("573001112233:68@S.WHATSAPP.NET", "573001112233@s.whatsapp.net")]
    [InlineData("143890195693574:1@lid", "143890195693574@lid")]
    [InlineData("120363000000000001@g.us", null)]
    [InlineData("status@broadcast", null)]
    [InlineData("13135550002@bot", null)]
    [InlineData("573001112233", null)]
    [InlineData("", null)]
    public void Audiencia_NormalizaSoloPersonas(string jid, string? esperado)
        => Assert.Equal(esperado, WhatsAppStatusAudience.NormalizePersonJid(jid));

    [Fact]
    public async Task Publicador_Medios_UnEstadoPorMedioYTextoEnElPrimero()
    {
        var (pub, calls) = Publicador("https://app.ejemplo.com");
        var f1 = Guid.NewGuid();
        var f2 = Guid.NewGuid();
        var r = await pub.PublishAsync(new MarketingPublishRequest(Guid.NewGuid(), MarketingChannel.WhatsAppEstado, Guid.NewGuid(), "Promo", null,
            new[]
            {
                new MarketingPublishItem(MarketingAssetKind.Imagen, f1, "Foto.PNG", "image/png", 10),
                new MarketingPublishItem(MarketingAssetKind.Video, f2, "clip.mp4", "video/mp4", 10)
            }, 0));
        Assert.True(r.Ok, r.Error);
        Assert.Equal(2, r.PartesPublicadas);
        Assert.Equal(2, calls.Count);
        Assert.Equal("image", calls[0].Body.GetProperty("type").GetString());
        Assert.Equal($"https://app.ejemplo.com/mk/{f1:N}.png", calls[0].Body.GetProperty("content").GetString());
        Assert.Equal("Promo", calls[0].Body.GetProperty("caption").GetString());
        Assert.Equal("video", calls[1].Body.GetProperty("type").GetString());
        Assert.Equal(string.Empty, calls[1].Body.GetProperty("caption").GetString());
    }

    [Fact]
    public async Task Publicador_ReanudaDesdeLaParteSiguienteYReportaFallaParcial()
    {
        var (pub, calls) = Publicador("https://app.ejemplo.com", failOnCall: 2);
        var proxy = _lastProxy!;
        var medios = Enumerable.Range(0, 3).Select(i => new MarketingPublishItem(MarketingAssetKind.Imagen, Guid.NewGuid(), $"{i}.jpg", "image/jpeg", 10)).ToList();
        // Ya habia salido la parte 1: arranca en la 2; la 2 sale y la 3 falla.
        var r = await pub.PublishAsync(new MarketingPublishRequest(Guid.NewGuid(), MarketingChannel.WhatsAppEstado, Guid.NewGuid(), "x", null, medios, 1));
        Assert.False(r.Ok);
        Assert.Equal(2, r.PartesPublicadas);
        Assert.Contains("Parte 3 de 3", r.Error);
        Assert.Equal(2, calls.Count);
        Assert.Equal(string.Empty, calls[0].Body.GetProperty("caption").GetString()); // el texto iba en la parte 1
        Assert.Empty(proxy.WebhookEnsured); // al reanudar ya se habia suscrito
    }

    [Fact]
    public async Task Publicador_SinUrlPublica_NoLlamaAEvolution()
    {
        var (pub, calls) = Publicador(null);
        var r = await pub.PublishAsync(new MarketingPublishRequest(Guid.NewGuid(), MarketingChannel.WhatsAppEstado, Guid.NewGuid(), "x", null,
            new[] { new MarketingPublishItem(MarketingAssetKind.Imagen, Guid.NewGuid(), "a.jpg", "image/jpeg", 10) }, 0));
        Assert.False(r.Ok);
        Assert.Contains("ECOREX_PUBLIC_BASE_URL", r.Error);
        Assert.Empty(calls);
    }

    private sealed record Call(string Path, JsonElement Body);

    private static ConnectorProxy? _lastProxy;

    private static (WhatsAppStatusPublisher Pub, List<Call> Calls) Publicador(string? baseUrl, int failOnCall = 0,
        string contactsJson = "[]", string instancesJson = "[]")
    {
        var calls = new List<Call>();
        var connector = DispatchProxy.Create<IWhatsAppConnectorService, ConnectorProxy>();
        var proxy = (ConnectorProxy)(object)connector;
        _lastProxy = proxy;
        proxy.OnEvolutionCall = (path, body) =>
        {
            // Lecturas de audiencia (contactos + numero propio): no cuentan como publicaciones.
            if (path.StartsWith("/chat/findContacts/", StringComparison.Ordinal)) { return new EvolutionRawResult(true, 200, contactsJson, null, null); }
            if (path.StartsWith("/instance/fetchInstances", StringComparison.Ordinal)) { return new EvolutionRawResult(true, 200, instancesJson, null, null); }
            calls.Add(new Call(path, JsonSerializer.SerializeToElement(body)));
            return calls.Count == failOnCall
                ? new EvolutionRawResult(false, 500, "boom", null, null)
                : new EvolutionRawResult(true, 201, "{}", "msg-" + calls.Count, null);
        };
        return (new WhatsAppStatusPublisher(connector, new Links(baseUrl)), calls);
    }

    /// <summary>Doble de IWhatsAppConnectorService: solo responde EvolutionCallAsync.</summary>
    public class ConnectorProxy : DispatchProxy
    {
        public Func<string, object?, EvolutionRawResult>? OnEvolutionCall { get; set; }

        /// <summary>Lineas a las que se re-aplico el webhook (vistas de estados, ADR-0219).</summary>
        public List<Guid> WebhookEnsured { get; } = new();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IWhatsAppConnectorService.EnsureEvolutionWebhookAsync) && args is not null)
            {
                WebhookEnsured.Add((Guid)args[0]!);
                return Task.FromResult(true);
            }
            if (targetMethod?.Name == nameof(IWhatsAppConnectorService.EvolutionCallAsync) && args is not null)
            {
                return Task.FromResult(OnEvolutionCall!((string)args[2]!, args[3]));
            }
            throw new NotSupportedException(targetMethod?.Name);
        }
    }

    private sealed class Links(string? baseUrl) : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => baseUrl is null || pathOrUrl is null ? null : baseUrl + pathOrUrl;
    }
}
