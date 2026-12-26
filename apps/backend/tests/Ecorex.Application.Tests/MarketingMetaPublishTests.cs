using Ecorex.Application.Marketing;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0227 ola 2: politica de errores de Meta, promesas de salud, validacion por canal y formato, y el publicador
/// de Facebook (llamadas exactas a la Graph API con un cliente falso, simulacro y reanudacion de historias).
/// </summary>
public sealed class MarketingMetaPublishTests
{
    // ------------------------------------------------------------------ MetaErrorPolicy

    [Theory]
    [InlineData(368, null, 400, PublishErrorKind.Bloqueante)]
    [InlineData(190, 463, 400, PublishErrorKind.Bloqueante)]
    [InlineData(10, null, 403, PublishErrorKind.Bloqueante)]
    [InlineData(200, null, 403, PublishErrorKind.Bloqueante)]
    [InlineData(299, null, 403, PublishErrorKind.Bloqueante)]
    [InlineData(102, null, 400, PublishErrorKind.Bloqueante)]
    [InlineData(4, null, 400, PublishErrorKind.Transitorio)]
    [InlineData(17, null, 400, PublishErrorKind.Transitorio)]
    [InlineData(32, null, 400, PublishErrorKind.Transitorio)]
    [InlineData(613, null, 400, PublishErrorKind.Transitorio)]
    [InlineData(1, null, 500, PublishErrorKind.Transitorio)]
    [InlineData(2, null, 503, PublishErrorKind.Transitorio)]
    [InlineData(80001, null, 400, PublishErrorKind.Transitorio)]
    [InlineData(506, null, 400, PublishErrorKind.Duplicado)]
    [InlineData(100, 33, 400, PublishErrorKind.Contenido)]
    [InlineData(324, null, 400, PublishErrorKind.Contenido)]
    [InlineData(null, null, 0, PublishErrorKind.Transitorio)]
    [InlineData(null, null, 502, PublishErrorKind.Transitorio)]
    [InlineData(null, null, 429, PublishErrorKind.Transitorio)]
    [InlineData(null, null, 400, PublishErrorKind.Contenido)]
    public void Clasificar(int? code, int? subcode, int http, PublishErrorKind esperado)
        => Assert.Equal(esperado, MetaErrorPolicy.Clasificar(code, subcode, http));

    [Fact]
    public void Espera_crece_exponencial()
    {
        Assert.Equal(TimeSpan.FromMinutes(2), MetaErrorPolicy.Espera(1));
        Assert.Equal(TimeSpan.FromMinutes(4), MetaErrorPolicy.Espera(2));
        Assert.Equal(TimeSpan.FromMinutes(8), MetaErrorPolicy.Espera(3));
    }

    // ------------------------------------------------------------------ promesas de salud

    [Theory]
    [InlineData("Curamos tu gastritis en 7 dias", "curar")]
    [InlineData("Este te SANA el higado", null)]
    [InlineData("Terapia que sanan el alma", "sanar")]
    [InlineData("Baja 10 kilos en un mes", "bajar de peso con cifra")]
    [InlineData("pierde hasta 5 kg sin dieta", "bajar de peso con cifra")]
    [InlineData("Resultados garantizados o te devolvemos el dinero", "resultados garantizados")]
    [InlineData("Mira el ANTES Y DESPUÉS de Maria", "antes y despues")]
    [InlineData("Tratamiento para la artritis", "tratar enfermedades")]
    [InlineData("Elimina el dolor de espalda", "eliminar enfermedades o dolor")]
    [InlineData("Una crema milagrosa", "milagroso")]
    [InlineData("Producto 100% efectivo", "100% efectivo")]
    public void DetectarPromesasSalud_halla_la_frase(string texto, string? frase)
    {
        var halladas = MarketingRules.DetectarPromesasSalud(texto);
        if (frase is null) { Assert.Empty(halladas); }
        else { Assert.Contains(frase, halladas); }
    }

    [Theory]
    [InlineData("Comida sana y rica para toda la familia")]
    [InlineData("Visita nuestra tienda este sabado")]
    [InlineData("Jamon curado de la casa")]
    [InlineData("")]
    [InlineData(null)]
    public void DetectarPromesasSalud_sin_falsos_positivos(string? texto)
        => Assert.Empty(MarketingRules.DetectarPromesasSalud(texto));

    [Fact]
    public void DetectarPromesasSalud_no_repite_frases()
        => Assert.Single(MarketingRules.DetectarPromesasSalud("Resultados garantizados. Garantia de resultados."));

    // ------------------------------------------------------------------ ValidarParaCanal (Meta)

    private static MarketingPublishItem Img(string name, long size = 1000) => new(MarketingAssetKind.Imagen, Guid.NewGuid(), name, null, size);
    private static MarketingPublishItem Vid(string name = "v.mp4", long size = 1000) => new(MarketingAssetKind.Video, Guid.NewGuid(), name, null, size);

    [Fact]
    public void Facebook_publicacion()
    {
        var F = MarketingPublicationFormat.Feed;
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "hola", []));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "", [Img("a.png"), Img("b.jpg"), Img("c.gif")]));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", [Vid("a.mov")]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, null, "hola", []));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "", []));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", [Img("a.webp")]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", [Img("a.jpg", MarketingRules.MaxFotoFacebookBytes + 1)]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", [Img("a.jpg"), Vid()]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", [Vid(), Vid()]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, F, "x", Enumerable.Range(0, 11).Select(i => Img($"{i}.jpg")).ToArray()));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, MarketingPublicationFormat.Reel, "x", [Vid()]));
    }

    [Fact]
    public void Facebook_historias()
    {
        var H = MarketingPublicationFormat.Historia;
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, H, "", [Img("a.jpg"), Vid()]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Facebook, H, "texto", []));
    }

    [Fact]
    public void Instagram_formatos()
    {
        var F = MarketingPublicationFormat.Feed;
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "hola", [Img("a.jpg")]));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "", [Img("a.jpeg"), Vid()]));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, MarketingPublicationFormat.Reel, "x", [Vid()]));
        Assert.Null(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, MarketingPublicationFormat.Historia, "", [Img("a.jpg"), Vid()]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "solo texto", []));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "x", [Img("a.png")]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "x", [Img("a.jpg", MarketingRules.MaxImagenInstagramBytes + 1)]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, MarketingPublicationFormat.Reel, "x", [Img("a.jpg")]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, MarketingPublicationFormat.Reel, "x", [Vid(), Vid()]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, new string('a', 2201), [Img("a.jpg")]));
        var hashtags = string.Join(' ', Enumerable.Range(0, 31).Select(i => "#t" + i));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, hashtags, [Img("a.jpg")]));
        Assert.NotNull(MarketingRules.ValidarParaCanal(MarketingChannel.Instagram, F, "x", Enumerable.Range(0, 21).Select(i => Img($"{i}.jpg")).ToArray()));
    }

    [Fact]
    public void Requiere_revision_cuenta_como_pendiente()
        => Assert.Equal(MarketingPostStatus.Programado, MarketingRules.EstadoSegunPublicaciones(MarketingPostStatus.Listo,
            [MarketingPublicationStatus.RequiereRevision]));

    // ------------------------------------------------------------------ FacebookPagePublisher

    private static readonly Guid ConnId = Guid.NewGuid();

    private static (FacebookPagePublisher Pub, FakeGraph Graph) Facebook(string? baseUrl = "https://app.test", bool conexion = true)
    {
        var graph = new FakeGraph();
        var conn = new MarketingMetaConnection { PageId = "111", PageName = "Posso" };
        var conexiones = new FakeConexiones(conexion ? new MetaCanal(conn, new MetaCreds("EAAtoken", "secreto"), "v27.0") : null);
        return (new FacebookPagePublisher(conexiones, graph, new Links(baseUrl)), graph);
    }

    private static MarketingPublishRequest Req(MarketingPublicationFormat formato, string texto, IReadOnlyList<MarketingPublishItem> medios,
        int partes = 0, bool simular = false)
        => new(Guid.NewGuid(), MarketingChannel.Facebook, null, texto, null, medios, partes, ConnId, formato, simular);

    [Fact]
    public async Task Texto_solo_va_al_feed_y_pide_el_enlace()
    {
        var (pub, graph) = Facebook();
        graph.On("v27.0/111/feed", _ => Ok("""{"id":"111_900"}"""));
        graph.On("v27.0/111_900", _ => Ok("""{"permalink_url":"https://www.facebook.com/posso/posts/900"}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "Hola mundo", []));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(1, r.PartesPublicadas);
        Assert.Equal(["111_900"], r.ExternalIds);
        Assert.Equal("https://www.facebook.com/posso/posts/900", r.Permalink);
        Assert.Equal("Hola mundo", graph.Requests[0].Fields!["message"]);
        Assert.Equal("POST", graph.Requests[0].Method);
        Assert.Equal("EAAtoken", graph.Requests[0].Creds!.AccessToken);
        Assert.Equal("secreto", graph.Requests[0].Creds!.AppSecret);
        Assert.Equal("permalink_url", graph.Requests[1].Fields!["fields"]);
    }

    [Fact]
    public async Task Una_foto_usa_photos_con_url_publica_y_caption()
    {
        var (pub, graph) = Facebook();
        var foto = Img("promo.JPG");
        graph.On("v27.0/111/photos", _ => Ok("""{"id":"555","post_id":"111_556"}"""));
        graph.On("v27.0/111_556", _ => Ok("""{"permalink_url":"https://www.facebook.com/photo/?fbid=555"}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "Oferta", [foto]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(["111_556"], r.ExternalIds);
        var f = graph.Requests[0].Fields!;
        Assert.Equal($"https://app.test/mk/{foto.FileId:N}.jpg", f["url"]);
        Assert.Equal("Oferta", f["caption"]);
        Assert.False(f.ContainsKey("published"));
    }

    [Fact]
    public async Task Varias_fotos_se_suben_ocultas_y_se_adjuntan_al_feed()
    {
        var (pub, graph) = Facebook();
        var n = 0;
        graph.On("v27.0/111/photos", _ => Ok($$"""{"id":"f{{++n}}"}"""));
        graph.On("v27.0/111/feed", _ => Ok("""{"id":"111_77"}"""));
        graph.On("v27.0/111_77", _ => Ok("""{"permalink_url":"https://www.facebook.com/posso/posts/77"}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "Galeria", [Img("a.jpg"), Img("b.png"), Img("c.gif")]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(3, graph.Requests.Count(x => x.Path == "v27.0/111/photos" && x.Fields!["published"] == "false"));
        var feed = graph.Requests.Single(x => x.Path == "v27.0/111/feed").Fields!;
        Assert.Equal("Galeria", feed["message"]);
        Assert.Equal("""{"media_fbid":"f1"}""", feed["attached_media[0]"]);
        Assert.Equal("""{"media_fbid":"f3"}""", feed["attached_media[2]"]);
    }

    [Fact]
    public async Task Video_usa_file_url_y_completa_enlace_relativo()
    {
        var (pub, graph) = Facebook();
        var video = Vid("clip.mp4");
        graph.On("v27.0/111/videos", _ => Ok("""{"id":"v9"}"""));
        graph.On("v27.0/v9", _ => Ok("""{"permalink_url":"/posso/videos/9/"}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "Mira", [video]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal($"https://app.test/mk/{video.FileId:N}.mp4", graph.Requests[0].Fields!["file_url"]);
        Assert.Equal("Mira", graph.Requests[0].Fields!["description"]);
        Assert.Equal("https://www.facebook.com/posso/videos/9/", r.Permalink);
    }

    [Fact]
    public async Task Historias_foto_y_video_en_tres_fases()
    {
        var (pub, graph) = Facebook();
        var video = Vid();
        graph.On("v27.0/111/photos", _ => Ok("""{"id":"ph1"}"""));
        graph.On("v27.0/111/photo_stories", _ => Ok("""{"success":true,"post_id":"st1"}"""));
        graph.On("v27.0/111/video_stories", req => Ok(req.Fields!["upload_phase"] == "start"
            ? """{"video_id":"vs1","upload_url":"https://rupload.facebook.com/video-upload/v27.0/vs1"}"""
            : """{"success":true,"post_id":"st2"}"""));
        graph.On("https://rupload.facebook.com/video-upload/v27.0/vs1", _ => Ok("""{"success":true}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Historia, "no se muestra", [Img("a.jpg"), video]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(2, r.PartesPublicadas);
        Assert.Equal(["st1", "st2"], r.ExternalIds);
        Assert.Equal("false", graph.Requests[0].Fields!["published"]);
        Assert.Equal("ph1", graph.Requests[1].Fields!["photo_id"]);
        var subida = graph.Requests.Single(x => x.Path.StartsWith("https://rupload"));
        Assert.Equal($"https://app.test/mk/{video.FileId:N}.mp4", subida.Headers!["file_url"]);
        Assert.Equal("vs1", graph.Requests.Last().Fields!["video_id"]);
        Assert.Equal("finish", graph.Requests.Last().Fields!["upload_phase"]);
    }

    [Fact]
    public async Task Historias_reanudan_desde_la_parte_pendiente()
    {
        var (pub, graph) = Facebook();
        graph.On("v27.0/111/photos", _ => Ok("""{"id":"ph2"}"""));
        graph.On("v27.0/111/photo_stories", _ => Ok("""{"success":true,"post_id":"st9"}"""));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Historia, "", [Img("a.jpg"), Img("b.jpg")], partes: 1));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(2, r.PartesPublicadas);
        Assert.Equal(2, graph.Requests.Count);
    }

    [Fact]
    public async Task Publicacion_ya_hecha_no_se_repite()
    {
        var (pub, graph) = Facebook();
        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "x", [], partes: 1));
        Assert.True(r.Ok);
        Assert.Empty(graph.Requests);
    }

    [Theory]
    [InlineData(368, PublishErrorKind.Bloqueante)]
    [InlineData(190, PublishErrorKind.Bloqueante)]
    [InlineData(613, PublishErrorKind.Transitorio)]
    [InlineData(506, PublishErrorKind.Duplicado)]
    [InlineData(100, PublishErrorKind.Contenido)]
    public async Task Errores_de_meta_salen_clasificados(int code, PublishErrorKind kind)
    {
        var (pub, graph) = Facebook();
        graph.On("v27.0/111/feed", _ => new MetaResult(false, 400, null, code, null, "fallo simulado"));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "x", []));

        Assert.False(r.Ok);
        Assert.Equal(0, r.PartesPublicadas);
        Assert.Equal(kind, r.ErrorKind);
        Assert.Contains($"codigo {code}", r.Error);
    }

    [Fact]
    public async Task Historia_que_falla_a_mitad_conserva_lo_publicado()
    {
        var (pub, graph) = Facebook();
        var n = 0;
        graph.On("v27.0/111/photos", _ => Ok($$"""{"id":"p{{++n}}"}"""));
        graph.On("v27.0/111/photo_stories", req => req.Fields!["photo_id"] == "p1"
            ? Ok("""{"success":true,"post_id":"s1"}""")
            : new MetaResult(false, 500, null, 2, null, "servicio no disponible"));

        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Historia, "", [Img("a.jpg"), Img("b.jpg")]));

        Assert.False(r.Ok);
        Assert.Equal(1, r.PartesPublicadas);
        Assert.Equal(["s1"], r.ExternalIds);
        Assert.Equal(PublishErrorKind.Transitorio, r.ErrorKind);
        Assert.Contains("Historia 2 de 2", r.Error);
    }

    [Fact]
    public async Task Url_no_publica_falla_sin_llamar_a_meta()
    {
        var (pub, graph) = Facebook("http://localhost:5234");
        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "x", [Img("a.jpg")]));
        Assert.False(r.Ok);
        Assert.Null(r.ErrorKind); // no pausa la pagina: es configuracion del servidor
        Assert.Contains("https", r.Error);
        Assert.Empty(graph.Requests);
    }

    [Fact]
    public async Task Simulacro_no_llama_a_meta_y_describe_las_llamadas()
    {
        var (pub, graph) = Facebook("http://localhost:5234");
        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "Galeria", [Img("a.jpg"), Img("b.jpg")], simular: true));

        Assert.True(r.Ok, r.Error);
        Assert.Empty(graph.Requests);
        Assert.Contains("POST v27.0/111/photos", r.Detalle);
        Assert.Contains("POST v27.0/111/feed", r.Detalle);
        Assert.Contains("attached_media[1]", r.Detalle);
        Assert.Contains("OJO", r.Detalle); // URL local: Meta no podria descargarla
        Assert.DoesNotContain("EAAtoken", r.Detalle);
        Assert.Null(r.Permalink);
    }

    [Fact]
    public async Task Sin_conexion_falla_sin_pausar()
    {
        var (pub, graph) = Facebook(conexion: false);
        var r = await pub.PublishAsync(Req(MarketingPublicationFormat.Feed, "x", []));
        Assert.False(r.Ok);
        Assert.Null(r.ErrorKind);
        Assert.Empty(graph.Requests);
    }

    // ------------------------------------------------------------------ InstagramPublisher

    private static (InstagramPublisher Pub, FakeGraph Graph, List<TimeSpan> Esperas) Instagram(string? igId = "1784")
    {
        var graph = new FakeGraph();
        var conn = new MarketingMetaConnection { PageId = "111", PageName = "Posso", IgUserId = igId, IgUsername = "posso" };
        var esperas = new List<TimeSpan>();
        var pub = new InstagramPublisher(new FakeConexiones(new MetaCanal(conn, new MetaCreds("EAAtoken", null), "v27.0")), graph, new Links("https://app.test"))
        {
            Esperar = (t, _) => { esperas.Add(t); return Task.CompletedTask; }
        };
        graph.On("v27.0/1784/content_publishing_limit", _ => Ok("""{"data":[{"quota_usage":3,"config":{"quota_total":50}}]}"""));
        return (pub, graph, esperas);
    }

    private static MarketingPublishRequest ReqIg(MarketingPublicationFormat formato, string texto, IReadOnlyList<MarketingPublishItem> medios,
        int partes = 0, bool simular = false)
        => new(Guid.NewGuid(), MarketingChannel.Instagram, null, texto, null, medios, partes, ConnId, formato, simular);

    [Fact]
    public async Task Ig_imagen_contenedor_publicar_y_permalink()
    {
        var (pub, graph, _) = Instagram();
        var foto = Img("a.jpg");
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"c1"}"""));
        graph.On("v27.0/c1", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/1784/media_publish", _ => Ok("""{"id":"m1"}"""));
        graph.On("v27.0/m1", _ => Ok("""{"permalink":"https://www.instagram.com/p/abc/"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "Hola IG", [foto]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(["m1"], r.ExternalIds);
        Assert.Equal("https://www.instagram.com/p/abc/", r.Permalink);
        var media = graph.Requests.Single(x => x.Path == "v27.0/1784/media").Fields!;
        Assert.Equal($"https://app.test/mk/{foto.FileId:N}.jpg", media["image_url"]);
        Assert.Equal("Hola IG", media["caption"]);
        Assert.Equal("c1", graph.Requests.Single(x => x.Path == "v27.0/1784/media_publish").Fields!["creation_id"]);
    }

    [Fact]
    public async Task Ig_reel_sondea_hasta_finished()
    {
        var (pub, graph, esperas) = Instagram();
        var estados = new Queue<string>(["IN_PROGRESS", "IN_PROGRESS", "FINISHED"]);
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"c2"}"""));
        graph.On("v27.0/c2", _ => Ok($$"""{"status_code":"{{estados.Dequeue()}}"}"""));
        graph.On("v27.0/1784/media_publish", _ => Ok("""{"id":"m2"}"""));
        graph.On("v27.0/m2", _ => Ok("""{"permalink":"https://www.instagram.com/reel/xyz/"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Reel, "Mi reel", [Vid()]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(2, esperas.Count);
        Assert.All(esperas, e => Assert.Equal(InstagramPublisher.IntervaloSondeo, e));
        var media = graph.Requests.First(x => x.Path == "v27.0/1784/media").Fields!;
        Assert.Equal("REELS", media["media_type"]);
        Assert.True(media.ContainsKey("video_url"));
    }

    [Fact]
    public async Task Ig_video_en_feed_sale_como_reel()
    {
        var (pub, graph, _) = Instagram();
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"c3"}"""));
        graph.On("v27.0/c3", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/1784/media_publish", _ => Ok("""{"id":"m3"}"""));
        graph.On("v27.0/m3", _ => Ok("""{}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "x", [Vid()]));

        Assert.True(r.Ok, r.Error);
        Assert.Equal("REELS", graph.Requests.First(x => x.Path == "v27.0/1784/media").Fields!["media_type"]);
        Assert.Null(r.Permalink);
    }

    [Fact]
    public async Task Ig_carrusel_hijos_y_contenedor_padre()
    {
        var (pub, graph, _) = Instagram();
        var n = 0;
        graph.On("v27.0/1784/media", req => Ok(req.Fields!.ContainsKey("is_carousel_item") ? $$"""{"id":"h{{++n}}"}""" : """{"id":"car"}"""));
        graph.On("v27.0/h1", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/h2", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/car", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/1784/media_publish", _ => Ok("""{"id":"m4"}"""));
        graph.On("v27.0/m4", _ => Ok("""{"permalink":"https://www.instagram.com/p/car/"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "Carrusel", [Img("a.jpg"), Vid()]));

        Assert.True(r.Ok, r.Error);
        var hijos = graph.Requests.Where(x => x.Path == "v27.0/1784/media" && x.Fields!.ContainsKey("is_carousel_item")).ToList();
        Assert.Equal(2, hijos.Count);
        Assert.Equal("VIDEO", hijos[1].Fields!["media_type"]);
        var padre = graph.Requests.Single(x => x.Path == "v27.0/1784/media" && x.Fields!.GetValueOrDefault("media_type") == "CAROUSEL").Fields!;
        Assert.Equal("h1,h2", padre["children"]);
        Assert.Equal("Carrusel", padre["caption"]);
    }

    [Fact]
    public async Task Ig_historias_reanudan_y_no_llevan_caption()
    {
        var (pub, graph, _) = Instagram();
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"cs"}"""));
        graph.On("v27.0/cs", _ => Ok("""{"status_code":"FINISHED"}"""));
        graph.On("v27.0/1784/media_publish", _ => Ok("""{"id":"ms"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Historia, "texto", [Img("a.jpg"), Img("b.jpg"), Vid()], partes: 1));

        Assert.True(r.Ok, r.Error);
        Assert.Equal(3, r.PartesPublicadas);
        var creados = graph.Requests.Where(x => x.Path == "v27.0/1784/media").ToList();
        Assert.Equal(2, creados.Count);
        Assert.All(creados, c => Assert.Equal("STORIES", c.Fields!["media_type"]));
        Assert.All(creados, c => Assert.False(c.Fields!.ContainsKey("caption")));
        Assert.True(creados[1].Fields!.ContainsKey("video_url"));
    }

    [Fact]
    public async Task Ig_cupo_agotado_es_transitorio_y_no_crea_nada()
    {
        var (pub, graph, _) = Instagram();
        graph.On("v27.0/1784/content_publishing_limit", _ => Ok("""{"data":[{"quota_usage":50,"config":{"quota_total":50}}]}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "x", [Img("a.jpg")]));

        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Transitorio, r.ErrorKind);
        Assert.DoesNotContain(graph.Requests, x => x.Path == "v27.0/1784/media");
    }

    [Fact]
    public async Task Ig_contenedor_con_error_falla_por_contenido()
    {
        var (pub, graph, _) = Instagram();
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"cx"}"""));
        graph.On("v27.0/cx", _ => Ok("""{"status_code":"ERROR","status":"Error: formato de video no soportado"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Reel, "x", [Vid()]));

        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Contenido, r.ErrorKind);
        Assert.Contains("ERROR", r.Error);
        Assert.DoesNotContain(graph.Requests, x => x.Path == "v27.0/1784/media_publish");
    }

    [Fact]
    public async Task Ig_video_que_no_termina_es_transitorio()
    {
        var (pub, graph, esperas) = Instagram();
        graph.On("v27.0/1784/media", _ => Ok("""{"id":"cl"}"""));
        graph.On("v27.0/cl", _ => Ok("""{"status_code":"IN_PROGRESS"}"""));

        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Reel, "x", [Vid()]));

        Assert.False(r.Ok);
        Assert.Equal(PublishErrorKind.Transitorio, r.ErrorKind);
        Assert.InRange(esperas.Count, 1, (int)(InstagramPublisher.TopeSondeo / InstagramPublisher.IntervaloSondeo));
    }

    [Fact]
    public async Task Ig_sin_cuenta_vinculada_falla()
    {
        var (pub, graph, _) = Instagram(igId: null);
        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "x", [Img("a.jpg")]));
        Assert.False(r.Ok);
        Assert.Empty(graph.Requests);
    }

    [Fact]
    public async Task Ig_simulacro_describe_carrusel_sin_llamar()
    {
        var (pub, graph, _) = Instagram();
        var r = await pub.PublishAsync(ReqIg(MarketingPublicationFormat.Feed, "x", [Img("a.jpg"), Img("b.jpg")], simular: true));
        Assert.True(r.Ok, r.Error);
        Assert.Empty(graph.Requests);
        Assert.Contains("media_type=CAROUSEL", r.Detalle);
        Assert.Contains("POST v27.0/1784/media_publish", r.Detalle);
    }

    // ------------------------------------------------------------------ dobles

    private static MetaResult Ok(string body) => new(true, 200, body);

    private sealed class FakeGraph : IMetaGraphClient
    {
        private readonly Dictionary<string, Func<MetaRequest, MetaResult>> _routes = new(StringComparer.Ordinal);
        public List<MetaRequest> Requests { get; } = new();

        public void On(string path, Func<MetaRequest, MetaResult> handler) => _routes[path] = handler;

        public Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult(_routes.TryGetValue(request.Path, out var h)
                ? h(request)
                : new MetaResult(false, 404, null, 803, null, "ruta no simulada: " + request.Path));
        }
    }

    private sealed class FakeConexiones(MetaCanal? canal) : IMetaConnectionService
    {
        public Task<(MetaCanal? Canal, string? Error)> ResolverAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult(canal is null ? ((MetaCanal?)null, (string?)"La pagina de Facebook ya no esta conectada.") : (canal, null));

        public Task<IReadOnlyList<MetaConnectionDto>> ListarAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> OAuthDisponibleAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> ConectarManualAsync(ConectarMetaManualRequest req, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> UrlAutorizacionAsync(string redirectUri, string state, bool incluirAnuncios = false, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MetaOAuthResultado> CompletarOAuthAsync(string code, string redirectUri, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaPaginaCandidataDto>> CandidatasAsync(string nonce, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaCuentaCandidataDto>> CuentasCandidatasAsync(string nonce, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> GuardarCandidatasAsync(string nonce, IReadOnlyList<string> pageIds, IReadOnlyList<string>? adAccountIds = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetaCheckDto>> DiagnosticoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> PruebaOcultaAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> PausarAsync(Guid id, string? motivo, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> GuardarAjustesAsync(GuardarAjustesMetaRequest req, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<MarketingResult> DesconectarAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Links(string? baseUrl) : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => baseUrl is null || pathOrUrl is null ? null : baseUrl + pathOrUrl;
    }
}
