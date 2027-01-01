using System.Text;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Respuestas de la DIAN al XML 1125, archivos sueltos para la firma e importacion de la matriz.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static MemoryStream Txt(string s) => new(Encoding.UTF8.GetBytes(s));

    [Fact]
    public async Task E11_RespuestaDeLaDian_DelRechazoALaVersionCorregida()
    {
        var (e, id) = await ActivoAsync("PTO Dian", Nuevo("900123451") with { GrupoMultinacional = false });
        var carla = await CalidadAsync(e);
        await CandidatoAsync(e, id);
        var lina = await ClienteAsync(e, id, "Lina", PtAccesoRol.Lector);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F1);
        var helga = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F1);
        async Task<PtResult> Sube(Usuario u, bool? acepta, params PtErrorDian[] errores) => await e.Form(u, s => s.CargarRespuestaDianAsync(id, acepta, errores, "respuesta.txt", Txt("respuesta simulada " + Guid.NewGuid())));
        await Bien(e, id, e.Diego, (s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        await ConfirmadaSiHaceFalta(e, id);
        await Bien(e, id, e.Diego, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));
        await DejarListoAsync(e, id, carla);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        Assert.Null(await e.Form(paula, s => s.DianAsync(id))); // aun no hay XML publicado
        Assert.False((await Sube(paula, true)).Ok);
        await Bien(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v));

        // Solo la carga la empresa, y completa.
        Assert.True((await e.Form(paula, s => s.DianAsync(id)))!.Carga);
        Assert.Contains("colaborador", (await e.Form(lina, s => s.DianAsync(id)))!.NoPuede);
        Assert.Contains("cliente", (await e.Form(e.Gerente, s => s.DianAsync(id)))!.NoPuede);
        Assert.Null(await e.Form(helga, s => s.DianAsync(id)));
        var malo = new PtErrorDian(1, 63, "Ciudad errada");
        foreach (var u in new[] { lina, helga, e.Gerente }) { Assert.False((await Sube(u, false, malo)).Ok); }
        Assert.Contains("acept\u00f3 o rechaz\u00f3", (await Sube(paula, null)).Mensaje);
        Assert.Contains("al menos un error", (await Sube(paula, false)).Mensaje);
        Assert.Contains("texto de cada error", (await Sube(paula, false, malo with { Texto = " " })).Mensaje);
        var guardados = (e.Archivos.Tipos.Count, e.Archivos.Borrados);
        Assert.Contains("registro(s)", (await Sube(paula, false, malo with { Registro = 99 })).Mensaje);
        Assert.Equal(e.Archivos.Tipos.Count - guardados.Count, e.Archivos.Borrados - guardados.Borrados); // no queda archivo suelto
        Assert.False((await e.Form(paula, s => s.CargarRespuestaDianAsync(id, true, [], "r.exe", Txt("x")))).Ok);

        // Rechazo con un error ubicado y otro general: la DI no cambia y ese XML no se reenvia.
        var r = await Sube(paula, false, malo, new PtErrorDian(null, null, "Firma digital no valida"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("No vuelva a enviar este XML", r.Mensaje);
        Assert.Contains("ya fue rechazado", (await Sube(paula, true)).Mensaje);
        var ficha = await e.Ficha(id);
        Assert.DoesNotContain(ficha.Obligaciones, o => o.Obligacion == PtObligacion.DI && PtEncargoTextos.Lista(o.Estado));
        Assert.Contains(ficha.Bitacora, b => b.Texto.Contains("RECHAZADO con 2 error(es)"));
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.True(await ctx.Notifications.AnyAsync(n => n.Title.Contains("rechaz\u00f3 el XML 1125"))); }
        var resp = Assert.Single((await e.Form(lina, s => s.DianAsync(id)))!.Respuestas);
        var archivo = Guid.Parse(resp.Url.Split('/')[^1]);
        Assert.NotNull(await e.Form(lina, s => s.ArchivoAsync(archivo, null)));
        Assert.NotNull(await e.Form(e.Diego, s => s.ArchivoAsync(archivo, null)));
        Assert.Null(await e.Form(helga, s => s.ArchivoAsync(archivo, null)));

        // Con el plazo encima el encargo se pone en rojo aunque este entregado.
        var vence = ficha.Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Vence!.Value;
        var antes = e.Hoy;
        e.Hoy = vence.AddDays(-1);
        var sem = (await e.Ficha(id)).Semaforo;
        Assert.Equal(PtColor.Rojo, sem.Color);
        Assert.Contains("XML 1125 rechazado y vence en", sem.Motivo);
        e.Hoy = antes;

        // La firma corrige en una version nueva; mientras falte algo, no hay paquete.
        Assert.Null(await e.Como(lina, s => s.RechazoDianAsync(id)));
        var x = (await e.Como(e.Diego, s => s.RechazoDianAsync(id)))!;
        Assert.Equal((2, 2), (x.Errores.Count, x.Pendientes));
        Assert.Contains("fila", x.Errores[0].Celda);
        Assert.Contains("solo consulta", (await Con(e, id, e.Diego, (s, v) => s.AtenderErrorDianAsync(id, v, 1, "Se firma de nuevo"))).Mensaje);
        await Bien(e, id, e.Gerente, (s, v) => s.NuevaVersionAsync(id, v, "Corregir lo que rechazo la DIAN"));
        Assert.Contains("DIAN", (await Con(e, id, e.Diego, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 2))).Mensaje);
        Assert.Contains("espere a que la publique", (await e.Form(paula, s => s.DianAsync(id)))!.NoPuede);
        var vinculado = ficha.Vinculados[0];
        await Bien(e, id, e.Diego, (s, v) => s.GuardarVinculadoAsync(id, v, vinculado.Id, "ciudad", "Freeport"));
        x = (await e.Como(e.Diego, s => s.RechazoDianAsync(id)))!;
        Assert.StartsWith("Corregida", x.Errores[0].Como);
        Assert.Equal(1, x.Pendientes);
        Assert.False((await Con(e, id, e.Diego, (s, v) => s.AtenderErrorDianAsync(id, v, 1, " "))).Ok);
        Assert.False((await Con(e, id, carla, (s, v) => s.AtenderErrorDianAsync(id, v, 1, "No me toca"))).Ok);
        await Bien(e, id, e.Diego, (s, v) => s.AtenderErrorDianAsync(id, v, 1, "El cliente firma de nuevo"));
        Assert.Equal(0, (await e.Como(e.Diego, s => s.RechazoDianAsync(id)))!.Pendientes);
        await DejarListoAsync(e, id, carla);
        await Bien(e, id, e.Sofia, (s, v) => s.AprobarEmisionAsync(id, v));
        await Bien(e, id, e.Gerente, (s, v) => s.PublicarAsync(id, v));
        Assert.Null(await e.Como(e.Diego, s => s.RechazoDianAsync(id))); // ya no esta vigente

        r = await Sube(paula, true);
        Assert.True(r.Ok, r.Mensaje);
        var todas = (await e.Form(paula, s => s.DianAsync(id)))!.Respuestas;
        Assert.Equal([(2, 2, true), (1, 1, false)], todas.Select(z => (z.Orden, z.VersionPublicada, z.Aceptada)));
        Assert.All(todas.SelectMany(z => z.Errores), z => Assert.Null(z.Atendido)); // la nota es de la firma

        var otra = await EscenarioAsync("PTO Dian B");
        Assert.Null(await otra.Form(otra.Gerente, s => s.DianAsync(id)));
        await using var ajeno = _fixture.CreateContext(otra.Tenant);
        Assert.Equal(0, await ajeno.PtRespuestasDian.CountAsync());
    }

    [Fact]
    public async Task E11_ArchivosParaLaFirma_ConReferenciaYSinRepetidos()
    {
        var (e, id) = await ActivoAsync("PTP Sueltos");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var lina = await ClienteAsync(e, id, "Lina", PtAccesoRol.Lector);
        var helga = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F1);
        async Task<PtResult> Sube(Usuario u, string nombre, string texto) => await e.Form(u, s => s.CargarParaFirmaAsync(id, nombre, Txt(texto)));
        foreach (var u in new[] { lina, helga, e.Diego }) { Assert.False((await Sube(u, "acta.pdf", "%PDF-1 acta")).Ok); }
        Assert.False((await Sube(mario, "acta.exe", "acta")).Ok);
        Assert.Contains("no es un PDF", (await Sube(mario, "acta.pdf", "acta")).Mensaje);
        Assert.Contains("vac", (await Sube(mario, "acta.pdf", "")).Mensaje);
        var r = await Sube(mario, "acta.pdf", "%PDF-1 acta");
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("RI-01 acta.pdf", r.Mensaje);
        Assert.Contains("RI-01 acta.pdf", (await Sube(mario, "copia.pdf", "%PDF-1 acta")).Mensaje);
        Assert.Contains("RI-02", (await Sube(mario, "acta.pdf", "%PDF-1 otra acta")).Mensaje); // cada archivo suelto es uno nuevo

        // La firma lo ve de una vez y queda avisada; el externo no lo ve.
        var exp = (await e.Form(e.Diego, s => s.InsumosAsync(id)))!.Expediente;
        Assert.Equal(["RI-01", "RI-02"], exp.Select(x => x.Archivo.Referencia));
        var uno = exp[0].Archivo.Id;
        Assert.NotNull(await e.Form(e.Diego, s => s.ArchivoAsync(uno, null)));
        Assert.NotNull(await e.Form(lina, s => s.ArchivoAsync(uno, null)));
        Assert.Null(await e.Form(helga, s => s.ArchivoAsync(uno, null)));
        Assert.Empty(Assert.Single((await e.Form(helga, s => s.PortalAsync())).Encargos).Insumos.Expediente);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("Archivo para la firma cargado por"));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(2, await ctx.Notifications.CountAsync(n => n.RecipientTenantUserId == e.Gerente.TenantUserId && n.Title.EndsWith("archivo nuevo del cliente")));
    }

    [Fact]
    public async Task E11_ImportarLaMatriz_MuestraPideMotivoYNoBorra()
    {
        var (e, id) = await ActivoAsync("PTQ Importar");
        await ListoParaDocumentarAsync(e, id);
        var mario = await ClienteAsync(e, id, "Mauro", PtAccesoRol.Administrador);
        var antes = await e.Ficha(id);
        var plantilla = await PlantillaAsync(e, id, mario);
        Assert.Empty((await e.Como(e.Diego, s => s.VerImportacionAsync(id, plantilla)))!.Cambios);
        Assert.Equal("Sin cambios", (await Con(e, id, e.Diego, (s, v) => s.ImportarMatrizAsync(id, v, "Nada", "m.xlsx", plantilla))).Mensaje);

        // Solo trae una operacion nueva con un vinculado nuevo: lo que habia se conserva.
        var nuevo = Cambiar(plantilla, w =>
        {
            w.Worksheet("01 Vinculados").Cell("A30").Value = "Demo Nueva Inc.";
            w.Worksheet("01 Vinculados").Cell("B30").Value = "M\u00e9xico";
            var h = w.Worksheet("02 Reporte Operaciones");
            for (var i = 2; i < 30; i++) { h.Row(i).Clear(); }
            h.Cell("A2").Value = "Demo Nueva Inc.";
            h.Cell("B2").Value = "36";
            h.Cell("C2").Value = 500_000_000;
        });
        var i = (await e.Como(e.Diego, s => s.VerImportacionAsync(id, nuevo)))!;
        Assert.Empty(i.Errores);
        Assert.Equal((2, antes.Operaciones.Count), (i.Cambios.Count, i.SeConservan));
        Assert.Null(await e.Como(e.Sofia, s => s.VerImportacionAsync(id, nuevo)));
        Assert.Contains("motivo", (await Con(e, id, e.Diego, (s, v) => s.ImportarMatrizAsync(id, v, " ", "m.xlsx", nuevo))).Mensaje);
        Assert.False((await Con(e, id, e.Sofia, (s, v) => s.ImportarMatrizAsync(id, v, "x", "m.xlsx", nuevo))).Ok);
        await Bien(e, id, e.Diego, (s, v) => s.ImportarMatrizAsync(id, v, "Faltaba una operacion", "m.xlsx", nuevo));
        var f = await e.Ficha(id);
        Assert.Equal(antes.Operaciones.Count + 1, f.Operaciones.Count);
        Assert.Equal(antes.Operaciones.Select(o => (o.Id, o.Monto)), f.Operaciones.Take(antes.Operaciones.Count).Select(o => (o.Id, o.Monto)));
        Assert.Equal(("36", 500m * MM), (f.Operaciones[^1].Tipo, f.Operaciones[^1].Monto));
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("Faltaba una operacion") && b.Texto.Contains("C-ARR requiere re-aprobaci\u00f3n"));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(PtCompuertaAccion.RequiereReaprobacion, await ctx.PtCompuertaEventos.Where(x => x.EncargoId == id && x.Compuerta == PtCompuerta.ARR).OrderByDescending(x => x.Orden).Select(x => x.Accion).FirstAsync());
        Assert.False(await ctx.PtEncargoOperaciones.IgnoreQueryFilters().AnyAsync(o => o.EncargoId == id && o.IsDeleted));
    }
}
