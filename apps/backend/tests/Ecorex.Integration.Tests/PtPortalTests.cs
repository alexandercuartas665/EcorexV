using Ecorex.Application.Common;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>ADR-0269, portal del cliente. Casos del manual: C05, H01, H05, H06, H11, H12, H15 y NV-D04, los avisos y la bandeja de correos.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    [Fact]
    public async Task H01_H12_ElPortalMuestraSoloLoDeLaPersona()
    {
        var (e, id) = await ActivoAsync("PTP Inicio");
        var ajeno = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(ajeno, (s, v) => s.ActivarAsync(ajeno, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.MAT, PtForm.F4);

        var p = await e.Form(mario, s => s.PortalAsync());
        var x = Assert.Single(p.Encargos);
        Assert.Equal((id, false, e.Hoy), (x.Insumos.EncargoId, x.Cerrado, p.Hoy));
        Assert.Empty(p.Avisos); // se activo antes de darle acceso
        Assert.All(x.Insumos.Formularios.Where(f => f.Estado == PtFormEstado.Pendiente), f => Assert.Equal(0, f.Avance)); // tampoco el F4 sin prestamos
        Assert.Equal(new DateOnly(2026, 9, 9), x.Proxima!.Vence);
        Assert.Contains(p.Eventos, v => v.Fecha == new DateOnly(2026, 9, 9) && v.Texto.StartsWith("Vence: ") && v.Tono == PtPortalTono.Azul);
        Assert.Contains(p.Eventos, v => v.Tono == PtPortalTono.Ambar && v.Fecha == x.Solicitud);
        Assert.DoesNotContain(p.Eventos, v => v.EncargoId == ajeno);
        Assert.Contains(new DateOnly(2026, 7, 20), p.Festivos);

        // Faltan diez dias habiles o menos: en rojo.
        e.Hoy = new DateOnly(2026, 8, 28);
        Assert.Contains((await e.Form(mario, s => s.PortalAsync())).Eventos, v => v.Fecha == new DateOnly(2026, 9, 9) && v.Tono == PtPortalTono.Rojo);
        e.Hoy = new DateOnly(2026, 7, 15);

        // Paula sabe que los demas existen, pero no abre ni sus respuestas ni sus archivos.
        var suyos = Assert.Single((await e.Form(paula, s => s.PortalAsync())).Encargos).Insumos.Formularios;
        Assert.Equal(new[] { PtForm.F4, PtForm.MAT }.Order(), suyos.Where(f => f.Abre).Select(f => f.Clave).Order());
        Assert.Null(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F1)));
        Assert.NotNull(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F4)));

        // La firma no tiene portal, y un encargo sin formularios asignados no le aparece al colaborador.
        Assert.Empty((await e.Form(e.Gerente, s => s.PortalAsync())).Encargos);
        var suelto = await ClienteAsync(e, id, "Suelto", PtAccesoRol.Colaborador);
        Assert.Empty((await e.Form(suelto, s => s.PortalAsync())).Encargos);
        Assert.Null(await e.Form(suelto, s => s.InsumosAsync(id)));
    }

    [Fact]
    public async Task UnExternoSinAccesoAPt_NoVeNadaAunqueTengaRolDeLaFirma()
    {
        var (e, id) = await ActivoAsync("PTP Externo");
        var extrano = await SeedUserAsync(e.Tenant, "Extrano", TenantRole.Advisor);
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            foreach (var u in await ctx.TenantUsers.Where(u => u.Id == extrano.TenantUserId || u.Id == e.Diego.TenantUserId).ToListAsync()) { u.ExternalPortal = PtFormulariosService.Modulo; }
            await ctx.SaveChangesAsync();
        }
        foreach (var u in new[] { extrano, e.Diego })
        {
            Assert.Null(await e.Form(u, s => s.InsumosAsync(id)));
            Assert.Null(await e.Form(u, s => s.AbrirAsync(id, PtForm.F1)));
            Assert.Empty(await e.Form(u, s => s.AccesosAsync(id)));
            Assert.Contains("no encontrado", (await e.Form(u, s => s.AceptarAsync(id, PtForm.F1, 0))).Mensaje);
        }
    }

    [Fact]
    public async Task H06_ElArchivoAjenoNoAbreYQuedaEnLaBitacoraDelDueno()
    {
        var (e, id) = await ActivoAsync("PTP Ajeno");
        var otro = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(otro, (s, v) => s.ActivarAsync(otro, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var vecino = await ClienteAsync(e, otro, "Vecino", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        Assert.True((await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, 0, "contratos", "contrato.pdf", new MemoryStream([1, 2, 3])))).Ok);
        var a = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["contratos"].Id;

        Assert.Null(await e.Form(vecino, s => s.ArchivoAsync(a, "10.0.0.7")));
        Assert.Null(await e.Form(paula, s => s.ArchivoAsync(a, "10.0.0.8")));
        Assert.NotNull(await e.Form(mario, s => s.ArchivoAsync(a, "10.0.0.9")));
        await e.EscribirIntentosAsync();
        var b = (await e.Ficha(id)).Bitacora.Where(x => x.Texto.StartsWith("Intento bloqueado de abrir el archivo RI-01", StringComparison.Ordinal)).ToList();
        Assert.Equal(["Paula", "Vecino"], b.Select(x => x.Por).Order());
        Assert.Contains(b, x => x.Texto.EndsWith("IP 10.0.0.7", StringComparison.Ordinal));
        Assert.DoesNotContain((await e.Ficha(otro)).Bitacora, x => x.Texto.Contains("RI-01"));
    }

    [Fact]
    public async Task H05_C05_InvitaElAdministradorYElExternoLlevaFecha()
    {
        var (e, id) = await ActivoAsync("PTP Equipo");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        var helga = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F6);
        var elena = new PtInvitar(" Elena Externa ", "Elena@Asesores.test", true, null, [PtForm.F2]);

        Task<PtResult> Invita(Usuario u, PtInvitar i) => e.Form(u, s => s.InvitarAsync(id, i));
        foreach (var u in new[] { e.Gerente, paula, helga }) { Assert.Contains("Solo el administrador", (await Invita(u, elena with { Hasta = e.Hoy.AddDays(9) })).Mensaje); }
        Assert.Equal("Un invitado externo necesita fecha de vencimiento del acceso", (await Invita(mario, elena)).Mensaje); // sin codigos internos
        Assert.Contains("posterior a hoy", (await Invita(mario, elena with { Hasta = e.Hoy })).Mensaje);
        Assert.Contains("al menos una", (await Invita(mario, elena with { Hasta = e.Hoy.AddDays(9), Formularios = [] })).Mensaje);
        Assert.Contains("correo v\u00e1lido", (await Invita(mario, elena with { Hasta = e.Hoy.AddDays(9), Correo = "elena" })).Mensaje);
        var r = await Invita(mario, elena with { Hasta = new DateOnly(2026, 9, 30) });
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("ya est\u00e1 invitado", (await Invita(mario, elena with { Hasta = new DateOnly(2026, 9, 30) })).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("invit\u00f3 a Elena Externa (externo hasta el 30/09/2026)"));

        // La ven la firma y el administrador; nadie mas. La invitacion no abre nada ni crea cuentas.
        foreach (var u in new[] { e.Gerente, mario })
        {
            var i = (await e.Form(u, s => s.AccesosAsync(id))).Single(a => a.Invitada);
            Assert.Equal(("Elena Externa", "elena@asesores.test", PtAccesoRol.Externo, false), (i.Nombre, i.Correo, i.Rol, i.Vencido));
        }
        Assert.Empty(await e.Form(paula, s => s.AccesosAsync(id)));
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            Assert.False(await ctx.TenantUsers.AnyAsync(u => u.Email == "elena@asesores.test"));
            Assert.Single(await ctx.Notifications.Where(n => n.RecipientTenantUserId == e.Gerente.TenantUserId && n.Title.Contains("dio acceso")).ToListAsync());
            (await ctx.PtAccesos.SingleAsync(a => a.TenantUserId == helga.TenantUserId)).VenceEl = e.Hoy.AddDays(-1);
            (await ctx.TenantUsers.SingleAsync(u => u.Id == helga.TenantUserId)).AccessExpiresAt = PtZona.Fin(e.Hoy.AddDays(-1));
            await ctx.SaveChangesAsync();
        }

        // Entregables: los ve el administrador y el colaborador; el invitado externo no.
        Assert.True((await e.Form(mario, s => s.PortalAsync())).ConEntregables);
        Assert.True((await e.Form(paula, s => s.PortalAsync())).ConEntregables);

        // El externo vencido se queda por fuera hasta que el administrador lo renueve.
        Assert.Empty((await e.Form(helga, s => s.PortalAsync())).Encargos);
        var h = (await e.Form(mario, s => s.AccesosAsync(id))).Single(a => a.Vencido);
        Assert.Contains("Solo el administrador", (await e.Form(e.Gerente, s => s.RenovarAccesoAsync(h.Id, e.Hoy.AddDays(5)))).Mensaje);
        Assert.Contains("posterior a hoy", (await e.Form(mario, s => s.RenovarAccesoAsync(h.Id, e.Hoy))).Mensaje);
        Assert.True((await e.Form(mario, s => s.RenovarAccesoAsync(h.Id, new DateOnly(2026, 9, 30)))).Ok);
        Assert.False(Assert.Single((await e.Form(helga, s => s.PortalAsync())).Encargos).VeEntregables);
        Assert.False((await e.Form(helga, s => s.PortalAsync())).ConEntregables);
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            Assert.Equal(new DateTimeOffset(2026, 10, 1, 5, 0, 0, TimeSpan.Zero), (await ctx.TenantUsers.SingleAsync(u => u.Id == helga.TenantUserId)).AccessExpiresAt);
        }
    }

    [Fact]
    public async Task ElAdministradorAnulaQuitaYCambiaSecciones()
    {
        var (e, id) = await ActivoAsync("PTP Retiros");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        var luis = await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        var rita = new PtInvitar("Rita", "rita@revisora.test", true, e.Hoy.AddDays(30), [PtForm.F3]);
        async Task<PtAccesoDto?> De(string n) => (await e.Form(mario, s => s.AccesosAsync(id))).SingleOrDefault(a => a.Nombre == n);
        Task<PtResult> Quita(Usuario u, PtAccesoDto a) => e.Form(u, s => s.QuitarAccesoAsync(id, a.Id, a.Invitada));
        Task<PtResult> Cambia(Usuario u, PtAccesoDto a, params PtForm[] ks) => e.Form(u, s => s.CambiarSeccionesAsync(id, a.Id, a.Invitada, ks));

        // La invitacion: se corrige, se anula y el mismo correo se puede volver a invitar.
        var inv = await e.Form(mario, s => s.InvitarAsync(id, rita));
        Assert.True(inv.Ok, inv.Mensaje);
        var i = (await De("Rita"))!;
        foreach (var u in new[] { e.Gerente, paula, luis }) { Assert.Contains("Solo el administrador", (await Quita(u, i)).Mensaje); Assert.Contains("Solo el administrador", (await Cambia(u, i, PtForm.F1)).Mensaje); }
        Assert.Contains("al menos una", (await Cambia(mario, i)).Mensaje);
        Assert.True((await Cambia(mario, i, PtForm.F2, PtForm.F1)).Ok);
        Assert.Equal([PtForm.F1, PtForm.F2], (await De("Rita"))!.Formularios);
        Assert.True((await Quita(mario, i)).Ok);
        Assert.Null(await De("Rita"));
        Assert.Contains("no encontrada", (await Quita(mario, i)).Mensaje);
        Assert.True((await e.Form(mario, s => s.InvitarAsync(id, rita with { Nombre = "Rita R" }))).Ok);
        Assert.Equal([PtForm.F3], (await De("Rita R"))!.Formularios);

        // El acceso activo: cambia lo que abre, y al quitarlo deja de entrar enseguida.
        var p = (await De("Paula"))!;
        Assert.True((await Cambia(mario, p, PtForm.F2)).Ok);
        Assert.NotNull(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F2)));
        Assert.Null(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F4)));
        Assert.True((await Quita(mario, p)).Ok);
        Assert.Empty((await e.Form(paula, s => s.PortalAsync())).Encargos);
        Assert.True((await Quita(mario, (await De("Luis"))!)).Ok);
        Assert.Empty((await e.Form(luis, s => s.PortalAsync())).Encargos);
        Assert.Contains("lo cambia la firma", (await Quita(mario, (await De("Mario"))!)).Mensaje);

        // Conserva su cuenta: al invitarla de nuevo entra, solo con lo que se le da ahora.
        var r = await e.Form(mario, s => s.InvitarAsync(id, new PtInvitar("Paula", p.Correo, false, null, [PtForm.F1])));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("vuelve a entrar", r.Mensaje);
        Assert.Equal((false, 1), ((await De("Paula"))!.Invitada, (await De("Paula"))!.Formularios.Count));
        Assert.NotNull(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F1)));
        Assert.Null(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F2)));

        var b = (await e.Ficha(id)).Bitacora.Select(x => x.Texto).ToList();
        Assert.Contains("Mario cambi\u00f3 las secciones de Paula: F4 -> F2", b);
        Assert.Contains("Mario anul\u00f3 la invitaci\u00f3n de Rita (rita@revisora.test)", b);
        Assert.Contains(b, x => x.StartsWith("Mario quit\u00f3 a Paula (", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NVD04_ElClienteNuncaQuedaSinAdministrador()
    {
        var (e, id) = await ActivoAsync("PTP Administrador");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F6);
        Assert.True((await e.Form(mario, s => s.InvitarAsync(id, new PtInvitar("Tomas", "tomas@empresa.test", false, null, [PtForm.F1])))).Ok);
        var xs = await e.Form(e.Gerente, s => s.AccesosAsync(id));
        Guid Id(string n) => xs.Single(a => a.Nombre == n).Id;

        Assert.Contains("gerente o el socio", (await e.Form(e.Diego, s => s.RevocarAdministradorAsync(id, Id("Mario"), "x"))).Mensaje);
        Assert.False((await e.Form(mario, s => s.TransferirAdministradorAsync(id, Id("Mario"), Id("Paula"), "x"))).Ok);
        Assert.Contains("quedar\u00eda sin administrador", (await e.Form(e.Gerente, s => s.RevocarAdministradorAsync(id, Id("Mario"), null))).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Intento bloqueado", StringComparison.Ordinal) && b.Texto.Contains("\u00fanico administrador"));
        Assert.Contains("externo no puede", (await e.Form(e.Gerente, s => s.TransferirAdministradorAsync(id, Id("Mario"), Id("Helga"), "x"))).Mensaje);

        Assert.Contains("motivo", (await e.Form(e.Gerente, s => s.TransferirAdministradorAsync(id, Id("Mario"), Id("Paula"), " "))).Mensaje);
        var r = await e.Form(e.Gerente, s => s.TransferirAdministradorAsync(id, Id("Mario"), Id("Paula"), "Mario se retira"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.EndsWith("Motivo: Mario se retira", StringComparison.Ordinal));
        Assert.Empty((await e.Form(mario, s => s.PortalAsync())).Encargos);
        Assert.NotNull(await e.Form(paula, s => s.AbrirAsync(id, PtForm.F1)));
        xs = await e.Form(paula, s => s.AccesosAsync(id));
        Assert.Contains(xs, a => a is { Invitada: true, Nombre: "Tomas" });
        Assert.DoesNotContain(xs, a => a.Nombre == "Mario");
    }

    [Fact]
    public async Task Devolucion_AvisaAlClienteYDejaDeVerseAlReenviar()
    {
        var (e, id) = await ActivoAsync("PTP Avisos");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        await EnviarAsync(e, id, PtForm.F1, mario);
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.F1, v, "Falta detallar 1.800 millones de ventas"))).Ok);

        var p = await e.Form(mario, s => s.PortalAsync());
        var a = Assert.Single(p.Avisos);
        Assert.Equal((false, id, (PtForm?)PtForm.F1), (a.Leido, a.EncargoId, a.Formulario));
        Assert.Equal(e.Hoy, DateOnly.FromDateTime(a.Fecha.UtcDateTime)); // el reloj del modulo, no el del equipo
        Assert.Contains("1.800", p.Encargos[0].Insumos.Formularios.Single(f => f.Clave == PtForm.F1).Devolucion);
        // Paula no diligencia el F1: ni aviso ni observacion.
        p = await e.Form(paula, s => s.PortalAsync());
        Assert.Empty(p.Avisos);
        Assert.Null(p.Encargos[0].Insumos.Formularios.Single(f => f.Clave == PtForm.F1).Devolucion);

        await e.Form(paula, async s => { await s.MarcarLeidosAsync(a.Id); return true; }); // el de otro no se toca
        Assert.False((await e.Form(mario, s => s.PortalAsync())).Avisos[0].Leido);
        await e.Form(mario, async s => { await s.MarcarLeidosAsync(null); return true; });
        Assert.True((await e.Form(mario, s => s.PortalAsync())).Avisos[0].Leido);

        // El correo no lleva lo que escribio la firma (RN-PT-96).
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var c = Assert.Single(await ctx.PtCorreos.Where(x => x.EncargoId == id).ToListAsync());
            Assert.Equal((mario.TenantUserId, PtCorreoEstado.Pendiente, $"pt-portal?id={id}&f=F1"), (c.TenantUserId, c.Estado, c.Ruta));
            Assert.DoesNotContain("1.800", c.Asunto + c.Texto);
        }

        var v1 = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, v1, true))).Ok);
        Assert.Null((await e.Form(mario, s => s.AbrirAsync(id, PtForm.F1)))!.Item.Devolucion);
        Assert.Null((await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F1)))!.Item.Devolucion);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("1.800")); // el historial la conserva

        // Un aviso que nadie abrio queda atendido al reenviar: ya se hizo lo que pedia.
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.F1, v, "Otra correccion"))).Ok);
        Assert.Single((await e.Form(mario, s => s.PortalAsync())).Avisos, x => !x.Leido);
        var v2 = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, v2, true))).Ok);
        Assert.DoesNotContain((await e.Form(mario, s => s.PortalAsync())).Avisos, x => !x.Leido);
    }

    [Fact]
    public async Task Recordatorios_LeLleganAQuienTieneAlgoPendiente()
    {
        var (e, id) = await ActivoAsync("PTP Recordatorios");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F4);
        var rita = await ClienteAsync(e, id, "Rita", PtAccesoRol.Colaborador, PtForm.F1);
        await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        await EnviarAsync(e, id, PtForm.F1, rita); // Rita ya cumplio

        foreach (var (dia, veces) in new[] { (new DateOnly(2026, 9, 2), 1), (new DateOnly(2026, 9, 2), 1), (new DateOnly(2026, 9, 6), 2), (new DateOnly(2026, 9, 8), 3) })
        {
            e.Hoy = dia;
            await e.ProcesoAsync();
            await using var ctx = _fixture.CreateContext(e.Tenant);
            var cs = await ctx.PtCorreos.Where(c => c.Texto.StartsWith("Vencen ante la DIAN")).ToListAsync();
            Assert.Equal(veces, cs.Count(c => c.TenantUserId == mario.TenantUserId));
            Assert.Equal(veces, cs.Count(c => c.TenantUserId == paula.TenantUserId));
            Assert.Equal(veces * 2, cs.Count);
        }
        Assert.StartsWith("Ma\u00f1ana vencen", (await e.Form(mario, s => s.PortalAsync())).Avisos.Where(a => a.Titulo.Contains("vencen")).MaxBy(a => a.Fecha)!.Titulo);

        // Cambiar la fecha limite tambien se avisa, sin el motivo.
        e.Hoy = new DateOnly(2026, 7, 20);
        Assert.True((await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 8, 6), "Cierre contable"))).Ok);
        var x = (await e.Form(paula, s => s.PortalAsync()));
        Assert.Contains(x.Avisos, a => a.Texto.Contains("06/08/2026") && !a.Texto.Contains("Cierre"));
        Assert.Equal("Cierre contable", x.Encargos[0].MotivoLimite);
    }

    [Fact]
    public async Task Correos_NoSalenSinActivarloYCadaUnoSaleUnaVez()
    {
        var (e, id) = await ActivoAsync("PTP Correos");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.True((await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 8, 6), "Cierre"))).Ok);
        var buzon = new Buzon();
        Assert.Equal(0, await e.CorreosAsync(buzon, new PtCorreoOpciones()));
        Assert.Empty(buzon.Enviados);

        var prueba = new PtCorreoOpciones(true, "prueba@firma.test");
        Assert.Equal(1, await e.CorreosAsync(buzon, prueba));
        Assert.Equal(0, await e.CorreosAsync(buzon, prueba));
        var (para, asunto, html) = Assert.Single(buzon.Enviados);
        Assert.Equal("prueba@firma.test", para);
        Assert.StartsWith("[Prueba para ", asunto);
        Assert.Contains($"https://app.test/pt-portal?id={id}", html);

        // Lo viejo no sale de golpe, y lo que falla queda anotado sin repetirse.
        Assert.True((await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 8, 7), "Cierre 2"))).Ok);
        e.Hoy = e.Hoy.AddDays(3);
        Assert.Equal(0, await e.CorreosAsync(buzon, new PtCorreoOpciones(true)));
        Assert.True((await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 8, 10), "Cierre 3"))).Ok);
        buzon.Falla = true;
        Assert.Equal(0, await e.CorreosAsync(buzon, new PtCorreoOpciones(true)));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal([PtCorreoEstado.Enviado, PtCorreoEstado.Pendiente, PtCorreoEstado.Fallido],
            (await ctx.PtCorreos.Where(c => c.TenantUserId == mario.TenantUserId).OrderBy(c => c.CreatedAt).ToListAsync()).Select(c => c.Estado));
    }

    [Fact]
    public async Task LaTareaLlevaElBotonDelEncargo()
    {
        var (e, id) = await ActivoAsync("PTP Enlace");
        e.Hoy = new DateOnly(2026, 8, 20);
        Assert.NotEmpty((await e.ProcesoAsync()).Disparadas);
        var tarea = Prog(await e.Ficha(id), PtObligacion.DI).TareaId;
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var codigo = (await e.Ficha(id)).Codigo;
        var links = new TaskFlowLinkService(_fixture.CreateFactory(e.Tenant));
        Assert.Equal([new TaskModuleLinkDto($"/pt-encargos?id={id}&t=formularios", $"{codigo} \u00b7 Formularios")], (await links.GetAsync(tarea!.Value, e.Gerente.TenantUserId)).Modules);
        Assert.False(await ctx.TaskItemActivities.AnyAsync(a => a.TaskItemId == tarea && a.Type == TaskActivityType.Comment)); // el boton reemplaza al comentario

        var ev = await e.Como(e.Gerente, s => s.CalendarioAsync(new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 31)));
        Assert.Contains(ev, x => x.Tipo == PtEventoTipo.Aviso && x.Fecha == new DateOnly(2026, 7, 31) && x.Texto.StartsWith("Insumos \u00b7 ", StringComparison.Ordinal));
        Assert.DoesNotContain((await e.Form(await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador), s => s.PortalAsync())).Eventos, x => x.Fecha == new DateOnly(2026, 7, 31));
    }

    private sealed class Enlaces : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => "https://app.test" + pathOrUrl;
    }

    private sealed class Buzon : IEmailSender
    {
        public List<(string Para, string Asunto, string Html)> Enviados { get; } = [];
        public bool Falla { get; set; }

        public Task<EmailSendResult> SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            if (Falla) { return Task.FromResult(new EmailSendResult(false, "rechazado")); }
            Enviados.Add((toEmail, subject, System.Net.WebUtility.HtmlDecode(htmlBody)));
            return Task.FromResult(new EmailSendResult(true, null));
        }
    }

    private sealed partial class Escenario
    {
        public async Task<int> CorreosAsync(IEmailSender buzon, PtCorreoOpciones o)
        {
            await using var ctx = fixture.CreateContext(tenant);
            return await new PtCorreos(ctx, buzon, new Enlaces(), new PtReloj(new Reloj(Hoy), []), o, NullLogger<PtCorreos>.Instance).EnviarPendientesAsync();
        }
    }
}
