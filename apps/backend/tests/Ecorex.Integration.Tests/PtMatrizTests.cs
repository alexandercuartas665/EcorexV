using System.Text;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>ADR-0269, matriz por plantilla Excel y expediente. Casos simulados del manual que cubren: C08, C09, T01, NR08, NR09 y NV-C11.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static readonly Guid SinId = Guid.Empty;

    [Fact]
    public async Task C08_NR09_MandaElArchivoYCambiaElAlcance()
    {
        var e = await EscenarioAsync("PTG Matriz");
        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        // Un prestamo que hoy no se documenta y una venta que si.
        var id = await e.CrearAsync(Nuevo("900123451") with
        {
            Vinculados = [new("Demo Trading Ltd.", "Estados Unidos", 5, "US-1", "Miami")],
            Operaciones = [new("30", 0, 2600 * MM, null, "TU", "MCG"), new("42", 0, 95 * MM, 1800 * MM)],
        });
        Assert.True((await e.Ger(id, (s, v) => s.ActivarAsync(id, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var luis = await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        Assert.False((await e.Ficha(id)).Tipos.Single(t => t.Tipo == "42").Documenta);

        var plantilla = await PlantillaAsync(e, id, mario);
        Assert.Equal((2, "ENC"), (PtMatrizExcel.Leer(plantilla).Operaciones.Count, PtMatrizExcel.Leer(plantilla).Codigo[..3]));
        Assert.Contains("se carga con su plantilla", (await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, 0, "matrizXls", "m.xlsx", new MemoryStream(plantilla)))).Mensaje);
        Assert.Contains("solo lectura", (await e.Form(luis, s => s.LeerMatrizAsync(id, 0, plantilla))).Error);
        Assert.Contains("solo lectura", (await e.Form(luis, s => s.ConfirmarMatrizAsync(id, 0, "m.xlsx", plantilla))).Mensaje);
        Assert.Contains("los diligencia el cliente", (await e.Form(e.Diego, s => s.ConfirmarMatrizAsync(id, 0, "m.xlsx", plantilla))).Mensaje);
        Assert.Empty((await e.Form(mario, s => s.LeerMatrizAsync(id, 0, plantilla))).Diferencias);

        var archivo = Cambiar(plantilla, w =>
        {
            var h = w.Worksheet("02 Reporte Operaciones");
            for (var f = 2; f <= 3; f++) { if (h.Cell(f, 2).GetString().StartsWith("42", StringComparison.Ordinal)) { h.Cell(f, 4).Value = 4_400_000_000; h.Cell(f, 5).Value = 6.8; } }
            w.Worksheet("05 Otros ingresos").Cell("A2").Value = "Arrendamientos";
            w.Worksheet("05 Otros ingresos").Cell("B2").Value = 40_000_000;
            w.Worksheet("10 Cuadre con EEFF").Cell("B2").Value = 4_900_000_000;
        });
        var antes = await e.Ficha(id);
        var r = await e.Form(mario, s => s.LeerMatrizAsync(id, 0, archivo));
        Assert.Null(r.Error);
        Assert.Equal((1, 2, 10), (r.Vinculados, r.Operaciones.Count, r.Hojas.Count));
        Assert.Contains(r.Diferencias, d => d.Contains("principal $ 1.800.000.000 en el encargo y $ 4.400.000.000 en el archivo"));
        Assert.Equal(antes.Version, (await e.Ficha(id)).Version); // leer no guarda

        var c = await e.Form(mario, s => s.ConfirmarMatrizAsync(id, 0, "matriz.xlsx", archivo));
        Assert.True(c.Ok, c.Mensaje);
        Assert.Contains("Otra persona cambi\u00f3", (await e.Form(mario, s => s.ConfirmarMatrizAsync(id, 0, "matriz.xlsx", archivo))).Mensaje); // doble clic
        var f1 = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!;
        Assert.Equal((c.Version, "RI-01"), (f1.Item.Version, f1.Archivos["matrizXls"].Referencia));
        Assert.StartsWith("10 de 10 hojas", f1.Calculos["hojas"]);
        Assert.Equal("4900000000", PtFormReglas.Texto(f1.Datos, "ingresos"));
        Assert.Equal("Arrendamientos", PtFormReglas.Filas(f1.Datos, "otrosIngresos").Single()["concepto"]);

        // Mientras no la envie, la firma no ve nada de esto; el cliente si sigue sobre lo suyo.
        var ficha = await e.Ficha(id);
        Assert.Equal(1800m * MM, ficha.Operaciones.Single(o => o.Tipo == "42").Principal);
        Assert.DoesNotContain(ficha.Bitacora, b => b.Texto.Contains("4.400.000.000") || b.Texto.Contains("matriz.xlsx"));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.False(await ctx.Notifications.AnyAsync(n => n.Title.Contains("la matriz del cliente trae")));
        Assert.Equal(1800m * MM, PtMatrizExcel.Leer(await PlantillaAsync(e, id, e.Diego)).Operaciones.Single(o => o.Tipo == "42").Principal);
        Assert.Equal(4400m * MM, PtMatrizExcel.Leer(await PlantillaAsync(e, id, mario)).Operaciones.Single(o => o.Tipo == "42").Principal);

        await EnviarAsync(e, id, PtForm.MAT, mario);
        ficha = await e.Ficha(id);
        var p = ficha.Operaciones.Single(o => o.Tipo == "42");
        Assert.Equal((4400m * MM, 6.8m), (p.Principal, p.Tasa));
        Assert.Equal(antes.Operaciones.Select(o => o.Id).Order(), ficha.Operaciones.Select(o => o.Id).Order()); // son las mismas filas
        Assert.Equal("TU", ficha.Operaciones.Single(o => o.Tipo == "30").Metodo); // lo que puso la firma se conserva
        Assert.True(ficha.Tipos.Single(t => t.Tipo == "42").Documenta);
        Assert.Contains(ficha.Bitacora, b => b.Texto.Contains("10 hojas le\u00eddas") && b.Texto.Contains("4.400.000.000"));
        Assert.True(await ctx.Notifications.AnyAsync(n => n.RecipientTenantUserId == e.Gerente.TenantUserId && n.Title.Contains("la matriz del cliente trae")));
    }

    [Fact]
    public async Task Matriz_FilasNuevasYQueFaltan_YPlantillaDeOtroEncargo()
    {
        var (e, id) = await ActivoAsync("PTG Matriz filas");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var otro = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(otro, (s, v) => s.ActivarAsync(otro, v, new DateOnly(2026, 7, 31)))).Ok);
        var vecino = await ClienteAsync(e, otro, "Vecino", PtAccesoRol.Administrador);
        Assert.Null(await e.Form(vecino, s => s.PlantillaAsync(id)));
        var ajena = await PlantillaAsync(e, otro, vecino);
        Assert.Contains("no de ENC", (await e.Form(mario, s => s.LeerMatrizAsync(id, 0, ajena))).Errores.Single());
        var guardados = e.Archivos.Tipos.Count;
        Assert.False((await e.Form(mario, s => s.ConfirmarMatrizAsync(id, 0, "ajena.xlsx", ajena))).Ok);
        Assert.Equal(e.Archivos.Tipos.Count - guardados, e.Archivos.Borrados); // no queda archivo suelto

        var archivo = Cambiar(await PlantillaAsync(e, id, mario), w =>
        {
            w.Worksheet("01 Vinculados").Cell("A3").Value = "Demo Nueva Inc.";
            w.Worksheet("01 Vinculados").Cell("B3").Value = "M\u00e9xico";
            var h = w.Worksheet("02 Reporte Operaciones");
            h.Row(2).Clear();
            h.Cell("A3").Value = "Demo Nueva Inc.";
            h.Cell("B3").Value = "36";
            h.Cell("C3").Value = 500_000_000;
        });
        var r = await e.Form(mario, s => s.LeerMatrizAsync(id, 0, archivo));
        Assert.Contains(r.Diferencias, d => d.StartsWith("Vinculado nuevo: Demo Nueva Inc.", StringComparison.Ordinal));
        Assert.Contains(r.Diferencias, d => d.StartsWith("El archivo no trae: 30", StringComparison.Ordinal));
        var viejo = (await e.Ficha(id)).Vinculados.Single();
        Assert.Contains($"El archivo ya no trae operaciones con {viejo.Nombre}", r.Diferencias);
        Assert.Contains(r.Alertas, a => a.Codigo == "RN-PT-31" && a.Celda == "A3");
        Assert.True((await e.Form(mario, s => s.ConfirmarMatrizAsync(id, 0, "matriz.xlsx", archivo))).Ok);
        Assert.Equal("30", (await e.Ficha(id)).Operaciones.Single().Tipo);
        await EnviarAsync(e, id, PtForm.MAT, mario);
        var ficha = await e.Ficha(id);
        Assert.Equal(("36", 500m * MM), ficha.Operaciones.Select(o => (o.Tipo, o.Monto)).Single());
        Assert.Equal(2, ficha.Vinculados.Count); // el que ya estaba no se borra
        Assert.DoesNotContain(ficha.Operaciones, o => o.VinculadoId == viejo.Id);

        // El vinculado sin operaciones no cuenta en V3 ni en lo que se compara con el F1.
        await EnviarAsync(e, id, PtForm.F1, mario);
        Assert.Equal("1", PtFormReglas.Texto((await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F1)))!.Datos, "nVinc"));
        Assert.DoesNotContain((await e.Ficha(id)).Alertas, a => a.Codigo == "V3");
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.ObservarAsync(id, PtForm.F1, v, "nVinc", "Revise el n\u00famero"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.F1, v, null))).Ok);
        var vf = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.GuardarAsync(id, PtForm.F1, vf, "nVinc", JsonValue.Create("2")))).Ok);
        vf = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, vf, true))).Ok);
        Assert.Contains((await e.Ficha(id)).Alertas, a => a.Codigo == "V3" && a.Texto == "El F1 declara 2 vinculado(s) con operaciones y la matriz tiene 1");
        Assert.EndsWith("trae 1; el F1 reporta 2", (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F1)))!.Diferencias["nVinc"]);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(1, await ctx.PtEncargoOperaciones.IgnoreQueryFilters().CountAsync(o => o.EncargoId == id && o.IsDeleted));
    }

    [Fact]
    public async Task T01_NR08_CuadreYCifrasDelCliente()
    {
        var (e, id) = await ActivoAsync("PTG Cifras");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var op = (await e.Ficha(id)).Operaciones.Single();
        Assert.True((await e.Ger(id, (s, v) => s.GuardarOperacionAsync(id, v, op.Id, "tipo", "36"))).Ok);
        await LlenarAsync(e, id, PtForm.MAT, mario);
        await Poner("egresosVinc", "2000000000");
        await Poner("patrimonio", "9900000000");
        Assert.DoesNotContain((await e.Ficha(id)).Alertas, a => a.Codigo == "V2"); // un borrador del cliente no alerta
        var v0 = await VersionAsync(e, id, PtForm.MAT);
        var envio = await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, v0, true));
        Assert.True(envio.Ok, envio.Mensaje);

        var ficha = await e.Ficha(id);
        Assert.Contains(ficha.Alertas, a => a.Codigo == "V2" && a.Texto.Contains("$ 2.600.000.000") && a.Texto.Contains("$ 2.000.000.000"));
        Assert.Equal((9000m * MM, 2), (ficha.Patrimonio, ficha.FaltaFirme.Count));
        Assert.True((await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.MAT)))!.Diferencias.ContainsKey("patrimonio")); // la firma lo ve antes de aceptar

        var r = await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.MAT, v));
        Assert.True(r.Ok, r.Mensaje);
        ficha = await e.Ficha(id);
        Assert.Equal(9900m * MM, ficha.Patrimonio);
        Assert.Equal([PtForm.F1], ficha.FaltaFirme);
        Assert.Contains(ficha.Bitacora, b => b.Texto.Contains("la firma hab\u00eda estimado $ 9.000.000.000 y el cliente reporta $ 9.900.000.000"));
        await EnviarAsync(e, id, PtForm.F1, mario);
        Assert.True((await Firma(e, id, PtForm.F1, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.F1, v))).Ok);
        Assert.Empty((await e.Ficha(id)).FaltaFirme);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Sujeci\u00f3n en firme", StringComparison.Ordinal));

        async Task Poner(string campo, string valor)
        {
            var v = await VersionAsync(e, id, PtForm.MAT);
            var g = await e.Form(mario, s => s.GuardarAsync(id, PtForm.MAT, v, campo, JsonValue.Create(valor)));
            Assert.True(g.Ok, g.Mensaje);
        }
    }

    /// <summary>Punto 50: el archivo no cambia un campo que la firma no devolvio, y los dos lados se enteran.</summary>
    [Fact]
    public async Task ElArchivoTraeOtraCifra_EnUnCampoCerradoOAbierto()
    {
        var (e, id) = await ActivoAsync("PTG Hoja diez");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var op = (await e.Ficha(id)).Operaciones.Single();
        Assert.True((await e.Ger(id, (s, v) => s.GuardarOperacionAsync(id, v, op.Id, "tipo", "36"))).Ok); // un egreso de 2.600
        await LlenarAsync(e, id, PtForm.MAT, mario);
        var abierto = await Leer(Con(2600));
        Assert.Empty(abierto.NoCambian);
        Assert.DoesNotContain(abierto.Alertas, a => a.Codigo == "V2"); // el campo esta abierto: manda el archivo
        await Cargar(Con(2600));
        await Cargar(Con(3100)); // abierto: la cifra entra al formulario
        Assert.Equal("3100000000", PtFormReglas.Texto((await Mat(mario)).Datos, "egresosVinc"));
        await Enviar();
        Assert.Empty((await Mat(e.Diego)).Aparte); // cifras iguales

        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.ObservarAsync(id, PtForm.MAT, v, "matrizXls", "Revise la matriz"))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.MAT, v, null))).Ok);
        Assert.Empty((await Leer(Con(3100))).NoCambian);
        var r = await Leer(Con(2600, 70));
        Assert.Equal(["egresosVinc", "otrosIngresos"], r.NoCambian.Select(x => x.Campo));
        Assert.Equal(("$ 2.600.000.000", "$ 3.100.000.000"), (r.NoCambian[0].Archivo, r.NoCambian[0].Formulario));
        Assert.Contains("Regalos: $ 70.000.000", r.NoCambian[1].Archivo);
        Assert.Contains(r.Alertas, a => a.Codigo == "V2" && a.Texto.Contains("$ 3.100.000.000")); // la misma cifra que cruza la firma

        await Cargar(Con(2600, 70));
        Assert.Equal("3100000000", PtFormReglas.Texto((await Mat(mario)).Datos, "egresosVinc"));
        Assert.Empty((await Mat(e.Diego)).Aparte); // aun es borrador
        var obs = await VersionAsync(e, id, PtForm.MAT);
        Assert.True((await e.Form(mario, s => s.ResponderAsync(id, PtForm.MAT, obs, "matrizXls", "Corregida"))).Ok);
        await Enviar();
        Assert.Empty((await Mat(mario)).Aparte);
        Assert.Equal(["egresosVinc", "otrosIngresos"], (await Mat(e.Diego)).Aparte.Select(x => x.Campo));
        var ficha = await e.Ficha(id);
        Assert.Contains(ficha.Bitacora, b => b.Texto.Contains("el archivo trae otra cifra") && b.Texto.Contains("$ 2.600.000.000. En el formulario queda $ 3.100.000.000"));
        Assert.Contains(ficha.Alertas, a => a.Codigo == "V2" && a.Texto.Contains("$ 3.100.000.000"));
        Assert.Contains("(el archivo trae $ 2.600.000.000), sin validar", (await e.Como(e.Diego, s => s.DeclaracionAsync(id)))!.Cifras.Single(c => c.Clave == PtCifra.EgresosVinculados).Fuente);

        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.CerrarObservacionAsync(id, PtForm.MAT, v, "matrizXls"))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.MAT, v))).Ok);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var hoja = await ctx.PtEncargoCifras.AsNoTracking().Where(c => c.EncargoId == id).ToDictionaryAsync(c => c.Clave);
        Assert.Equal((3100m * MM, "Formulario de la matriz del cliente (el archivo trae $ 2.600.000.000)", (Guid?)null), (hoja[PtCifra.EgresosVinculados].Valor, hoja[PtCifra.EgresosVinculados].Fuente, hoja[PtCifra.EgresosVinculados].ArchivoId));
        Assert.Equal("Hoja 10 de la matriz del cliente", hoja[PtCifra.Patrimonio].Fuente); // esta si coincide
        Assert.NotNull(hoja[PtCifra.Patrimonio].ArchivoId);

        // Punto 52: con la matriz en el encargo, el conteo ya no es un estimado de la firma.
        await LlenarAsync(e, id, PtForm.F1, mario);
        var vf = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.GuardarAsync(id, PtForm.F1, vf, "nOps", JsonValue.Create("6")))).Ok);
        vf = await VersionAsync(e, id, PtForm.F1);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, vf, true))).Ok);
        Assert.Equal("La matriz aceptada trae 1; el F1 reporta 6", (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F1)))!.Diferencias["nOps"]);

        byte[] Con(int egresos, int otros = 0) => Cambiar(PlantillaAsync(e, id, mario).GetAwaiter().GetResult(), w =>
        {
            w.Worksheet("10 Cuadre con EEFF").Cell("B5").Value = egresos * MM;
            if (otros > 0) { w.Worksheet("05 Otros ingresos").Cell("A2").Value = "Regalos"; w.Worksheet("05 Otros ingresos").Cell("B2").Value = otros * MM; }
        });
        Task<PtMatResumenDto> Leer(byte[] a) => Version(v => e.Form(mario, s => s.LeerMatrizAsync(id, v, a)));
        async Task Cargar(byte[] a) { var g = await Version(v => e.Form(mario, s => s.ConfirmarMatrizAsync(id, v, "matriz.xlsx", a))); Assert.True(g.Ok, g.Mensaje); }
        async Task Enviar() { var g = await Version(v => e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, v, true))); Assert.True(g.Ok, g.Mensaje); }
        async Task<X> Version<X>(Func<long, Task<X>> f) => await f(await VersionAsync(e, id, PtForm.MAT));
        async Task<PtFormularioDto> Mat(Usuario u) => (await e.Form(u, s => s.AbrirAsync(id, PtForm.MAT)))!;
    }

    [Fact]
    public async Task C09_ElClienteVeElAvisoSinNombres()
    {
        var (e, id) = await ActivoAsync("PTG Anexos");
        await e.CrearAsync(Nuevo("900123452") with { Nombre = "Secreta Industrial S.A.S.", Matriz = "Otra matriz" });
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        using var w = new XLWorkbook();
        w.AddWorksheet("Balance").Cell("A1").Value = "ok";
        w.AddWorksheet("SECRETA INDUSTRIAL").Hide();
        using var s0 = new MemoryStream();
        w.SaveAs(s0);
        var r = await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, 0, "anexos", "anexos.xlsx", new MemoryStream(s0.ToArray())));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("hojas ocultas", r.Mensaje);

        var suyo = (await e.Form(mario, s => s.InsumosAsync(id)))!.Expediente.Single();
        Assert.Equal("RI-01", suyo.Archivo.Referencia);
        Assert.StartsWith("El libro trae hojas ocultas.", suyo.Archivo.Alertas.Single());
        var campo = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["anexos"];
        foreach (var t in new[] { r.Mensaje, string.Join(' ', campo.Alertas), System.Text.Json.JsonSerializer.Serialize(await e.Form(mario, s => s.InsumosAsync(id))) }) { Assert.DoesNotContain("secreta", t, StringComparison.OrdinalIgnoreCase); }
        Assert.Empty((await e.Form(e.Diego, s => s.InsumosAsync(id)))!.Expediente); // aun no lo envia
        Assert.DoesNotContain((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("Secreta", StringComparison.OrdinalIgnoreCase) || b.Texto.Contains("anexos.xlsx"));

        // Si lo unico raro es el nombre de otra empresa, al cliente no se le dice nada y la firma si lo ve (RN-PT-44).
        w.Worksheet("SECRETA INDUSTRIAL").Unhide();
        using var s1 = new MemoryStream();
        w.SaveAs(s1);
        r = await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, r.Version, "anexos", "anexos.xlsx", new MemoryStream(s1.ToArray())));
        Assert.True(r.Ok, r.Mensaje);
        Assert.DoesNotContain("libro trae", r.Mensaje);
        Assert.Empty((await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["anexos"].Alertas);
        await LlenarAsync(e, id, PtForm.MAT, mario);
        var v = await VersionAsync(e, id, PtForm.MAT);
        w.Worksheet("SECRETA INDUSTRIAL").Hide();
        using var s2 = new MemoryStream();
        w.SaveAs(s2);
        r = await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, v, "anexos", "anexos.xlsx", new MemoryStream(s2.ToArray())));
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, r.Version, true))).Ok);
        var firma = (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["anexos"].Alertas;
        Assert.Contains(firma, a => a.Contains("otro cliente de la firma: Secreta Industrial S.A.S.", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(firma, a => a.StartsWith("Hojas ocultas", StringComparison.Ordinal));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("anexos.xlsx") && b.Texto.Contains("Alerta RN-PT-44"));
        var visto = Assert.Single((await e.Form(e.Diego, s => s.InsumosAsync(id)))!.Expediente, x => x.Archivo.Nombre == "anexos.xlsx"); // solo la version que mando
        Assert.True(visto.Archivo.VersionArchivo > 1);
        Assert.True(visto.SaltaVersiones);
        Assert.DoesNotContain((await e.Form(mario, s => s.InsumosAsync(id)))!.Expediente, x => x.SaltaVersiones); // el cliente las ve todas
    }

    [Fact]
    public async Task NVC11_MoverUnArchivoSoloDentroDelGrupo()
    {
        var (e, id) = await ActivoAsync("PTG Mover");
        var hermana = await Otro("900123452", "Hermana Demo S.A.S.", "GRUPO DEMO.");
        var ajeno = await Otro("900123453", "Ajena S.A.S.", "Otra matriz");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await LlenarAsync(e, id, PtForm.MAT, mario);
        var v0 = await VersionAsync(e, id, PtForm.MAT);
        var carga = await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, v0, "eeff", "eeff.pdf", new MemoryStream(Encoding.ASCII.GetBytes("abc"))));
        var borrador = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["eeff"].Id;
        Assert.Contains("no encontrado", (await e.Form(e.Gerente, s => s.MoverArchivoAsync(borrador, hermana))).Mensaje); // la firma aun no lo conoce
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, carga.Version, true))).Ok);
        async Task<PtExpedienteDto> Eeff(Usuario u) => (await e.Form(u, s => s.InsumosAsync(id)))!.Expediente.Single(x => x.Archivo.Nombre == "eeff.pdf");
        var a = await Eeff(e.Gerente);
        Assert.True(a.PuedeMover);
        Assert.False((await Eeff(e.Diego)).PuedeMover);
        Assert.Empty(await e.Form(mario, s => s.DestinosAsync(id)));
        Assert.Equal(hermana, (await e.Form(e.Gerente, s => s.DestinosAsync(id))).Single().EncargoId); // el ajeno no se ofrece

        Task<PtResult> Mover(Usuario u, Guid destino) => e.Form(u, s => s.MoverArchivoAsync(a.Archivo.Id, destino));
        Assert.Contains("no encontrado", (await Mover(mario, hermana)).Mensaje);
        Assert.Contains("gerente y el socio", (await Mover(e.Diego, hermana)).Mensaje);
        Assert.Contains("Elija", (await Mover(e.Gerente, SinId)).Mensaje);
        Assert.Contains("es otro cliente", (await Mover(e.Gerente, ajeno)).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Intento bloqueado", StringComparison.Ordinal) && b.Texto.Contains("otro cliente"));
        Assert.Empty((await e.Form(e.Gerente, s => s.InsumosAsync(ajeno)))!.Expediente);

        // Opcion del ano: solo entre encargos del mismo cliente.
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.MoverSoloMismoCliente, (bool?)true));
            Assert.Empty(await e.Form(e.Gerente, s => s.DestinosAsync(id)));
            Assert.Contains("solo permiten mover", (await Mover(e.Gerente, hermana)).Mensaje);
            await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.MoverSoloMismoCliente, (bool?)null));
        }

        var r = await Mover(e.Gerente, hermana);
        Assert.True(r.Ok, r.Mensaje);
        var origen = await Eeff(e.Gerente);
        var copia = (await e.Form(e.Gerente, s => s.InsumosAsync(hermana)))!.Expediente.Single();
        Assert.StartsWith("Movido a ENC", origen.Movido);
        Assert.StartsWith("Recibido de ENC", copia.Recibido);
        Assert.Equal((a.Archivo.Referencia, a.Archivo.Sha256), (copia.Archivo.Referencia, copia.Archivo.Sha256));
        Assert.NotNull(await e.Form(e.Gerente, s => s.ArchivoAsync(copia.Archivo.Id)));
        Assert.DoesNotContain("ENC", (await Eeff(mario)).Movido!);
        Assert.Equal("", PtFormReglas.Texto((await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Datos, "eeff")); // hay que cargar el correcto
        Assert.Contains("ya fue movido", (await Mover(e.Gerente, hermana)).Mensaje);

        async Task<Guid> Otro(string nit, string nombre, string matriz)
        {
            var x = await e.CrearAsync(Nuevo(nit) with { Nombre = nombre, Matriz = matriz });
            Assert.True((await e.Ger(x, (s, v) => s.ActivarAsync(x, v, new DateOnly(2026, 7, 31)))).Ok);
            return x;
        }
    }

    private static async Task<byte[]> PlantillaAsync(Escenario e, Guid id, Usuario u)
    {
        var f = (await e.Form(u, s => s.PlantillaAsync(id)))!;
        using var s0 = new MemoryStream();
        await f.Content.CopyToAsync(s0);
        return s0.ToArray();
    }

    private static byte[] Cambiar(byte[] plantilla, Action<XLWorkbook> cambio)
    {
        using var w = new XLWorkbook(new MemoryStream(plantilla));
        cambio(w);
        using var s = new MemoryStream();
        w.SaveAs(s);
        return s.ToArray();
    }
}
