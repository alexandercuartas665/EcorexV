using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Hoja de datos y paquete 1125 del encargo. Casos del manual que cubren: D04 a D08, S13, S14, OP01, OP02 y NV-C07.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static Task<PtDeclaracionDto?> Declaracion(Escenario e, Guid id) => e.Como(e.Diego, s => s.DeclaracionAsync(id));

    private static async Task ConfirmadaAsync(Escenario e, Guid id)
    {
        var r = await e.Doc(id, (s, v) => s.ConfirmarMatrizAsync(id, v, "Revisada contra los contratos"));
        Assert.True(r.Ok, r.Mensaje);
    }

    [Fact]
    public async Task D06_D08_ElPaqueteSaleCuandoNadaIncumple_YSeDesactualiza()
    {
        var (e, id) = await ActivoAsync("PTH Paquete");
        var op = (await e.Ficha(id)).Operaciones.Single().Id;
        var guardados = e.Archivos.Tipos.Count;
        var r = await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));
        Assert.Contains("R1125-03", r.Mensaje);
        Assert.Contains("87", r.Mensaje);
        Assert.Equal(guardados, e.Archivos.Tipos.Count);

        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "deducible", "SI"))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.ResponderCasillaAsync(id, v, 87, false))).Ok);
        Assert.Contains("88", (await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1))).Mensaje);
        Assert.True((await e.Doc(id, (s, v) => s.ResponderCasillaAsync(id, v, 88, false))).Ok);
        Assert.False((await e.Como(e.Laura, s => s.GenerarPaqueteAsync(id, 0, 1, 1))).Ok); // solo documentador o gerente
        Assert.False((await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 0))).Ok);
        Assert.False((await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v - 1, 1, 1))).Ok); // version vieja
        // Punto 33: sin confirmar la matriz no hay paquete.
        Assert.Contains("falta confirmar la matriz", (await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 7))).Mensaje);
        await ConfirmadaAsync(e, id);
        r = await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 7));
        Assert.True(r.Ok, r.Mensaje);

        var d = (await Declaracion(e, id))!;
        var p = d.Paquetes.Single();
        Assert.Equal((8, null), (d.SiguienteEnvio, p.Motivo));
        Assert.Equal((true, "Diego", 1, "Dmuisca_010112513202600000007.xml"), (p.Vigente, p.Por, p.Totales.Registros, p.Archivo));
        Assert.Equal(["30"], d.SinAnalisis); // borrador hasta el analisis economico
        var f = (await e.Como(e.Diego, s => s.PaqueteArchivoAsync(p.Id)))!;
        using var copia = new MemoryStream();
        await f.Content.CopyToAsync(copia);
        var ch = await e.Como(e.Diego, s => s.RevisarXmlAsync(id, f.FileName, copia.ToArray()));
        Assert.DoesNotContain(ch, c => c.Estado == PtChequeoEstado.Incumple);

        // Ni el cliente invitado ni otra empresa lo alcanzan.
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.Null(await e.Como(mario, s => s.PaqueteArchivoAsync(p.Id)));
        Assert.Empty(await e.Como(mario, s => s.RevisarXmlAsync(id, "x.xml", copia.ToArray())));
        var otra = await EscenarioAsync("PTH Paquete B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.PaqueteArchivoAsync(p.Id)));
        Assert.Null(await Declaracion(otra, id));

        // OP02 y RN-PT-81: al cambiar la matriz deja de valer; lo que no se declara no lo toca.
        Assert.True((await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "matriz", "Otra controlante"))).Ok);
        Assert.True((await Declaracion(e, id))!.Paquetes.Single().Vigente);
        r = await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "monto", "2700000000"));
        Assert.Contains("desactualizado", r.Mensaje);
        p = (await Declaracion(e, id))!.Paquetes.Single();
        Assert.False(p.Vigente);
        Assert.Contains("2.700.000.000", p.Motivo);
        Assert.Contains("casilla 65: el paquete dice 2600000000 y hoy es 2700000000", p.Motivo);
        ch = await e.Como(e.Diego, s => s.RevisarXmlAsync(id, f.FileName, copia.ToArray()));
        Assert.Equal(["X15"], ch.Where(c => c.Estado == PtChequeoEstado.Incumple).Select(c => c.Codigo));

        // Punto 28: un numero de envio ya usado se rechaza antes de guardar, tambien en otro encargo del mismo cliente.
        await ConfirmadaAsync(e, id);
        guardados = e.Archivos.Tipos.Count;
        Assert.Contains("n.\u00ba 7 ya se us\u00f3 en este cliente: use el siguiente, 8", (await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 7))).Mensaje);
        Assert.Equal(guardados, e.Archivos.Tipos.Count);
        Assert.Equal(1, (await Declaracion(otra, (await otra.CrearAsync(Nuevo("900123452")))))!.SiguienteEnvio);
        Assert.True((await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 2, 8))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 2, 9))).Ok);
        Assert.Equal([(3, true), (2, false), (1, false)], (await Declaracion(e, id))!.Paquetes.Select(x => (x.Numero, x.Vigente)));
    }

    [Fact]
    public async Task D05_D07_SinIdentificacion_YSaldoDelPrestamo()
    {
        var (e, id) = await ActivoAsync("PTH Sin ID");
        var f = await e.Ficha(id);
        var (vin, op) = (f.Vinculados.Single().Id, f.Operaciones.Single().Id);
        Assert.Contains("ya tiene", (await e.Doc(id, (s, v) => s.DeclararSinIdAsync(id, v, vin, "No tiene en su pais"))).Mensaje);
        Assert.True((await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vin, "taxId", ""))).Ok);
        Assert.Contains((await e.Ficha(id)).Alertas, a => a.Codigo == "RN-PT-31");
        Assert.False((await e.Doc(id, (s, v) => s.DeclararSinIdAsync(id, v, vin, " "))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.DeclararSinIdAsync(id, v, vin, "En Bahamas no se expide"))).Ok);
        f = await e.Ficha(id);
        Assert.Equal(444444001, f.Vinculados.Single().SinIdNumero);
        Assert.DoesNotContain(f.Alertas, a => a.Codigo == "RN-PT-31");
        Assert.True((await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vin, "taxId", "BS-1"))).Ok);
        Assert.Equal((null, null), ((await e.Ficha(id)).Vinculados.Single().SinIdMotivo, (await e.Ficha(id)).Vinculados.Single().SinIdNumero));

        Assert.False((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "saldo", "5"))).Ok); // no es un prestamo
        foreach (var (campo, valor) in new[] { ("tipo", "42"), ("principal", "1800000000"), ("tasa", "6,8"), ("deducible", "SI") })
        {
            Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, campo, valor))).Ok);
        }
        Assert.Contains((await e.Ficha(id)).Alertas, a => a is { Codigo: "R1125-05", Celda: "H2", Alta: true });
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "saldo", "0"))).Ok); // se pago en el ano
        Assert.DoesNotContain((await e.Ficha(id)).Alertas, a => a.Celda == "H2");
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "tipo", "61"))).Ok);
        var o = (await e.Ficha(id)).Operaciones.Single();
        Assert.Equal((null, null, null, null), (o.Saldo, o.Principal, o.Metodo, o.Deducible));
        Assert.Contains((await e.Ficha(id)).Alertas, a => a is { Codigo: "R1125-01", Celda: "I2" });
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "naturaleza", "2"))).Ok);
        Assert.DoesNotContain((await e.Ficha(id)).Alertas, a => a.Alta);
    }

    [Fact]
    public async Task S13_NVC07_HojaDeDatosYConfirmacion()
    {
        var (e, id) = await ActivoAsync("PTH Hoja");
        var op = (await e.Ficha(id)).Operaciones.Single().Id;
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "deducible", "SI"))).Ok);
        Assert.Contains("de d\u00f3nde sale", (await e.Doc(id, (s, v) => s.GuardarCifraHojaAsync(id, v, PtCifra.Patrimonio, "9270000000", ""))).Mensaje);
        Assert.True((await e.Doc(id, (s, v) => s.GuardarCifraHojaAsync(id, v, PtCifra.Patrimonio, "9270000000", "Balance, pagina 3"))).Ok);
        Assert.Equal(9270 * MM, (await e.Ficha(id)).Patrimonio); // la sujecion usa la misma cifra
        Assert.True((await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "9000000000"))).Ok);
        var c = (await Declaracion(e, id))!.Cifras.Single(x => x.Clave == PtCifra.Patrimonio);
        Assert.Equal((9000 * MM, "Estimado de la firma"), (c.Valor, c.Fuente));

        // Lectura automatica con confianza baja: nadie la usa hasta que una persona la valide.
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var fila = await ctx.PtEncargoCifras.SingleAsync(x => x.EncargoId == id);
            (fila.Estado, fila.ValorLeido, fila.Confianza, fila.Fuente) = (PtCifraEstado.PorValidar, 9500 * MM, 62, "Lectura del balance");
            await ctx.SaveChangesAsync();
        }
        Assert.Equal(9000 * MM, (await e.Ficha(id)).Patrimonio);
        Assert.Equal(9500 * MM, (await Declaracion(e, id))!.Cifras.Single(x => x.Clave == PtCifra.Patrimonio).Leido);
        Assert.True((await e.Doc(id, (s, v) => s.ResolverLecturaAsync(id, v, PtCifra.Patrimonio, true))).Ok);
        Assert.Equal(9500 * MM, (await e.Ficha(id)).Patrimonio);
        Assert.False((await e.Doc(id, (s, v) => s.ResolverLecturaAsync(id, v, PtCifra.Patrimonio, true))).Ok);

        // La matriz no cuadra: solo se confirma con una explicacion, y un cambio la vuelve a abrir.
        Assert.True((await e.Doc(id, (s, v) => s.GuardarCifraHojaAsync(id, v, PtCifra.EgresosVinculados, "2000000000", "Nota 14"))).Ok);
        Assert.Contains((await e.Ficha(id)).Alertas, a => a.Codigo == "V2");
        Assert.Contains("explique", (await e.Doc(id, (s, v) => s.ConfirmarMatrizAsync(id, v, null))).Mensaje);
        Assert.True((await e.Doc(id, (s, v) => s.ConfirmarMatrizAsync(id, v, "La nota 14 no incluye las comisiones"))).Ok);
        Assert.Equal("Diego", (await Declaracion(e, id))!.ConfirmadaPor);
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "monto", "2700000000"))).Ok);
        Assert.Null((await Declaracion(e, id))!.ConfirmadaEn);
    }

    [Fact]
    public async Task Casilla87_LaRespondeElF1Aceptado_YLaMatrizLlenaLaHoja()
    {
        var (e, id) = await ActivoAsync("PTH F1");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var op = (await e.Ficha(id)).Operaciones.Single().Id;
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "deducible", "SI"))).Ok);
        await EnviarAsync(e, id, PtForm.MAT, mario);
        // Punto 30: mientras no se acepte, la hoja muestra la misma cifra del cliente con que se hace el cuadre.
        var eg = (await Declaracion(e, id))!.Cifras.Single(c => c.Clave == PtCifra.EgresosVinculados);
        Assert.NotNull(eg.Valor);
        Assert.Contains("sin validar por la firma", eg.Fuente);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.MAT, v))).Ok);
        Assert.All((await Declaracion(e, id))!.Cifras, c => Assert.Equal("Formulario de la matriz del cliente (el archivo no trae esta cifra)", c.Fuente)); // el archivo se cargo antes de escribirlas

        Assert.True((await e.Doc(id, (s, v) => s.ResponderCasillaAsync(id, v, 87, true))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.ResponderCasillaAsync(id, v, 88, false))).Ok);
        var ops = (await e.Ficha(id)).Operaciones;
        foreach (var o in ops.Where(o => PtSujecion.Tipo(o.Tipo)!.Naturaleza == PtNaturaleza.Egreso && o.Deducible is null)) { Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, o.Id, "deducible", "SI"))).Ok); }
        await ConfirmadaAsync(e, id);
        var g = await e.Doc(id, (s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));
        Assert.True(g.Ok, g.Mensaje);
        await EnviarAsync(e, id, PtForm.F1, mario);
        Assert.False((await Declaracion(e, id))!.Casilla87DelCliente); // enviado no es aceptado
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.F1, v))).Ok);
        var d = (await Declaracion(e, id))!;
        Assert.True(d.Casilla87DelCliente);
        Assert.Equal(d.Casilla87 == true, d.Paquetes.Single().Vigente);
        Assert.Contains("F1 aceptado", (await e.Doc(id, (s, v) => s.ResponderCasillaAsync(id, v, 87, true))).Mensaje);
    }

    [Fact]
    public async Task OpcionesDelAno_ValorTotalYCodigosDePais()
    {
        var e = await EscenarioAsync("PTH Opciones");
        Assert.False((await e.Par(e.Laura, (s, v) => s.GuardarTotal1125Async(2025, v, true))).Ok); // aprobado: no se edita
        await e.Parametros(e.Laura, s => s.ListarAsync());
        var r = await e.Par(e.Laura, (s, v) => s.GuardarTotal1125Async(2026, v, true), 2026);
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await e.Par(e.Laura, (s, v) => s.GuardarCodigosPaisAsync(2026, v, "Suiza"), 2026)).Ok);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarCodigosPaisAsync(2026, v, "Suiza=999"), 2026)).Ok);
        var reglas = (await e.Como(e.Gerente, s => s.ReglasAsync())).Single(x => x.AnioGravable == 2026);
        Assert.Equal((true, "999", "076"), (reglas.Total1125PorPais, reglas.CodigosPais["Suiza"], reglas.CodigosPais["Brasil"]));
    }
}
