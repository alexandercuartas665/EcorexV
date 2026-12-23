using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0217 (Marketing - Estudio de contenido) en matriz dual PostgreSQL / SQL Server:
/// - Biblioteca: imagen validada por contenido (dimensiones), video por stream, formatos rechazados.
/// - Pieza: medios en orden, transiciones manuales validas/invalidas, concurrencia optimista (Version).
/// - Programacion: solo en Listo, linea Evolution obligatoria (YCloud rechazada), hora local del tenant -> UTC.
/// - Cola: toma la publicacion, falla a mitad de una pieza de varios medios, el reintento continua sin repetir y
///   la pieza pasa a Publicado; cancelar devuelve la pieza a Listo; una publicacion colgada pasa a Fallida.
/// - Aislamiento: otro tenant no ve ni publica lo ajeno.
/// </summary>
public abstract class MarketingModuleTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero); // 10:00 en Bogota

    private readonly TenantIsolationDbFixture _fixture;

    protected MarketingModuleTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Biblioteca_Pieza_TransicionesYConcurrencia()
    {
        var t = await SeedTenantAsync("Marketing Pieza");
        var user = await SeedUserAsync(t, "ana");
        var files = new MemFiles();
        await using var ctx = _fixture.CreateContext(t);
        var svc = Svc(ctx, t, user, files, Ahora);

        var img = await svc.SubirMedioAsync(Png(640, 480), "promo_verano.png", "image/png", null);
        Assert.True(img.Ok, img.Error);
        var vid = await svc.SubirMedioAsync(new MemoryStream(new byte[4096]), "clip.mp4", "video/mp4", null);
        Assert.True(vid.Ok, vid.Error);
        Assert.False((await svc.SubirMedioAsync(new MemoryStream(new byte[10]), "virus.exe", null, null)).Ok);
        Assert.False((await svc.SubirMedioAsync(new MemoryStream(new byte[64]), "falsa.png", "image/png", null)).Ok);
        Assert.Equal(2, files.Count);

        var medios = await svc.ListarMediosAsync();
        var imagen = medios.Single(m => m.Kind == MarketingAssetKind.Imagen);
        Assert.Equal(640, imagen.Width);
        Assert.Equal(480, imagen.Height);
        Assert.Equal("promo verano", imagen.Descripcion);
        Assert.Equal(4096, medios.Single(m => m.Kind == MarketingAssetKind.Video).SizeBytes);

        var camp = await svc.GuardarCampanaAsync(new GuardarCampanaRequest(null, "Verano", "Ventas", "#ff0000", null, null));
        Assert.True(camp.Ok, camp.Error);
        var p = await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "  Promo  ", "Hola", "verano oferta", null, camp.Id,
            user.TenantUserId, new DateOnly(2026, 12, 5), "#123456", new[] { vid.Id!.Value, img.Id!.Value }));
        Assert.True(p.Ok, p.Error);
        var postId = p.Id!.Value;

        var d = (await svc.DetalleAsync(postId))!;
        Assert.Equal("Promo", d.Titulo);
        Assert.Equal(MarketingPostStatus.Idea, d.Status);
        Assert.Equal(new[] { vid.Id!.Value, img.Id!.Value }, d.Medios.Select(m => m.Id).ToArray());
        Assert.Equal("ana", d.ResponsableNombre);
        Assert.Equal("#123456", d.ColorFondo);

        // No se programa ni se publica a mano desde Idea; no se mueve a Programado/Publicado.
        Assert.False((await svc.MoverAsync(postId, MarketingPostStatus.Programado, d.Version)).Ok);
        Assert.False((await svc.MoverAsync(postId, MarketingPostStatus.Publicado, d.Version)).Ok);
        Assert.False((await svc.MarcarPublicadaAsync(postId, null)).Ok);

        Assert.True((await svc.MoverAsync(postId, MarketingPostStatus.EnDesarrollo, d.Version)).Ok);
        // Version vieja: rechazada.
        Assert.False((await svc.MoverAsync(postId, MarketingPostStatus.Listo, d.Version)).Ok);
        var d2 = (await svc.DetalleAsync(postId))!;
        Assert.True((await svc.MoverAsync(postId, MarketingPostStatus.Listo, d2.Version)).Ok);

        // Editar con version vieja: rechazado. Reordenar medios con la version actual.
        Assert.False((await svc.GuardarPiezaAsync(new GuardarPiezaRequest(postId, d2.Version, "X", null, null, null, null, null, null, null,
            Array.Empty<Guid>()))).Ok);
        var d3 = (await svc.DetalleAsync(postId))!;
        Assert.True((await svc.GuardarPiezaAsync(new GuardarPiezaRequest(postId, d3.Version, "Promo", "Hola", "verano", null, camp.Id, null, null,
            null, new[] { img.Id!.Value, vid.Id!.Value }))).Ok);
        var d4 = (await svc.DetalleAsync(postId))!;
        Assert.Equal(new[] { img.Id!.Value, vid.Id!.Value }, d4.Medios.Select(m => m.Id).ToArray());
        Assert.Null(d4.ResponsableNombre);
        Assert.Contains(d4.Bitacora, e => e.Tipo == "estado" && e.Detalle!.Contains("En desarrollo -> Listo"));

        var tablero = await svc.TableroAsync();
        var card = Assert.Single(tablero);
        Assert.Equal(MarketingPostStatus.Listo, card.Status);
        Assert.Equal(2, card.Medios);
        Assert.Equal(medios.Single(m => m.Id == img.Id!.Value).FileId, card.PortadaFileId);
        Assert.Equal("Verano", card.CampaignNombre);

        // Eliminar la campana deja la pieza sin campana.
        Assert.True((await svc.EliminarCampanaAsync(camp.Id!.Value)).Ok);
        Assert.Null((await svc.DetalleAsync(postId))!.CampaignId);
    }

    [Fact]
    public async Task Programar_Cola_FallaReintentoYCancelacion()
    {
        var t = await SeedTenantAsync("Marketing Cola");
        var user = await SeedUserAsync(t, "beto");
        var evo = await SeedLineAsync(t, WhatsAppProvider.Evolution);
        var ycloud = await SeedLineAsync(t, WhatsAppProvider.YCloud);
        var files = new MemFiles();
        Guid postId;
        Guid img1, img2;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, files, Ahora);
            img1 = (await svc.SubirMedioAsync(Png(10, 10), "a.png", "image/png", null)).Id!.Value;
            img2 = (await svc.SubirMedioAsync(Png(10, 10), "b.jpg.png", "image/png", null)).Id!.Value;
            postId = (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "Carrusel", "Texto", "promo", "https://x.co", null, null, null,
                null, new[] { img1, img2 }, MarketingPostStatus.Listo))).Id!.Value;

            // Linea YCloud: rechazada (no publica estados). Hora pasada: rechazada.
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.WhatsAppEstado, ycloud, null, null))).Ok);
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.WhatsAppEstado, evo,
                new DateTime(2026, 12, 1, 9, 0, 0), null))).Ok);
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.Instagram, null, null, null))).Ok);

            // 11:30 en Bogota = 16:30 UTC.
            var r = await svc.ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.WhatsAppEstado, evo,
                new DateTime(2026, 12, 1, 11, 30, 0), null));
            Assert.True(r.Ok, r.Error);
            var pub = Assert.Single((await svc.DetalleAsync(postId))!.Publicaciones);
            Assert.Equal(new DateTimeOffset(2026, 12, 1, 16, 30, 0, TimeSpan.Zero), pub.ScheduledAtUtc);
            Assert.Equal(MarketingPostStatus.Programado, (await svc.DetalleAsync(postId))!.Status);
        }

        var luego = new DateTimeOffset(2026, 12, 1, 16, 31, 0, TimeSpan.Zero);
        var fake = new FakePublisher();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            // Antes de la hora no hay nada; despues aparece el tenant.
            Assert.DoesNotContain(t, await new MarketingPublishService(ctx, new TestTenantContext(null), new[] { fake }, new FixedClock(Ahora))
                .FindTenantsWithDueAsync(Ahora));
            Assert.Contains(t, await new MarketingPublishService(ctx, new TestTenantContext(null), new[] { fake }, new FixedClock(luego))
                .FindTenantsWithDueAsync(luego));
        }

        // 1er intento: sale la parte 1 y falla la 2.
        fake.Next = req => new MarketingPublishResult(false, req.PartesYaPublicadas + 1, new[] { "ext-1" }, "Evolution respondio HTTP 500.");
        await using (var ctx = _fixture.CreateContext(t))
        {
            var q = new MarketingPublishService(ctx, new TestTenantContext(t), new[] { fake }, new FixedClock(luego));
            Assert.Equal(1, await q.PublishDueForTenantAsync(luego));
        }
        var req1 = Assert.Single(fake.Requests);
        Assert.Equal(0, req1.PartesYaPublicadas);
        Assert.Equal(evo, req1.WhatsAppLineId);
        Assert.Equal("Texto\n\n#promo\n\nhttps://x.co", req1.Texto);
        Assert.Equal(new[] { "a.png", "b.jpg.png" }, req1.Medios.Select(m => m.FileName).ToArray());

        Guid pubId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, files, luego);
            var d = (await svc.DetalleAsync(postId))!;
            var pub = Assert.Single(d.Publicaciones);
            pubId = pub.Id;
            Assert.Equal(MarketingPublicationStatus.Fallida, pub.Status);
            Assert.Equal(1, pub.PartesPublicadas);
            Assert.Equal(1, pub.Intentos);
            Assert.Equal(MarketingPostStatus.Programado, d.Status);
            Assert.Equal(1, (await svc.TableroAsync()).Single().PublicacionesFallidas);
            Assert.True((await svc.ReintentarPublicacionAsync(pubId)).Ok);
        }

        // Reintento: continua desde la parte 2 y termina.
        fake.Next = req => new MarketingPublishResult(true, req.Medios.Count, new[] { "ext-2" }, null);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var q = new MarketingPublishService(ctx, new TestTenantContext(t), new[] { fake }, new FixedClock(luego.AddMinutes(1)));
            Assert.Equal(1, await q.PublishDueForTenantAsync(luego.AddMinutes(1)));
        }
        Assert.Equal(1, fake.Requests[1].PartesYaPublicadas);
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, files, luego);
            var d = (await svc.DetalleAsync(postId))!;
            var pub = Assert.Single(d.Publicaciones);
            Assert.Equal(MarketingPublicationStatus.Publicada, pub.Status);
            Assert.Equal(2, pub.PartesPublicadas);
            Assert.Null(pub.Error);
            Assert.Equal(MarketingPostStatus.Publicado, d.Status);
            Assert.NotNull(d.PublicadoAt);
            var row = await ctx.MarketingPublications.AsNoTracking().SingleAsync(x => x.Id == pubId);
            Assert.Equal("ext-1,ext-2", row.ExternalIds);
            // Publicada: ya no se cancela ni se reintenta; solo se archiva.
            Assert.False((await svc.CancelarPublicacionAsync(pubId)).Ok);
            Assert.False((await svc.MoverAsync(postId, MarketingPostStatus.Listo, d.Version)).Ok);
            Assert.True((await svc.MoverAsync(postId, MarketingPostStatus.Archivado, d.Version)).Ok);
        }

        // Cancelar la unica publicacion devuelve la pieza a Listo.
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, files, Ahora);
            var otro = (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "Solo texto", "Buenos dias", null, null, null, null, null,
                "#000000", Array.Empty<Guid>(), MarketingPostStatus.Listo))).Id!.Value;
            var r = await svc.ProgramarAsync(new ProgramarPublicacionRequest(otro, MarketingChannel.WhatsAppEstado, evo, null, "Texto del canal"));
            Assert.True(r.Ok, r.Error);
            Assert.Equal(MarketingPostStatus.Programado, (await svc.DetalleAsync(otro))!.Status);
            Assert.True((await svc.CancelarPublicacionAsync(r.Id!.Value)).Ok);
            Assert.Equal(MarketingPostStatus.Listo, (await svc.DetalleAsync(otro))!.Status);
        }
    }

    [Fact]
    public async Task Programar_PiezaYaPublicada_SalePorOtraRed()
    {
        var t = await SeedTenantAsync("Marketing Otra Red");
        var user = await SeedUserAsync(t, "dina");
        var evo = await SeedLineAsync(t, WhatsAppProvider.Evolution);
        var fake = new FakePublisher { Next = req => new MarketingPublishResult(true, 1, new[] { "ext" }, null) };

        async Task<MarketingPostStatus> PublicarAsync(Guid postId, DateTimeOffset cuando)
        {
            await using (var ctx = _fixture.CreateContext(t))
            {
                await new MarketingPublishService(ctx, new TestTenantContext(t), new[] { fake }, new FixedClock(cuando))
                    .PublishDueForTenantAsync(cuando);
            }
            await using var lectura = _fixture.CreateContext(t);
            return (await lectura.MarketingPosts.AsNoTracking().SingleAsync(x => x.Id == postId)).Status;
        }

        async Task<Guid> ProgramarAsync(Guid postId)
        {
            await using var ctx = _fixture.CreateContext(t);
            var r = await Svc(ctx, t, user, new MemFiles(), Ahora)
                .ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.WhatsAppEstado, evo, null, null));
            Assert.True(r.Ok, r.Error);
            Assert.Equal(MarketingPostStatus.Programado, (await ctx.MarketingPosts.SingleAsync(x => x.Id == postId)).Status);
            return r.Id!.Value;
        }

        Guid pieza, aMano, archivada;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, new MemFiles(), Ahora);
            async Task<Guid> Nueva(string titulo) => (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, titulo, "Hola",
                null, null, null, null, null, null, Array.Empty<Guid>(), MarketingPostStatus.Listo))).Id!.Value;
            pieza = await Nueva("Por dos redes");
            aMano = await Nueva("Marcada a mano");
            archivada = await Nueva("Archivada");
            Assert.True((await svc.MarcarPublicadaAsync(aMano, null)).Ok);
            var d = (await svc.DetalleAsync(archivada))!;
            Assert.True((await svc.MoverAsync(archivada, MarketingPostStatus.Archivado, d.Version)).Ok);
            // Archivada: no se programa.
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(archivada, MarketingChannel.WhatsAppEstado, evo, null, null))).Ok);
        }

        // Sale una vez, queda Publicado y se deja programar otra vez hasta volver a Publicado.
        await ProgramarAsync(pieza);
        Assert.Equal(MarketingPostStatus.Publicado, await PublicarAsync(pieza, Ahora));
        await ProgramarAsync(pieza);
        Assert.Equal(MarketingPostStatus.Publicado, await PublicarAsync(pieza, Ahora.AddMinutes(1)));
        Assert.Equal(2, fake.Requests.Count);

        // Cancelar la segunda red deja la pieza en Publicado, haya salido por la cola o marcada a mano.
        foreach (var id in new[] { pieza, aMano })
        {
            var pubId = await ProgramarAsync(id);
            await using var ctx = _fixture.CreateContext(t);
            var svc = Svc(ctx, t, user, new MemFiles(), Ahora);
            Assert.True((await svc.CancelarPublicacionAsync(pubId)).Ok);
            Assert.Equal(MarketingPostStatus.Publicado, (await svc.DetalleAsync(id))!.Status);
        }
    }

    [Fact]
    public async Task Cola_PublicacionColgada_PasaAFallida()
    {
        var t = await SeedTenantAsync("Marketing Colgada");
        var user = await SeedUserAsync(t, "caro");
        var evo = await SeedLineAsync(t, WhatsAppProvider.Evolution);
        Guid postId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var svc = Svc(ctx, t, user, new MemFiles(), Ahora);
            postId = (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "Texto", "Hola", null, null, null, null, null, null,
                Array.Empty<Guid>(), MarketingPostStatus.Listo))).Id!.Value;
            Assert.True((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postId, MarketingChannel.WhatsAppEstado, evo, null, null))).Ok);
            var pub = await ctx.MarketingPublications.SingleAsync(x => x.PostId == postId);
            pub.Status = MarketingPublicationStatus.Publicando;
            pub.UltimoIntentoAtUtc = Ahora.AddMinutes(-30);
            await ctx.SaveChangesAsync();
        }
        var fake = new FakePublisher();
        await using (var ctx = _fixture.CreateContext(t))
        {
            var q = new MarketingPublishService(ctx, new TestTenantContext(t), new[] { fake }, new FixedClock(Ahora));
            Assert.Equal(1, await q.PublishDueForTenantAsync(Ahora));
        }
        Assert.Empty(fake.Requests); // no se reintenta sola
        await using (var ctx = _fixture.CreateContext(t))
        {
            var pub = await ctx.MarketingPublications.AsNoTracking().SingleAsync(x => x.PostId == postId);
            Assert.Equal(MarketingPublicationStatus.Fallida, pub.Status);
            Assert.Contains("interrumpio", pub.Error);
        }
    }

    [Fact]
    public async Task Aislamiento_OtroTenantNoVeNiPublicaLoAjeno()
    {
        var a = await SeedTenantAsync("Marketing TA");
        var b = await SeedTenantAsync("Marketing TB");
        var ua = await SeedUserAsync(a, "ua");
        var ub = await SeedUserAsync(b, "ub");
        var evoA = await SeedLineAsync(a, WhatsAppProvider.Evolution);
        var files = new MemFiles();
        Guid postA;
        await using (var ctx = _fixture.CreateContext(a))
        {
            var svc = Svc(ctx, a, ua, files, Ahora);
            var img = (await svc.SubirMedioAsync(Png(8, 8), "a.png", "image/png", null)).Id!.Value;
            postA = (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "Secreta", "x", null, null, null, null, null, null,
                new[] { img }, MarketingPostStatus.Listo))).Id!.Value;
            Assert.True((await svc.ProgramarAsync(new ProgramarPublicacionRequest(postA, MarketingChannel.WhatsAppEstado, evoA, null, null))).Ok);
        }

        await using (var ctx = _fixture.CreateContext(b))
        {
            var svc = Svc(ctx, b, ub, files, Ahora);
            Assert.Empty(await svc.TableroAsync());
            Assert.Empty(await svc.ListarMediosAsync());
            Assert.Empty(await svc.ListarPublicacionesAsync());
            Assert.Empty(await svc.LineasEstadoAsync());
            Assert.Null(await svc.DetalleAsync(postA));
            Assert.False((await svc.MoverAsync(postA, MarketingPostStatus.Idea, 0)).Ok);
            // B no puede programar usando la linea de A.
            var propia = (await svc.GuardarPiezaAsync(new GuardarPiezaRequest(null, null, "B", "hola", null, null, null, null, null, null,
                Array.Empty<Guid>(), MarketingPostStatus.Listo))).Id!.Value;
            Assert.False((await svc.ProgramarAsync(new ProgramarPublicacionRequest(propia, MarketingChannel.WhatsAppEstado, evoA, null, null))).Ok);

            var fake = new FakePublisher();
            var q = new MarketingPublishService(ctx, new TestTenantContext(b), new[] { fake }, new FixedClock(Ahora));
            Assert.Equal(0, await q.PublishDueForTenantAsync(Ahora));
            Assert.Empty(fake.Requests);
        }
    }

    [Fact]
    public async Task VistasDeEstado_RegistraDeduplicaResuelveNombreYAisla()
    {
        // ADR-0219: el webhook de evo2 parcheado reporta quien vio cada parte del estado.
        var a = await SeedTenantAsync("Marketing Vistas A");
        var b = await SeedTenantAsync("Marketing Vistas B");
        var ua = await SeedUserAsync(a, "va");
        var ub = await SeedUserAsync(b, "vb");
        var evoA = await SeedLineAsync(a, WhatsAppProvider.Evolution);
        var otraA = await SeedLineAsync(a, WhatsAppProvider.Evolution);
        Guid pubId;
        await using (var ctx = _fixture.CreateContext(a))
        {
            var post = new MarketingPost { TenantId = a, Titulo = "Estado visto", Status = MarketingPostStatus.Publicado };
            ctx.MarketingPosts.Add(post);
            var pub = new MarketingPublication
            {
                TenantId = a,
                PostId = post.Id,
                Channel = MarketingChannel.WhatsAppEstado,
                WhatsAppLineId = evoA,
                ScheduledAtUtc = Ahora.AddHours(-2),
                Status = MarketingPublicationStatus.Publicada,
                PublicadaAtUtc = Ahora.AddHours(-2),
                PartesPublicadas = 2,
                ExternalIds = "3EB0AAA111,3EB0BBB222"
            };
            ctx.MarketingPublications.Add(pub);
            // Publicacion vieja (fuera de la ventana) con el mismo formato de id.
            var vieja = new MarketingPublication
            {
                TenantId = a,
                PostId = post.Id,
                Channel = MarketingChannel.WhatsAppEstado,
                WhatsAppLineId = evoA,
                ScheduledAtUtc = Ahora.AddDays(-10),
                Status = MarketingPublicationStatus.Publicada,
                PublicadaAtUtc = Ahora.AddDays(-10),
                PartesPublicadas = 1,
                ExternalIds = "3EB0OLD999"
            };
            ctx.MarketingPublications.Add(vieja);
            ctx.Conversations.Add(new Conversation
            {
                TenantId = a,
                ContactPhone = "573001112233",
                ContactName = "Lucia Rios",
                RemoteJid = "573001112233@s.whatsapp.net",
                WhatsAppLineId = evoA
            });
            // Lector con id privado que no ha conversado con la linea pero esta en el Directorio (texto libre).
            var empresa = new Tercero { TenantId = a, Nombre = "Ferreteria Andina", Tipo = TerceroTipo.Empresa };
            ctx.Terceros.Add(empresa);
            ctx.TerceroContactos.Add(new TerceroContacto
            {
                TenantId = a,
                TerceroId = empresa.Id,
                Nombre = "Mario Pena",
                Telefono = "+57 310 444 5566"
            });
            // Fijo de 7 digitos igual al final del celular de un lector: NO es la misma persona.
            ctx.TerceroContactos.Add(new TerceroContacto
            {
                TenantId = a,
                TerceroId = empresa.Id,
                Nombre = "Recepcion",
                Telefono = "7778899"
            });
            await ctx.SaveChangesAsync();
            pubId = pub.Id;
        }

        await using (var ctx = _fixture.CreateContext(a))
        {
            var rec = new MarketingStatusViewRecorder(ctx, new TestTenantContext(a), new FixedClock(Ahora));
            Assert.Equal(StatusViewOutcome.Registrada,
                await rec.RegistrarAsync(evoA, "3EB0AAA111", "573001112233:7@S.WHATSAPP.NET", Ahora.AddMinutes(-30)));
            // La misma persona viendo la segunda parte cuenta una sola vez.
            Assert.Equal(StatusViewOutcome.Duplicada, await rec.RegistrarAsync(evoA, "3EB0BBB222", "573001112233@s.whatsapp.net", null));
            Assert.Equal(StatusViewOutcome.Registrada, await rec.RegistrarAsync(evoA, "3EB0BBB222", "98765432101234@lid", null));
            // Id privado: primero llega sin telefono; luego Evolution ya conoce la pareja y la vista se completa.
            Assert.Equal(StatusViewOutcome.Registrada, await rec.RegistrarAsync(evoA, "3EB0AAA111", "11122233344455@lid", null));
            Assert.Equal(StatusViewOutcome.Duplicada,
                await rec.RegistrarAsync(evoA, "3EB0BBB222", "11122233344455@lid", null, "573104445566:0@s.whatsapp.net"));
            Assert.Equal(StatusViewOutcome.Registrada, await rec.RegistrarAsync(evoA, "3EB0AAA111", "573207778899@s.whatsapp.net", null));
            // Id ajeno, parcial, de otra linea o de una publicacion vieja: no cuenta.
            Assert.Equal(StatusViewOutcome.SinPublicacion, await rec.RegistrarAsync(evoA, "NOEXISTE", "573009999999@s.whatsapp.net", null));
            Assert.Equal(StatusViewOutcome.SinPublicacion, await rec.RegistrarAsync(evoA, "3EB0AAA", "573009999999@s.whatsapp.net", null));
            Assert.Equal(StatusViewOutcome.SinPublicacion, await rec.RegistrarAsync(otraA, "3EB0AAA111", "573009999999@s.whatsapp.net", null));
            Assert.Equal(StatusViewOutcome.SinPublicacion, await rec.RegistrarAsync(evoA, "3EB0OLD999", "573009999999@s.whatsapp.net", null));

            var svc = Svc(ctx, a, ua, new MemFiles(), Ahora);
            var lista = await svc.ListarPublicacionesAsync();
            Assert.Equal(4, lista.Single(p => p.Id == pubId).Vistas);
            var vistas = await svc.ListarVistasAsync(pubId);
            Assert.Equal(4, vistas.Count);
            Assert.Null(vistas.Single(v => v.Telefono == "573207778899").Nombre);
            var mario = vistas.Single(v => v.ViewerJid == "11122233344455@lid");
            Assert.Equal("573104445566", mario.Telefono);
            Assert.Equal("Mario Pena (Ferreteria Andina)", mario.Nombre);
            var lucia = vistas.Single(v => v.Telefono == "573001112233");
            Assert.Equal("Lucia Rios", lucia.Nombre);
            Assert.Equal("573001112233@s.whatsapp.net", lucia.ViewerJid);
            Assert.Equal(Ahora.AddMinutes(-30), lucia.VistoAtUtc);
            var privado = vistas.Single(v => v.ViewerJid == "98765432101234@lid");
            Assert.Null(privado.Telefono);
            Assert.Null(privado.Nombre);
            Assert.Equal(Ahora, privado.VistoAtUtc);
        }

        // Otro tenant: no registra sobre la publicacion de A ni ve sus vistas.
        await using (var ctx = _fixture.CreateContext(b))
        {
            var rec = new MarketingStatusViewRecorder(ctx, new TestTenantContext(b), new FixedClock(Ahora));
            Assert.Equal(StatusViewOutcome.SinPublicacion, await rec.RegistrarAsync(evoA, "3EB0AAA111", "573005555555@s.whatsapp.net", null));
            var svc = Svc(ctx, b, ub, new MemFiles(), Ahora);
            Assert.Empty(await svc.ListarVistasAsync(pubId));
        }
        await using (var ctx = _fixture.CreateContext(a))
        {
            Assert.Equal(4, await ctx.MarketingPublicationViews.CountAsync(v => v.PublicationId == pubId));
        }
    }

    // ---- Helpers ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private static MarketingService Svc(EcorexDbContext ctx, Guid tenantId, Usuario user, IFileStorageService files, DateTimeOffset now)
        => new(ctx, new TestTenantContext(tenantId, user.PlatformUserId), files, new FixedClock(now));

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@marketing.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedLineAsync(Guid tenantId, WhatsAppProvider provider)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var l = new WhatsAppLine { TenantId = tenantId, InstanceName = $"linea-{provider}-{Guid.NewGuid():N}"[..30], Provider = provider, Status = WhatsAppLineStatus.Connected };
        ctx.WhatsAppLines.Add(l);
        await ctx.SaveChangesAsync();
        return l.Id;
    }

    /// <summary>PNG minimo valido para el sniff y la lectura de dimensiones (firma + IHDR).</summary>
    private static MemoryStream Png(int w, int h)
    {
        var b = new byte[64];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(b, 0);
        b[16] = (byte)(w >> 24); b[17] = (byte)(w >> 16); b[18] = (byte)(w >> 8); b[19] = (byte)w;
        b[20] = (byte)(h >> 24); b[21] = (byte)(h >> 16); b[22] = (byte)(h >> 8); b[23] = (byte)h;
        return new MemoryStream(b);
    }

    private sealed class FakePublisher : IMarketingChannelPublisher
    {
        public MarketingChannel Channel => MarketingChannel.WhatsAppEstado;
        public List<MarketingPublishRequest> Requests { get; } = new();
        public Func<MarketingPublishRequest, MarketingPublishResult> Next { get; set; }
            = req => new MarketingPublishResult(true, Math.Max(1, req.Medios.Count), Array.Empty<string>(), null);

        public Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult(Next(request));
        }
    }

    /// <summary>Gestor de archivos en memoria (los metodos por stream usan la implementacion por defecto).</summary>
    private sealed class MemFiles : IFileStorageService
    {
        private readonly Dictionary<Guid, (StoredFileDto Dto, byte[] Bytes)> _files = new();
        public int Count => _files.Count;

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default)
        {
            var dto = new StoredFileDto(Guid.CreateVersion7(), request.Module, request.Ref1, request.Ref2, request.FileName,
                request.ContentType, request.Content.LongLength, DateTimeOffset.UtcNow, "Mem");
            _files[dto.Id] = (dto, request.Content);
            return Task.FromResult(dto);
        }
        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(_files.Values.Select(f => f.Dto).ToList());
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? f.Dto : null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? new FileStorageContent(f.Bytes, f.Dto.ContentType ?? "", f.Dto.FileName) : null);
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => ReadAsync(fileId, ct);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(_files.Remove(fileId));
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default)
            => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class MarketingModuleTests_Postgres : MarketingModuleTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MarketingModuleTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MarketingModuleTests_SqlServer : MarketingModuleTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MarketingModuleTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
