using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Calidad, compuerta C-EMI, publicacion, entregables, acuses y cierre (RN-PT-89 a 97, 105 y 106).</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static async Task<PtEmisionDto> Emision(Escenario e, Guid id) => (await e.Como(e.Gerente, s => s.EmisionAsync(id)))!;

    private async Task<Usuario> CalidadAsync(Escenario e)
    {
        var u = await SeedUserAsync(e.Tenant, "Carla", TenantRole.Advisor);
        Assert.True((await e.Parametros(e.Admin, s => s.AsignarRolAsync(u.TenantUserId, PtRol.Calidad))).Ok);
        return u;
    }

    private static async Task<PtResult> Con(Escenario e, Guid id, Usuario u, Func<IPtEncargosService, long, Task<PtResult>> f) { var v = (await e.Ficha(id)).Version; return await e.Como(u, s => f(s, v)); }
    private static async Task Bien(Escenario e, Guid id, Usuario u, Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await Con(e, id, u, f); Assert.True(r.Ok, r.Mensaje); }

    /// <summary>Informe local en Candidato, escrito y aprobado por Diego.</summary>
    private async Task CandidatoAsync(Escenario e, Guid id)
    {
        await ListoParaDocumentarAsync(e, id);
        Assert.True((await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0))).Ok);
        await AprobarSeccionesAsync(e, id);
    }

    private static async Task AprobarSeccionesAsync(Escenario e, Guid id)
    {
        async Task En(string codigo, Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await EnSeccion(e, id, codigo, f); Assert.True(r.Ok, $"{codigo}: {r.Mensaje}"); }
        var d = await Documento(e, id);
        foreach (var codigo in d.Secciones.Select(s => s.Nodo.Codigo))
        {
            while ((await Seccion(e, id, codigo)).Marcas.Count > 0) { await En(codigo, (s, v) => s.ValidarMarcaAsync(id, codigo, v, 0, "Dato validado.", d.Soportes[0].Id)); }
            if ((await Seccion(e, id, codigo)).Estado == PtSeccionEstado.Borrador) { await En(codigo, (s, v) => s.AceptarSeccionAsync(id, codigo, v)); }
            if ((await Seccion(e, id, codigo)).Estado == PtSeccionEstado.EnRevision) { await En(codigo, (s, v) => s.AprobarSeccionAsync(id, codigo, v)); }
        }
        var r = await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id));
        Assert.True(r.Ok, r.Mensaje);
    }

    private static MemoryStream Pdf() => new("%PDF-1.7 acuse simulado"u8.ToArray());

    [Fact]
    public async Task NvB01_ReabrirConLaEmisionAprobada_AvisaDeCEmiYDelPaquete()
    {
        var (e, id) = await ActivoAsync("PTK Impacto", Nuevo("900123451") with { GrupoMultinacional = false });
        var carla = await CalidadAsync(e);
        await CandidatoAsync(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        await DejarListoAsync(e, id, carla);
        Task<IReadOnlyList<string>> Impacto(PtForm k) => e.Como(e.Gerente, s => s.ImpactoReaperturaAsync(id, k));
        Assert.DoesNotContain(await Impacto(PtForm.F1), x => x.Contains("C-EMI")); // aun sin aprobar
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));

        foreach (var k in new[] { PtForm.F1, PtForm.F3, PtForm.MAT }) { Assert.Contains(await Impacto(k), x => x.StartsWith("C-EMI queda sin efecto", StringComparison.Ordinal)); }
        Assert.Contains(await Impacto(PtForm.F1), x => x.Contains("Paquete 1125") && x.Contains("casilla 87"));
        Assert.Contains(await Impacto(PtForm.MAT), x => x.Contains("Paquete 1125") && x.Contains("lo que se declara"));
        Assert.DoesNotContain(await Impacto(PtForm.F3), x => x.Contains("Paquete 1125"));
        Assert.True((await Emision(e, id)).Aprobada); // mirar no cambia nada

        var r = await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.ReabrirAsync(id, PtForm.F3, v, "Falta un segmento"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await Emision(e, id)).Aprobada);
        Assert.Equal(PtEncargoEstado.EnRevisionCalidad, (await e.Ficha(id)).Estado);
        Assert.True((await e.Form(e.Sofia, s => s.InsumosAsync(id)))!.Arr.Reaprobar);
        Assert.Null(Prog(await e.Ficha(id), PtObligacion.DI).TareaId); // su tarea aun no se dispara
        Assert.Equal("C_EMI", await PasoActualAsync(e, id, PtObligacion.IL));
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v))).Ok);

        // Corregido y aceptado el F3, el camino vuelve a cerrarse hasta la emision.
        var mario = await ClienteAsync(e, id, "Mario Corrige", PtAccesoRol.Administrador);
        var ver = await VersionAsync(e, id, PtForm.F3);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, ver, true))).Ok);
        r = await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.F3, v));
        Assert.True(r.Ok, r.Mensaje);
        r = await ArrAsync(e, id, e.Sofia);
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await e.Ficha(id)).Reaprobar); // aprobada de nuevo, la marca se quita
        Assert.Equal("C_EMI", await PasoActualAsync(e, id, PtObligacion.IL));
        await DejarListoAsync(e, id, carla);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        Assert.Equal("Presentar", await PasoActualAsync(e, id, PtObligacion.IL));
    }

    [Fact]
    public async Task E8_DeLaCalidadAlCierre()
    {
        var (e, id) = await ActivoAsync("PTK Emision", Nuevo("900123451") with { GrupoMultinacional = false });
        Assert.Equal([PtObligacion.DI, PtObligacion.IL], (await Emision(e, id)).Obligaciones.Select(o => o.Obligacion));
        var carla = await CalidadAsync(e);
        await CandidatoAsync(e, id);
        var lina = await ClienteAsync(e, id, "Lina", PtAccesoRol.Lector);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F1);
        var helga = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F1);

        // Sin revision ni paquete no hay emision.
        var d = await Emision(e, id);
        Assert.Contains(d.Faltas, f => f.Contains("revisi\u00f3n de calidad"));
        Assert.Contains(d.Faltas, f => f.Contains("paquete 1125"));
        Assert.StartsWith("C-EMI bloqueada", (await Con(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v))).Mensaje);
        await Bien(e, id, e.Diego, (s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        await ConfirmadaSiHaceFalta(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));

        // El hallazgo exige soporte, capa y rol de calidad.
        var ri = d.Soportes[0].Id;
        PtHallazgoNuevo nuevo = new(1, PtSeveridad.A, PtHallazgoTipo.Rango, ri, "Tabla 3.10", "La mediana no coincide", "Hoja de calculo", "Cambia el ajuste", "Corregir la tabla");
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.RegistrarHallazgoAsync(id, v, nuevo))).Ok);
        Assert.Contains("RN-PT-91", (await Con(e, id, carla, (s, v) => s.RegistrarHallazgoAsync(id, v, nuevo with { ArchivoId = null }))).Mensaje);
        Assert.Contains("C-EXT", (await Con(e, id, carla, (s, v) => s.RegistrarHallazgoAsync(id, v, nuevo with { Capa = 6 }))).Mensaje);
        Assert.False((await Con(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, " "))).Ok);
        await Bien(e, id, carla, (s, v) => s.RegistrarHallazgoAsync(id, v, nuevo));
        await Bien(e, id, carla, (s, v) => s.RegistrarHallazgoAsync(id, v, nuevo with { Severidad = PtSeveridad.B, Ubicacion = "Seccion 2" }));
        await Bien(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "Hay un critico"));
        d = await Emision(e, id);
        Assert.Equal((PtColor.Rojo, 1, true), (d.Semaforo, d.Rondas.Count, d.Rondas[0].Vigente));
        Assert.Equal(["C1-1", "C1-2"], d.Hallazgos.Select(h => h.Codigo));
        Assert.Contains(d.Faltas, f => f.Contains("RN-PT-92") && f.Contains("C1-1"));
        Assert.Equal(PtEncargoEstado.EnRevisionCalidad, (await e.Ficha(id)).Estado);
        Assert.Contains("Nada cambi", (await Con(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "Otra"))).Mensaje);

        // El critico se cierra con evidencia; el mayor lo acepta el socio con motivo suficiente.
        var (critico, mayor) = (d.Hallazgos[0].Id, d.Hallazgos[1].Id);
        Assert.False((await Con(e, id, carla, (s, v) => s.CerrarHallazgoAsync(id, v, critico, " "))).Ok);
        Assert.False((await Con(e, id, carla, (s, v) => s.HallazgoParcialAsync(id, v, critico, "La tabla", null))).Ok);
        await Bien(e, id, carla, (s, v) => s.HallazgoParcialAsync(id, v, critico, "La tabla", "El texto"));
        Assert.Equal(PtColor.Rojo, (await Emision(e, id)).Semaforo);
        await Bien(e, id, carla, (s, v) => s.CerrarHallazgoAsync(id, v, critico, "Tabla y texto corregidos"));
        Assert.False((await Con(e, id, carla, (s, v) => s.AceptarHallazgoAsync(id, v, mayor, "Una explicacion suficientemente larga"))).Ok);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.AceptarHallazgoAsync(id, v, mayor, "Corta"))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.AceptarHallazgoAsync(id, v, mayor, "No cambia el resultado del analisis"));
        Assert.Contains((await Emision(e, id)).Faltas, f => f.Contains("perdi\u00f3 efecto"));
        await Bien(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "Sin pendientes"));
        d = await Emision(e, id);
        Assert.Equal([], d.Faltas);
        Assert.Equal((PtColor.Verde, 2), (d.Semaforo, d.Rondas.Count));

        // Solo el socio aprueba; un cambio posterior tumba la aprobacion (RN-PT-105).
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.AprobarEmisionAsync(id, v))).Ok);
        Assert.Contains("C-EMI", (await Con(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v))).Mensaje);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        Assert.Equal(PtEncargoEstado.EmisionAprobada, (await e.Ficha(id)).Estado);
        Assert.Equal("Presentar", await PasoActualAsync(e, id, PtObligacion.IL));
        Assert.Equal(TaskAdvanceOutcome.Deny, (await e.VeredictoAsync(Prog(await e.Ficha(id), PtObligacion.IL).TareaId!.Value, TaskAdvanceKind.RestartFlow, e.Gerente)).Outcome);
        var ciudad = (await e.Ficha(id)).Vinculados[0];
        var cambio = await Con(e, id, e.Diego, (s, v) => s.GuardarVinculadoAsync(id, v, ciudad.Id, "ciudad", "Freeport"));
        Assert.Contains("RN-PT-105", cambio.Mensaje);
        d = await Emision(e, id);
        Assert.Equal((false, PtCompuertaAccion.RequiereReaprobacion), (d.Aprobada, d.Decisiones[0].Accion));
        Assert.Equal("C_EMI", await PasoActualAsync(e, id, PtObligacion.IL));
        await Bien(e, id, e.Diego, (s, v) => s.GuardarVinculadoAsync(id, v, ciudad.Id, "ciudad", "Nassau"));
        await DejarListoAsync(e, id, carla);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.DevolverEmisionAsync(id, v, " "))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.DevolverEmisionAsync(id, v, "Revisar el anexo"));
        // Por defecto se puede aprobar sin cambios; con la opcion del ano hace falta un cambio o una ronda nueva.
        Assert.Empty((await Emision(e, id)).Faltas);
        Assert.Contains("Nada cambi", (await Con(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "Otra"))).Mensaje);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.DevolverExigeCambio, (bool?)true)); }
        Assert.Contains("nada ha cambiado", (await Con(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v))).Mensaje);
        await Bien(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "Anexo revisado"));
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));

        // Publicar: cuatro archivos con huella, y el encargo queda en solo lectura.
        Assert.False((await e.Form(paula, s => s.CargarAcuseAsync(id, PtObligacion.DI, new("1", "900123451", 2025, e.Hoy), "a.pdf", Pdf()))).Ok);
        d = await Emision(e, id);
        Assert.Equal("Estado actual: Emisi\u00f3n aprobada. El encargo se cierra despu\u00e9s de entregado", Assert.Single(d.FaltasCierre));
        var previa = d.PorPublicar!;
        Assert.Equal((3, 4), (previa.Personas, previa.Archivos.Count));
        await Bien(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v));
        d = await Emision(e, id);
        Assert.Null(d.PorPublicar);
        var pub = Assert.Single(d.Publicaciones);
        Assert.Equal(previa.Archivos, pub.Entregables.Select(a => a.Nombre)); // lo que se confirmo es lo que sale
        Assert.Equal([PtEntregableTipo.InformeWord, PtEntregableTipo.InformePdf, PtEntregableTipo.Matriz, PtEntregableTipo.Paquete1125], pub.Entregables.Select(a => a.Tipo));
        Assert.All(pub.Entregables, a => Assert.Equal(64, a.Sha256.Length));
        Assert.Equal(PtEncargoEstado.Entregado, (await e.Ficha(id)).Estado);
        Assert.Contains("solo consulta", (await Con(e, id, e.Gerente, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "1"))).Mensaje);

        // Portal: cada quien lo suyo (RN-PT-95 y 97).
        Assert.Empty(Assert.Single((await e.Form(helga, s => s.PortalAsync())).Encargos).Publicaciones);
        Assert.Null((await e.Form(helga, s => s.EnlazarAsync(pub.Entregables[0].Id))).Ruta);
        Assert.Single(Assert.Single((await e.Form(lina, s => s.PortalAsync())).Encargos).Publicaciones);
        var enlace = Guid.Parse((await e.Form(lina, s => s.EnlazarAsync(pub.Entregables[0].Id))).Ruta!.Split('/')[^1]);
        Assert.Null(await e.Form(paula, s => s.DescargarAsync(enlace, "10.0.0.1"))); // el enlace es de Lina
        Assert.NotNull(await e.Form(lina, s => s.DescargarAsync(enlace, "10.0.0.1")));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("RN-PT-97") && b.Texto.Contains("10.0.0.1"));
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var u = await ctx.PtDescargas.SingleAsync(x => x.Id == enlace);
            Assert.Equal(1, u.Usos);
            u.VenceEn = u.CreadoEn.AddMinutes(-1);
            await ctx.SaveChangesAsync();
        }
        Assert.Null(await e.Form(lina, s => s.DescargarAsync(enlace, null)));
        await e.Form(lina, async s => { await s.RegistrarVistaAsync(); await s.RegistrarVistaAsync(); return true; });
        Assert.Single((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Consult\u00f3 los entregables"));

        // Acuses: los carga la empresa, con los datos de la obligacion.
        PtAcuseNuevo a = new("1201234567", "900123451", 2025, e.Hoy);
        async Task<PtResult> Acuse(Usuario u, PtObligacion o, PtAcuseNuevo x, string nombre = "acuse.pdf") => await e.Form(u, s => s.CargarAcuseAsync(id, o, x, nombre, Pdf()));
        foreach (var u in new[] { lina, helga, e.Gerente }) { Assert.False((await Acuse(u, PtObligacion.DI, a)).Ok); }
        foreach (var x in new[] { a with { Numero = "12A" }, a with { Nit = "800111222" }, a with { Anio = 2024 }, a with { Fecha = e.Hoy.AddDays(1) }, a with { Fecha = e.Hoy.AddDays(-1) } }) { Assert.False((await Acuse(paula, PtObligacion.DI, x)).Ok); }
        Assert.False((await Acuse(paula, PtObligacion.DI, a, "acuse.exe")).Ok);
        Assert.False((await e.Form(paula, s => s.CargarAcuseAsync(id, PtObligacion.DI, a, "acuse.pdf", new MemoryStream([1, 2, 3, 4])))).Ok);
        Assert.False((await Acuse(paula, PtObligacion.CBC, a)).Ok);
        Assert.Equal("Falta el acuse de DI, IL", Assert.Single((await Emision(e, id)).FaltasCierre));
        var ok = await Acuse(paula, PtObligacion.DI, a);
        Assert.True(ok.Ok, ok.Mensaje);
        Assert.NotEqual("Presentar", await PasoActualAsync(e, id, PtObligacion.DI));
        Assert.Equal("Presentar", await PasoActualAsync(e, id, PtObligacion.IL));
        var acuse = (await Emision(e, id)).Obligaciones.Single(o => o.Obligacion == PtObligacion.DI);
        Assert.Equal((true, false, 1), (acuse.Lista, acuse.Ultimo!.Extemporanea, acuse.Ultimo.Version));
        Assert.NotNull(await e.Form(lina, s => s.ArchivoAsync(acuse.Ultimo.ArchivoId, null)));
        Assert.Null(await e.Form(helga, s => s.ArchivoAsync(acuse.Ultimo.ArchivoId, null)));

        // Version nueva: sin una correccion real no se vuelve a publicar (RN-PT-106).
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, ""))).Ok);
        async Task<bool> Emi() => (await e.Como(e.Gerente, s => s.PulsoAsync(id)))!.Puntos.Single(c => c.Codigo == "C-EMI").Ok;
        Assert.True(await Emi());
        await Bien(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, "Corregir la ciudad"));
        Assert.False(await Emi()); // la aprobacion de la version anterior no vale para la nueva
        Assert.Contains("versi\u00f3n nueva", (await Acuse(paula, PtObligacion.IL, a)).Mensaje);
        Assert.Contains((await Emision(e, id)).Faltas, f => f.Contains("RN-PT-106") && f.Contains("ninguna correcci"));
        Assert.Single(Assert.Single((await e.Form(lina, s => s.PortalAsync())).Encargos).Publicaciones);
        await Bien(e, id, e.Diego, (s, v) => s.GuardarVinculadoAsync(id, v, ciudad.Id, "ciudad", "Freeport"));
        await DejarListoAsync(e, id, carla);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        await Bien(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v));
        d = await Emision(e, id);
        Assert.Equal([(2, false), (1, true)], d.Publicaciones.Select(p => (p.Numero, p.Reemplazada)));

        // Extemporaneo y corregido.
        e.Hoy = new DateOnly(2026, 10, 1);
        // La firma lo carga en nombre del cliente solo si el ano lo permite, y solo gerente o socio.
        var il = a with { Numero = "17291", Fecha = e.Hoy };
        Assert.False((await Acuse(e.Gerente, PtObligacion.IL, il)).Ok);
        Assert.False((await e.Como(e.Gerente, s => s.EmisionAsync(id)))!.CargaAcuses);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.FirmaCargaAcuse, (bool?)true)); }
        Assert.True((await e.Como(e.Gerente, s => s.EmisionAsync(id)))!.CargaAcuses);
        Assert.False((await e.Como(carla, s => s.EmisionAsync(id)))!.CargaAcuses);
        Assert.False((await Acuse(carla, PtObligacion.IL, il)).Ok);
        Assert.Equal("Acuse registrado. Se present\u00f3 fuera de plazo", (await Acuse(e.Gerente, PtObligacion.IL, il)).Mensaje);
        Assert.NotEqual("Presentar", await PasoActualAsync(e, id, PtObligacion.IL));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("de la firma, en nombre del cliente"));
        var visto = Assert.Single((await e.Form(lina, s => s.PortalAsync())).Encargos).Acuses;
        Assert.True(visto.Single(o => o.Obligacion == PtObligacion.IL).Ultimo!.DeLaFirma);
        Assert.False(visto.Single(o => o.Obligacion == PtObligacion.DI).Ultimo!.DeLaFirma);
        Assert.True((await Acuse(paula, PtObligacion.DI, a with { Numero = "1201234568", Fecha = e.Hoy })).Ok);
        d = await Emision(e, id);
        Assert.Equal("Corregida", d.Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Estado);
        Assert.Equal([], d.FaltasCierre);

        // Cierre por el socio y archivo automatico a los 30 dias.
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.CerrarEncargoAsync(id, v))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.CerrarEncargoAsync(id, v));
        d = await Emision(e, id);
        Assert.Equal((new DateOnly(2026, 10, 31), new DateOnly(2036, 10, 1)), (d.SeArchiva, d.SeConserva));
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, "Tarde"))).Ok);
        e.Hoy = new DateOnly(2026, 10, 30);
        await e.ProcesoAsync();
        Assert.Equal(PtEncargoEstado.Cerrado, (await e.Ficha(id)).Estado);
        e.Hoy = new DateOnly(2026, 10, 31);
        await e.ProcesoAsync();
        Assert.Equal(PtEncargoEstado.Archivado, (await e.Ficha(id)).Estado);

        // Otra empresa no ve nada.
        var otra = await EscenarioAsync("PTK Emision B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.EmisionAsync(id)));
        Assert.Null((await otra.Form(otra.Gerente, s => s.EnlazarAsync(pub.Entregables[0].Id))).Ruta);
        await using var ajeno = _fixture.CreateContext(otra.Tenant);
        Assert.Equal((0, 0, 0, 0, 0, 0), (await ajeno.PtHallazgos.CountAsync(), await ajeno.PtRevisionesCalidad.CountAsync(), await ajeno.PtPublicaciones.CountAsync(), await ajeno.PtEntregables.CountAsync(), await ajeno.PtDescargas.CountAsync(), await ajeno.PtAcuses.CountAsync()));
    }

    /// <summary>Vuelve a dejar el encargo sin faltas despues de un cambio: matriz, documento, paquete y ronda.</summary>
    private static async Task DejarListoAsync(Escenario e, Guid id, Usuario calidad)
    {
        await ConfirmadaSiHaceFalta(e, id);
        foreach (var s in (await Documento(e, id)).Secciones.Where(s => s.Desactualizada)) { var r = await EnSeccion(e, id, s.Nodo.Codigo, (x, v) => x.RedactarAsync(id, s.Nodo.Codigo, v)); Assert.True(r.Ok, r.Mensaje); }
        if ((await Emision(e, id)).Faltas.Any(f => f.Contains("paquete", StringComparison.OrdinalIgnoreCase))) { var n = (await Declaracion(e, id))!.SiguienteEnvio; await Bien(e, id, e.Diego, (s, v) => s.GenerarPaqueteAsync(id, v, 1, n)); }
        await AprobarSeccionesAsync(e, id);
        if ((await Emision(e, id)).Faltas.Any(f => f.Contains("calidad"))) { await Bien(e, id, calidad, (s, v) => s.EmitirRevisionAsync(id, v, "Cambio revisado")); }
        Assert.Equal([], (await Emision(e, id)).Faltas);
    }

    private async Task<string?> PasoActualAsync(Escenario e, Guid id, PtObligacion o)
    {
        var tarea = Prog(await e.Ficha(id), o).TareaId;
        await using var ctx = _fixture.CreateContext(e.Tenant);
        return await ctx.WorkflowStepHistories.Where(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending && s.Instance!.TaskItemId == tarea).Select(s => s.Node!.BpmnElementId).SingleOrDefaultAsync();
    }

    [Fact]
    public async Task E8_ElCotejoAbreHallazgo_YLoQueSeRepiteAvisa()
    {
        var (e, id) = await ActivoAsync("PTK Cotejo", Nuevo("900123451") with { GrupoMultinacional = false });
        var carla = await CalidadAsync(e);
        await CandidatoAsync(e, id);
        var r = await EnSeccion(e, id, "3.10", (s, v) => s.EditarSeccionAsync(id, "3.10", v, "Texto sin cifras."));
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await EnSeccion(e, id, "3.10", (s, v) => s.AprobarSeccionAsync(id, "3.10", v))).Ok);
        Assert.False((await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id))).Ok);
        Assert.False((await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id))).Ok);
        var h = Assert.Single((await Emision(e, id)).Hallazgos); // uno solo aunque se verifique dos veces
        Assert.Equal((true, PtSeveridad.A, null), (h.DelSistema, h.Severidad, h.Capa));
        Assert.Contains("sin capa", (await Con(e, id, carla, (s, v) => s.EmitirRevisionAsync(id, v, "x"))).Mensaje);
        await Bien(e, id, carla, (s, v) => s.AsignarCapaAsync(id, v, h.Id, 4));
        Assert.Equal("C4-1", Assert.Single((await Emision(e, id)).Hallazgos).Codigo);

        // Quien escribe secciones no revisa, aunque tenga el rol (RN-PT-93).
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var s = await ctx.PtDocumentoSecciones.FirstAsync(x => x.EncargoId == id);
            s.EscritaPorUserId = carla.PlatformUserId;
            await ctx.SaveChangesAsync();
        }
        Assert.Contains("RN-PT-93", (await Con(e, id, carla, (s, v) => s.CerrarHallazgoAsync(id, v, h.Id, "Listo"))).Mensaje);

        // El mismo tipo en tres encargos avisa a metodologia una vez (RN-PT-94).
        var laura = e.Laura.TenantUserId;
        async Task<int> Avisos() { await using var ctx = _fixture.CreateContext(e.Tenant); return await ctx.Notifications.CountAsync(n => n.Title == "Hallazgo repetido en la firma" && n.RecipientTenantUserId == laura); }
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(0, await Avisos());
            var otro = await e.CrearAsync(Nuevo($"90055544{i}"));
            await using (var ctx = _fixture.CreateContext(e.Tenant))
            {
                (await ctx.PtEncargos.SingleAsync(x => x.Id == otro)).Estado = PtEncargoEstado.EnElaboracion;
                ctx.PtArchivos.Add(new PtArchivo { TenantId = e.Tenant, EncargoId = otro, Numero = 1, VersionArchivo = 1, Nombre = "a.pdf", Sha256 = new string('0', 64), StoredFileId = Guid.NewGuid(), PorNombre = "Diego", Fecha = DateTimeOffset.UtcNow });
                await ctx.SaveChangesAsync();
            }
            await Bien(e, otro, carla, (s, v) => s.RegistrarHallazgoAsync(otro, v, new(1, PtSeveridad.C, PtHallazgoTipo.Formato, Soporte(otro), "Portada", "Falta el logo", null, null, null)));
        }
        Assert.Equal(1, await Avisos());
        Assert.Equal(3, (await e.Como(e.Laura, s => s.RepetidosAsync())).Single(x => x.Tipo == PtHallazgoTipo.Formato).Encargos.Count);
        Guid Soporte(Guid encargo) { using var ctx = _fixture.CreateContext(e.Tenant); return ctx.PtArchivos.Single(x => x.EncargoId == encargo).Id; }
    }
}
