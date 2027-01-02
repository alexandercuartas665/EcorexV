using System.Text;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Traduccion del maestro, XML ilustrativo del pais por pais, mejora continua y enlace de aprobacion.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private async Task OtrasAsync(Escenario e, PtOpcionesOtras o)
    {
        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Otras opciones"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        foreach (var malo in new[] { o with { DiasTraduccion = 0 }, o with { EncargosAlerta = 1 }, o with { HorasEnlace = 200 } }) { Assert.False((await e.Par(e.Laura, (s, v) => s.GuardarOpcionesOtrasAsync(2025, v, malo))).Ok); }
        var r = await e.Par(e.Laura, (s, v) => s.GuardarOpcionesOtrasAsync(2025, v, o));
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Decision de la firma"))).Ok);
        await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025));
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v))).Ok);
    }

    [Fact]
    public async Task E11_TraduccionDelMaestro_YXmlIlustrativo()
    {
        var e = await EscenarioAsync("PTP Otras");
        var id = await e.CrearAsync(Nuevo("900123451") with { RolCbc = PtRolCbc.MatrizResidente, IngresosConsolidados = 9_000_000 * MM });
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.IdiomaMaestroAsync(id, v, true))).Ok); // lo decide el gerente o el socio
        Assert.Contains("espa\u00f1ol", (await Con(e, id, e.Gerente, (s, v) => s.PedirTraduccionAsync(id, v, e.Hoy))).Mensaje);
        await Bien(e, id, e.Gerente, (s, v) => s.IdiomaMaestroAsync(id, v, true));
        Assert.True((await Grupo(e, id)).Ingles);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { (await ctx.PtEncargos.SingleAsync(x => x.Id == id)).Estado = PtEncargoEstado.EnElaboracion; await ctx.SaveChangesAsync(); }
        Assert.Contains("posterior a hoy", (await Con(e, id, e.Gerente, (s, v) => s.PedirTraduccionAsync(id, v, e.Hoy.AddDays(1)))).Mensaje);
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.PedirTraduccionAsync(id, v, e.Hoy))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.PedirTraduccionAsync(id, v, new DateOnly(2026, 7, 1)));
        var g = await Grupo(e, id);
        // 20 habiles desde el miercoles 1 de julio, con el festivo del 20: jueves 30 si no lo hubiera, y el 13 tampoco cuenta si esta en la lista.
        Assert.Equal(new DateOnly(2026, 7, 1), g.TraduccionPedida);
        Assert.InRange(g.TraduccionVence!.Value, new DateOnly(2026, 7, 29), new DateOnly(2026, 8, 3));

        await Bien(e, id, e.Diego, (s, v) => s.AgregarJurisdiccionAsync(id, v, "Colombia"));
        var j = Assert.Single((await Grupo(e, id)).Jurisdicciones).Id;
        foreach (var c in PtCbc.Cifras) { await Bien(e, id, e.Diego, (s, v) => s.GuardarJurisdiccionAsync(id, v, j, c.Campo, "5")); }
        await Bien(e, id, e.Diego, (s, v) => s.GuardarEntidadCbcAsync(id, v, null, "Colombia", "Cliente & Nuevo", "900123451", [5]));
        Assert.Null(await e.Como(e.Diego, s => s.CbcXmlAsync(id))); // opcion apagada de inicio
        await OtrasAsync(e, new PtOpcionesOtras(XmlCbc: true));
        var f = (await e.Como(e.Diego, s => s.CbcXmlAsync(id)))!;
        using var lector = new StreamReader(f.Content, Encoding.UTF8);
        var xml = await lector.ReadToEndAsync();
        Assert.Contains("ILUSTRATIVO", xml);
        Assert.Contains("Cliente &amp; Nuevo", xml);
        Assert.Contains("ILUSTRATIVO", f.FileName);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("XML del pa\u00eds por pa\u00eds generado (ilustrativo"));
    }

    [Fact]
    public async Task E11_MejoraContinua_DeLaPropuestaALaVersion()
    {
        var (e, id) = await ActivoAsync("PTQ Mejora", Nuevo("900123451"));
        async Task<PtMejoraDto> Ver() => (await e.Como(e.Laura, s => s.MejoraAsync())).Single(x => x.Tipo == PtHallazgoTipo.Formato);
        async Task Hallazgo(Guid encargo)
        {
            await using var ctx = _fixture.CreateContext(e.Tenant);
            ctx.PtHallazgos.Add(new PtHallazgo { TenantId = e.Tenant, EncargoId = encargo, Severidad = PtSeveridad.C, Tipo = PtHallazgoTipo.Formato, Ubicacion = "Portada", Dice = "Falta el logo", Por = "Carla" });
            await ctx.SaveChangesAsync();
        }
        await Hallazgo(id);
        await Hallazgo(await e.CrearAsync(Nuevo("900555441")));
        Assert.False((await Ver()).Alerta);
        Assert.Contains("no se repite", (await e.Como(e.Diego, s => s.ProponerMejoraAsync(PtHallazgoTipo.Formato))).Mensaje);
        await OtrasAsync(e, new PtOpcionesOtras(EncargosAlerta: 2));
        Assert.True((await Ver()).SePropone);
        var r = await e.Como(e.Diego, s => s.ProponerMejoraAsync(PtHallazgoTipo.Formato));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("en curso", (await e.Como(e.Gerente, s => s.ProponerMejoraAsync(PtHallazgoTipo.Formato))).Mensaje);
        var p = (await Ver()).Propuesta!.Id;
        Assert.Contains("Solo metodolog\u00eda", (await e.Como(e.Sofia, s => s.AceptarMejoraAsync(p))).Mensaje);
        Assert.Equal(PtPropuestaEstado.Propuesta, (await Ver()).Propuesta!.Estado);

        // Devuelta por el socio se puede volver a proponer; aprobada, el protocolo la recoge sin perder lo anterior.
        foreach (var aprueba in new[] { false, true })
        {
            if (!aprueba) { Assert.True((await e.Como(e.Laura, s => s.AceptarMejoraAsync(p))).Ok); }
            else
            {
                Assert.True((await e.Como(e.Diego, s => s.ProponerMejoraAsync(PtHallazgoTipo.Formato))).Ok);
                var otra = (await Ver()).Propuesta!.Id;
                Assert.True((await e.Como(e.Laura, s => s.AceptarMejoraAsync(otra))).Ok);
            }
            var b = (await e.Como(e.Laura, s => s.BibliotecaAsync()))!;
            Assert.Equal((PtPropuestaEstado.EnAprobacion, (int?)b.Pendiente!.Numero), ((await Ver()).Propuesta!.Estado, (await Ver()).Propuesta!.VersionBiblioteca));
            var antes = b.Nodos.Single(n => n.Codigo == "A").Protocolo;
            Assert.True((await e.Como(e.Sofia, s => s.DecidirBibliotecaAsync(b.Pendiente.Numero, aprueba, aprueba ? null : "Precisar"))).Ok);
            Assert.Equal(aprueba ? PtPropuestaEstado.Aceptada : PtPropuestaEstado.Devuelta, (await Ver()).Propuesta!.Estado);
            var hoy = (await e.Como(e.Laura, s => s.BibliotecaAsync()))!.Nodos.Single(n => n.Codigo == "A").Protocolo;
            if (aprueba) { Assert.StartsWith(antes, hoy); Assert.Contains("separador de miles", hoy); } else { Assert.Equal(antes, hoy); }
        }
        Assert.Contains("ya lo dice", (await e.Como(e.Diego, s => s.ProponerMejoraAsync(PtHallazgoTipo.Formato))).Mensaje);
    }

    [Fact]
    public async Task E11_EnlaceDeAprobacion_EsPersonalVenceYSirveUnaVez()
    {
        var (e, id) = await ActivoAsync("PTR Enlace", Nuevo("900123451") with { GrupoMultinacional = false });
        var carla = await CalidadAsync(e);
        Assert.Contains("no hay una emisi\u00f3n", (await e.Como(e.Gerente, s => s.EnlazarAprobacionAsync(id))).Mensaje);
        await CandidatoAsync(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        await ConfirmadaSiHaceFalta(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));
        await DejarListoAsync(e, id, carla);
        async Task<Guid> Enlazar()
        {
            var r = await e.Como(e.Gerente, s => s.EnlazarAprobacionAsync(id));
            Assert.True(r.Ok, r.Mensaje);
            await using var ctx = _fixture.CreateContext(e.Tenant);
            var x = await ctx.PtEnlacesAprobacion.SingleAsync(z => z.EncargoId == id && z.CerradoEn == null);
            Assert.True(await ctx.Notifications.AnyAsync(n => n.LinkRoute == $"pt-aprobar/{x.Id}" && n.RecipientTenantUserId == e.Sofia.TenantUserId));
            return x.Id;
        }
        Assert.False((await e.Como(e.Diego, s => s.EnlazarAprobacionAsync(id))).Ok);
        var viejo = await Enlazar();
        var enlace = await Enlazar(); // pedir otro anula el anterior
        Assert.Contains("lo reemplaz\u00f3 otro", (await e.Como(e.Sofia, s => s.AprobacionAsync(viejo)))!.Problema);

        // Quien no es no ve nada del encargo, y queda anotado.
        var ajeno = (await e.Como(e.Gerente, s => s.AprobacionAsync(enlace)))!;
        Assert.Contains("personal de", ajeno.Problema);
        Assert.Equal(("", 0), (ajeno.Cliente, ajeno.Compuertas.Count));
        Assert.False((await e.Como(e.Gerente, s => s.DecidirAprobacionAsync(enlace, ajeno.Version, true, null))).Ok);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("Acceso denegado al enlace"));
        Assert.Null(await e.Como(e.Sofia, s => s.AprobacionAsync(Guid.NewGuid())));

        var d = (await e.Como(e.Sofia, s => s.AprobacionAsync(enlace)))!;
        Assert.Null(d.Problema);
        Assert.Empty(d.Faltas);
        Assert.NotEmpty(d.Compuertas);
        Assert.Contains("motivo", (await e.Como(e.Sofia, s => s.DecidirAprobacionAsync(enlace, d.Version, false, " "))).Mensaje);
        var r = await e.Como(e.Sofia, s => s.DecidirAprobacionAsync(enlace, d.Version, true, null));
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await Emision(e, id)).Aprobada);
        Assert.Contains("ya se us\u00f3", (await e.Como(e.Sofia, s => s.AprobacionAsync(enlace)))!.Problema);
        Assert.Contains("ya est\u00e1 aprobada", (await e.Como(e.Gerente, s => s.EnlazarAprobacionAsync(id))).Mensaje);

        // Vencido no decide.
        await Bien(e, id, e.Sofia, (s, v) => s.DevolverEmisionAsync(id, v, "Revisar la conclusion"));
        var tarde = await Enlazar();
        e.Hoy = e.Hoy.AddDays(2);
        Assert.Contains("venci\u00f3", (await e.Como(e.Sofia, s => s.DecidirAprobacionAsync(tarde, 0, true, null))).Mensaje);
        Assert.False((await Emision(e, id)).Aprobada);
    }
}
