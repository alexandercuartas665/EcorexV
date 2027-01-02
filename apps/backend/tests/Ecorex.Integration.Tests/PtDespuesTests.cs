using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Informe maestro con C-AM, pais por pais, No aplica, correccion y requerimiento (RN-PT-33, 90, 107 y 108).</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static async Task<PtGrupoDto> Grupo(Escenario e, Guid id) => (await e.Como(e.Gerente, s => s.GrupoAsync(id)))!;
    private static async Task<PtDocumentoDto> Maestro(Escenario e, Guid id) => (await e.Como(e.Diego, s => s.DocumentoAsync(id, maestro: true)))!;

    [Fact]
    public async Task NvB01_ReabrirElF6_AvisaDeCAmYDelInformeMaestro()
    {
        var (e, id) = await ActivoAsync("PTL Impacto F6");
        await ListoParaDocumentarAsync(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.GuardarGrupoAsync(id, v, "matrizDirecta", "Demo Holding B.V."));
        await Bien(e, id, e.Diego, (s, v) => s.SoporteMatrizAsync(id, v, "certificado.pdf", [1, 2, 3]));
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarAmAsync(id, v));
        Assert.True((await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0, maestro: true))).Ok);

        Assert.DoesNotContain(await e.Como(e.Gerente, s => s.ImpactoReaperturaAsync(id, PtForm.F3)), x => x.Contains("C-AM"));
        var impacto = await e.Como(e.Gerente, s => s.ImpactoReaperturaAsync(id, PtForm.F6));
        Assert.Contains(impacto, x => x.StartsWith("C-AM vuelve a Pendiente", StringComparison.Ordinal));
        var secciones = Assert.Single(impacto, x => x.Contains("informe maestro que quedan desactualizadas"));

        // Al reabrirlo pasa lo que se aviso.
        var r = await Firma(e, id, PtForm.F6, e.Gerente, (s, v) => s.ReabrirAsync(id, PtForm.F6, v, "Cambia el grupo"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await Grupo(e, id)).AmAprobada);
        var viejas = (await Maestro(e, id)).Secciones.Where(s => s.Desactualizada).Select(s => s.Nodo.Codigo).ToList();
        Assert.NotEmpty(viejas);
        Assert.Equal(viejas.Count, secciones.Split("; ").Length);
        Assert.All(viejas, c => Assert.Contains(c + " ", secciones));
    }

    [Fact]
    public async Task E9_ElInformeMaestro_YElPaisPorPais()
    {
        var (e, id) = await ActivoAsync("PTL Maestro");
        var g = await Grupo(e, id);
        Assert.Equal((true, false, true, false), (g.Maestro, g.AmAprobada, g.Cbc, g.Presenta));
        Assert.Equal("Insumos", await PasoActualAsync(e, id, PtObligacion.IM));
        await ListoParaDocumentarAsync(e, id);

        // C-AM: propiedad completa con soporte, y solo el socio (RN-PT-33).
        var r = await Con(e, id, e.Sofia, (s, v) => s.AprobarAmAsync(id, v));
        Assert.Contains("matriz directa", r.Mensaje);
        Assert.Contains("soporte", r.Mensaje);
        Assert.False((await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0, maestro: true))).Ok);
        await Bien(e, id, e.Diego, (s, v) => s.GuardarGrupoAsync(id, v, "matrizDirecta", "Demo Holding B.V."));
        await Bien(e, id, e.Diego, (s, v) => s.SoporteMatrizAsync(id, v, "certificado.pdf", [1, 2, 3]));
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.AprobarAmAsync(id, v))).Ok);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.DevolverAmAsync(id, v, " "))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarAmAsync(id, v));
        Assert.True((await Grupo(e, id)).AmAprobada);
        Assert.Equal("Documento", await PasoActualAsync(e, id, PtObligacion.IM));

        // Cambiar la propiedad despues exige volver a aprobar.
        r = await Con(e, id, e.Diego, (s, v) => s.GuardarCifraAsync(id, v, "matriz", "Otro Grupo Inc. (Suiza)"));
        Assert.Contains("C-AM", r.Mensaje);
        Assert.False((await Grupo(e, id)).AmAprobada);
        Assert.Equal("C_AM", await PasoActualAsync(e, id, PtObligacion.IM));
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarAmAsync(id, v));

        // Documento propio: no toca el informe local.
        r = await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0, maestro: true));
        Assert.True(r.Ok, r.Mensaje);
        var m = await Maestro(e, id);
        Assert.Equal(["IM-1", "IM-2", "IM-3", "IM-4", "IM-5"], m.Secciones.Select(s => s.Nodo.Codigo));
        // El soporte de la propiedad se ofrece al validar datos del maestro y no en el informe local.
        Assert.Contains(m.Soportes, x => x.Nombre.EndsWith("certificado.pdf", StringComparison.Ordinal));
        Assert.DoesNotContain((await Documento(e, id)).Soportes, x => x.Nombre.EndsWith("certificado.pdf", StringComparison.Ordinal));
        // La matriz sale de C-AM; el pais distinto que dio el cliente en el F6 se avisa y queda por validar, no pegado al nombre.
        g = await Grupo(e, id);
        Assert.True(g.PaisDistinto);
        Assert.NotNull(g.ConsolidadosF6);
        Assert.Contains($"Otro Grupo Inc. (Suiza) [[validacion: el F6 dice que la matriz es de {g.PaisF6}]]", m.Secciones[0].Texto);
        Assert.All(m.Secciones, s => Assert.DoesNotMatch(@"\{\w+\}", s.Texto));
        Assert.DoesNotContain((await Documento(e, id)).Secciones, s => s.Nodo.Codigo.StartsWith("IM-", StringComparison.Ordinal));
        async Task<PtResult> En(string codigo, Func<IPtEncargosService, long, Task<PtResult>> f) { var v = (await Maestro(e, id)).Secciones.Single(s => s.Nodo.Codigo == codigo).Version; return await e.Como(e.Diego, s => f(s, v)); }
        r = await En("IM-3", (s, v) => s.EditarSeccionAsync(id, "IM-3", v, "No aplica."));
        var aceptar = r.Ok ? await En("IM-3", (s, v) => s.AprobarSeccionAsync(id, "IM-3", v)) : r;
        Assert.Contains("RN-PT-90", aceptar.Mensaje);
        Assert.NotNull(await e.Como(e.Diego, s => s.DocumentoWordAsync(id, maestro: true)));

        // La emision espera al maestro y a la notificacion.
        var faltas = string.Join(" | ", (await Emision(e, id)).Faltas);
        Assert.Contains("maestro", faltas);
        Assert.Contains("Pa\u00eds por pa\u00eds, falta la entidad que presenta", faltas);
        foreach (var (campo, valor) in new[] { ("cbcEntidad", "Demo Global Inc."), ("cbcPais", "Bahamas"), ("cbcTaxId", "BS-1") }) { await Bien(e, id, e.Diego, (s, v) => s.GuardarGrupoAsync(id, v, campo, valor)); }
        Assert.Empty((await Grupo(e, id)).FaltasCbc);
        Assert.Contains("solo notifica", (await Con(e, id, e.Diego, (s, v) => s.AgregarJurisdiccionAsync(id, v, "Colombia"))).Mensaje);

        // El cierre no pide un acuse para la notificacion que va dentro del Formulario 120: la cubre el de la DI.
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            ctx.PtPublicaciones.Add(new PtPublicacion { TenantId = e.Tenant, EncargoId = id, Numero = 1, HuellaJson = "{}", AprobadaPor = "Sofia", AprobadaEn = DateTimeOffset.UnixEpoch, PublicadaPor = "Gerente", PublicadaEn = DateTimeOffset.UnixEpoch });
            await ctx.SaveChangesAsync();
            await ctx.PtEncargos.Where(x => x.Id == id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Estado, PtEncargoEstado.Entregado));
        }
        var cierre = (await Emision(e, id)).FaltasCierre;
        Assert.Equal(["Falta el acuse de DI, IL, IM", "Con el de la DI queda notificado el pa\u00eds por pa\u00eds"], cierre.Take(2));
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F1);
        r = await AcuseAsync(e, id, paula, PtObligacion.DI);
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await Emision(e, id)).Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC).Lista);
        Assert.Equal("Falta el acuse de IL, IM", (await Emision(e, id)).FaltasCierre[0]);

        var otra = await EscenarioAsync("PTL Maestro B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.GrupoAsync(id)));
    }

    [Fact]
    public async Task E9_ElPaisPorPais_DeQuienPresenta()
    {
        var e = await EscenarioAsync("PTL Cbc");
        var id = await e.CrearAsync(Nuevo("900123451") with { RolCbc = PtRolCbc.MatrizResidente, IngresosConsolidados = 9_000_000 * MM });
        Assert.True((await Grupo(e, id)).Presenta);
        Assert.Null(await e.Como(e.Diego, s => s.CbcExcelAsync(id)));
        await Bien(e, id, e.Diego, (s, v) => s.AgregarJurisdiccionAsync(id, v, "Colombia"));
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.AgregarJurisdiccionAsync(id, v, "Colombia"))).Ok);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.AgregarJurisdiccionAsync(id, v, "Bahamas"))).Ok);
        var j = Assert.Single((await Grupo(e, id)).Jurisdicciones).Id;
        Assert.Contains("negativo", (await Con(e, id, e.Diego, (s, v) => s.GuardarJurisdiccionAsync(id, v, j, "empleados", "-3"))).Mensaje);
        foreach (var c in PtCbc.Cifras) { await Bien(e, id, e.Diego, (s, v) => s.GuardarJurisdiccionAsync(id, v, j, c.Campo, c.Campo == "utilidad" ? "-1.000.000" : "0")); }
        Assert.Equal(-1_000_000m, (await Grupo(e, id)).Jurisdicciones[0].Cifras["utilidad"]);
        Assert.Contains("entidades", Assert.Single((await Grupo(e, id)).FaltasCbc));
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.GuardarEntidadCbcAsync(id, v, null, "Colombia", "Cliente Nuevo", "900123451", []))).Ok);
        await Bien(e, id, e.Diego, (s, v) => s.GuardarEntidadCbcAsync(id, v, null, "Colombia", "Cliente Nuevo", "900123451", [5, 6]));
        Assert.Empty((await Grupo(e, id)).FaltasCbc);
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.QuitarJurisdiccionAsync(id, v, j))).Ok);
        Assert.NotNull(await e.Como(e.Diego, s => s.CbcExcelAsync(id)));

        var otra = await EscenarioAsync("PTL Cbc B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.CbcExcelAsync(id)));
        await using var ajeno = _fixture.CreateContext(otra.Tenant);
        Assert.Equal((0, 0), (await ajeno.PtCbcJurisdicciones.CountAsync(), await ajeno.PtCbcEntidades.CountAsync()));
    }

    [Fact]
    public async Task E9_NoAplica_LoPideElGerente_YLoDecideElSocio()
    {
        var (e, id) = await ActivoAsync("PTL No aplica");
        var tarea = Prog(await e.Ficha(id), PtObligacion.IM).TareaId!.Value;
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.PedirNoAplicaAsync(id, v, PtObligacion.IM, "Motivo", "a.pdf", [1]))).Ok);
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.PedirNoAplicaAsync(id, v, PtObligacion.IM, " ", "a.pdf", [1]))).Ok);
        await Bien(e, id, e.Gerente, (s, v) => s.PedirNoAplicaAsync(id, v, PtObligacion.IM, "El grupo no consolida", "concepto.pdf", [1, 2]));
        var f = await e.Ficha(id);
        Assert.True(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IM).Aplica); // pedir no basta
        Assert.Null(f.NoAplica[PtObligacion.IM].AprobadaEn);
        Assert.False((await Con(e, id, e.Gerente, (s, v) => s.AprobarNoAplicaAsync(id, v, PtObligacion.IM))).Ok);

        await Bien(e, id, e.Sofia, (s, v) => s.AprobarNoAplicaAsync(id, v, PtObligacion.IM));
        f = await e.Ficha(id);
        Assert.False(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IM).Aplica);
        Assert.DoesNotContain((await Emision(e, id)).Obligaciones, o => o.Obligacion == PtObligacion.IM);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.Equal(TaskItemStatus.Closed, (await ctx.TaskItems.SingleAsync(t => t.Id == tarea)).Status); }
        Assert.Contains("RN-PT-108", (await Con(e, id, e.Gerente, (s, v) => s.CambiarAlcanceAsync(id, v, PtObligacion.IM, true))).Mensaje);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-108") && b.Texto.Contains("El grupo no consolida"));

        // Revertir: vuelve a exigirse y, al reanudar, sale una tarea nueva.
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.QuitarNoAplicaAsync(id, v, PtObligacion.IM, ""))).Ok);
        await Bien(e, id, e.Sofia, (s, v) => s.QuitarNoAplicaAsync(id, v, PtObligacion.IM, "Si consolida"));
        f = await e.Ficha(id);
        Assert.True(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IM).Aplica);
        Assert.Empty(f.NoAplica);
        Assert.Null(Prog(f, PtObligacion.IM).TareaId);
    }

    /// <summary>DI e IL publicados y con acuse. Devuelve quien carga acuses y quien revisa.</summary>
    private async Task<(Escenario E, Guid Id, Usuario Paula, Usuario Carla)> PresentadoAsync(string nombre)
    {
        var (e, id) = await ActivoAsync(nombre, Nuevo("900123451") with { GrupoMultinacional = false });
        var carla = await CalidadAsync(e);
        await CandidatoAsync(e, id);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F1);
        await Bien(e, id, e.Diego, (s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        await DejarListoAsync(e, id, carla);
        await PublicadoAsync(e, id);
        foreach (var o in new[] { PtObligacion.DI, PtObligacion.IL }) { var r = await AcuseAsync(e, id, paula, o); Assert.True(r.Ok, r.Mensaje); }
        return (e, id, paula, carla);
    }

    private static async Task PublicadoAsync(Escenario e, Guid id)
    {
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        await Bien(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v));
    }

    private static Task<PtResult> AcuseAsync(Escenario e, Guid id, Usuario u, PtObligacion o, string? numero = "1201234567") => e.Form(u, s => s.CargarAcuseAsync(id, o, new(numero, "900123451", 2025, e.Hoy), "acuse.pdf", Pdf()));

    [Fact]
    public async Task E9_LaCorreccion_AbreOtroEncargo()
    {
        var (e, id, paula, carla) = await PresentadoAsync("PTL Correccion");
        async Task<PtCrearResult> Corregir(Guid x, Usuario u, PtSituacion? s, string? motivo = "Cambia el monto") { var v = (await e.Ficha(x)).Version; return await e.Como(u, a => a.CorregirAsync(x, v, PtObligacion.DI, s, motivo)); }
        Assert.False((await Corregir(id, e.Gerente, PtSituacion.Voluntaria)).Ok);
        Assert.False((await Corregir(id, e.Sofia, null)).Ok);
        Assert.False((await Corregir(id, e.Sofia, PtSituacion.Voluntaria, " ")).Ok);
        Assert.Contains("recurso", (await Corregir(id, e.Sofia, PtSituacion.TrasLiquidacion)).Mensaje);
        var antes = await e.Ficha(id);
        var r = await Corregir(id, e.Sofia, PtSituacion.Voluntaria);
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("abierta", (await Corregir(id, e.Sofia, PtSituacion.Voluntaria)).Mensaje);

        // Copia completa, con sus propias filas y una sola obligacion.
        var c = r.EncargoId!.Value;
        var f = await e.Ficha(c);
        Assert.Equal((antes.Codigo + "-C1", PtDerivado.Correccion, PtObligacion.DI), (f.Codigo, f.Derivado, f.SoloObligacion));
        Assert.Equal(antes.Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Vence!.Value.AddYears(3), f.Plazo);
        Assert.Equal([PtObligacion.DI], f.Obligaciones.Where(o => o.Aplica).Select(o => o.Obligacion));
        Assert.Equal(antes.Operaciones.Select(o => (o.Tipo, o.Monto)), f.Operaciones.Select(o => (o.Tipo, o.Monto)));
        Assert.Empty(antes.Vinculados.Select(v => v.Id).Intersect(f.Vinculados.Select(v => v.Id)));
        Assert.Contains("Exposici\u00f3n", string.Join(" ", f.Bitacora.Select(b => b.Texto)));
        Assert.NotNull(Prog(f, PtObligacion.DI).TareaId);
        Assert.True((await e.Form(e.Gerente, s => s.InsumosAsync(c)))!.Formularios.All(x => x.Estado is PtFormEstado.Aceptado or PtFormEstado.NoAplica));
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var viejos = await ctx.PtArchivos.Where(a => a.EncargoId == id).Select(a => a.Id).ToListAsync();
            var datos = string.Join(" ", await ctx.PtFormularios.Where(x => x.EncargoId == c).Select(x => x.DatosJson).ToListAsync());
            Assert.DoesNotContain(viejos, v => datos.Contains(v.ToString(), StringComparison.OrdinalIgnoreCase)); // nada apunta al original
        }
        Assert.Contains("concepto 2", (await Con(e, c, e.Diego, (s, v) => s.GenerarPaqueteAsync(c, v, 1, 1))).Mensaje);

        // Se corrige, se revisa, se emite y se presenta: el original queda Corregida y no cambia en nada mas.
        await ConfirmadaSiHaceFalta(e, c);
        var op = f.Operaciones[0];
        await Bien(e, c, e.Diego, (s, v) => s.GuardarOperacionAsync(c, v, op.Id, "monto", "2700000000"));
        foreach (var a in (await Analisis(e, c)).Analisis.Where(a => !a.Z.R.Completo)) { await Bien(e, c, e.Diego, (s, v) => s.ConfirmarAnalisisAsync(c, v, a.Z.Clave, a.Z.R.Propuesto?.ToString("0", System.Globalization.CultureInfo.InvariantCulture), null)); }
        await ConfirmadaSiHaceFalta(e, c);
        Assert.Equal(PtEncargoEstado.ArranqueAprobado, (await e.Ficha(c)).Estado);
        Assert.Contains("no hay una emisi\u00f3n", (await e.Como(e.Gerente, s => s.EnlazarAprobacionAsync(c))).Mensaje);
        await Bien(e, c, e.Diego, (s, v) => s.GenerarPaqueteAsync(c, v, 2, 2));
        Assert.Equal(PtEncargoEstado.EnElaboracion, (await e.Ficha(c)).Estado); // sin metodo que guardar, el paquete es el que arranca
        Assert.True((await e.Como(e.Gerente, s => s.EnlazarAprobacionAsync(c))).Ok);
        Assert.Contains((await Emision(e, c)).Faltas, x => x.Contains("calidad"));
        await Bien(e, c, carla, (s, v) => s.EmitirRevisionAsync(c, v, "Correccion revisada"));
        Assert.Equal([], (await Emision(e, c)).Faltas);
        await PublicadoAsync(e, c);
        var acuse = await AcuseAsync(e, c, paula, PtObligacion.DI, "1201234999");
        Assert.True(acuse.Ok, acuse.Mensaje);
        var original = await e.Ficha(id);
        Assert.Equal("Corregida", (await Emision(e, id)).Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Estado);
        Assert.Equal(antes.Operaciones[0].Monto, original.Operaciones[0].Monto);
        Assert.Contains(original.Bitacora, b => b.Texto.Contains($"corregida con {f.Codigo}"));
        Assert.Contains(f.Codigo, (await Corregir(id, e.Sofia, PtSituacion.Voluntaria)).Mensaje); // la siguiente sale de la ultima
        var segunda = await Corregir(c, e.Sofia, PtSituacion.Voluntaria);
        Assert.Equal(antes.Codigo + "-C2", segunda.Codigo);

        // Abierta por error: se cancela sin tocar lo presentado.
        Assert.False((await Con(e, segunda.EncargoId!.Value, e.Gerente, (s, v) => s.CancelarDerivadoAsync(segunda.EncargoId!.Value, v, "Error"))).Ok);
        await Bien(e, segunda.EncargoId!.Value, e.Sofia, (s, v) => s.CancelarDerivadoAsync(segunda.EncargoId!.Value, v, "Abierta por error"));
        Assert.Equal(PtEncargoEstado.Cancelado, (await e.Ficha(segunda.EncargoId!.Value)).Estado);
        Assert.DoesNotContain((await e.Form(paula, x => x.PortalAsync())).Encargos, x => x.Insumos.EncargoId == segunda.EncargoId);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.CancelarDerivadoAsync(id, v, "No"))).Ok);

        // Fuera de plazo no se corrige.
        e.Hoy = f.Plazo!.Value.AddDays(1);
        Assert.Contains("venci\u00f3", (await Corregir(c, e.Sofia, PtSituacion.Voluntaria)).Mensaje);
    }

    [Fact]
    public async Task E9_ElRequerimiento_CongelaElOriginal()
    {
        var (e, id, paula, carla) = await PresentadoAsync("PTL Requerimiento");
        async Task<PtCrearResult> Requerir(Usuario u, DateOnly? cuando, string? cual = "Req. 123") { var v = (await e.Ficha(id)).Version; return await e.Como(u, s => s.RequerimientoAsync(id, v, PtObligacion.IL, cuando, cual)); }
        Assert.False((await Requerir(e.Diego, e.Hoy)).Ok);
        Assert.False((await Requerir(e.Gerente, null)).Ok);
        Assert.False((await Requerir(e.Gerente, e.Hoy.AddDays(1))).Ok);
        Assert.False((await Requerir(e.Gerente, e.Hoy, " ")).Ok);
        var r = await Requerir(e.Gerente, e.Hoy);
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await Requerir(e.Gerente, e.Hoy)).Ok);
        var q = r.EncargoId!.Value;
        var f = await e.Ficha(q);
        Assert.EndsWith("-R1", f.Codigo);
        Assert.Equal((PtDerivado.Requerimiento, e.Hoy.AddMonths(3)), (f.Derivado, f.Plazo));
        Assert.Equal(f.Codigo, (await e.Ficha(id)).Congela?.Codigo);

        // Congelado: ni version nueva, ni acuses, ni correccion voluntaria. El intento queda escrito.
        Assert.Contains("congelado", (await Con(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, "Cambio"))).Mensaje);
        Assert.Contains("congelado", (await AcuseAsync(e, id, paula, PtObligacion.IL)).Mensaje);
        var version = (await e.Ficha(id)).Version;
        Assert.Contains("voluntaria", (await e.Como(e.Sofia, s => s.CorregirAsync(id, version, PtObligacion.IL, PtSituacion.Voluntaria, "Cambio"))).Mensaje);
        Assert.Equal(3, (await e.Ficha(id)).Bitacora.Count(b => b.Texto.StartsWith("Intento de", StringComparison.Ordinal)));

        // El texto se conserva pero se vuelve a aprobar; la respuesta lleva constancia sin numero.
        Assert.All((await Documento(e, q)).Secciones, s => Assert.Equal(PtSeccionEstado.EnRevision, s.Estado));
        await DejarListoAsync(e, q, carla);
        await PublicadoAsync(e, q);
        var o = Assert.Single((await Emision(e, q)).Obligaciones, x => x.Codigo is not null);
        Assert.Equal(PtEmisionReglas.Respuesta, o.Codigo);
        var acuse = await AcuseAsync(e, q, paula, PtObligacion.IL, null);
        Assert.True(acuse.Ok, acuse.Mensaje);
        Assert.Null((await e.Ficha(id)).Congela);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("Requerimiento respondido"));
        await Bien(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, "Ya se puede"));

        // Tras un requerimiento la correccion ya no es voluntaria.
        version = (await e.Ficha(id)).Version;
        Assert.False((await e.Como(e.Sofia, s => s.CorregirAsync(id, version, PtObligacion.IL, PtSituacion.Voluntaria, "Cambio"))).Ok);
        version = (await e.Ficha(id)).Version;
        Assert.True((await e.Como(e.Sofia, s => s.CorregirAsync(id, version, PtObligacion.IL, PtSituacion.TrasRequerimiento, "Cambio"))).Ok);
    }
}
