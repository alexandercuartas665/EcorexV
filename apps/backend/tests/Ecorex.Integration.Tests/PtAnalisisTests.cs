using ClosedXML.Excel;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Analisis economico del encargo: F-C3, comparables, C-EXT, confirmacion del ajuste, prestamo y soporte JNC.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static readonly PtMetodoDatos Fc3 = new("TU", "MCG", 1, ["Distribuidora de riesgo limitado", "Bases publicas", "Mismas funciones", "Sin ajustes"], PtAnalisisReglas.DescartesTipo);
    private static readonly DateOnly Consultado = new(2026, 3, 1);

    private static async Task<PtAnalisisEncargoDto> Analisis(Escenario e, Guid id) => (await e.Como(e.Diego, s => s.AnalisisAsync(id)))!;

    private static byte[] Busqueda(params (string Nombre, double Valor)[] filas)
    {
        using var w = new XLWorkbook();
        var h = w.AddWorksheet();
        (h.Cell("A1").Value, h.Cell("B1").Value) = ("Comparable", "Valor");
        for (var i = 0; i < filas.Length; i++) { (h.Cell(i + 2, 1).Value, h.Cell(i + 2, 2).Value) = (filas[i].Nombre, filas[i].Valor); }
        using var s = new MemoryStream();
        w.SaveAs(s);
        return s.ToArray();
    }

    [Fact]
    public async Task E6_ElAnalisisDeUnTipo_HastaElXml()
    {
        var (e, id) = await ActivoAsync("PTI Tipo");
        async Task Bien(Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await e.Doc(id, f); Assert.True(r.Ok, r.Mensaje); }
        var op = (await e.Ficha(id)).Operaciones.Single().Id;
        Assert.Equal((PtAnalisisEstado.Incompleto, "30"), ((await Analisis(e, id)).Analisis.Single().Z.R.Estado, (await Analisis(e, id)).Analisis.Single().Z.Clave));

        // F-C3: sin justificar no se guarda; al guardarlo manda sobre la matriz.
        Assert.Contains("RN-PT-61", (await e.Doc(id, (s, v) => s.GuardarMetodoAsync(id, v, "30", Fc3 with { Criterios = ["a", null, null, null] }))).Mensaje);
        Assert.False((await e.Como(e.Laura, s => s.GuardarMetodoAsync(id, 0, "30", Fc3))).Ok);
        await Bien((s, v) => s.GuardarMetodoAsync(id, v, "30", Fc3 with { Pli = "MO" }));
        Assert.Equal("MO", (await e.Ficha(id)).Operaciones.Single().Pli);
        Assert.False((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "metodo", "PC"))).Ok);
        await Bien((s, v) => s.GuardarMetodoAsync(id, v, "30", Fc3));

        // C-EXT: sin autorizacion no se carga el archivo; la decide el gerente o el socio y rechazar exige motivo.
        var libro = Busqueda(("Uno", 2.10), ("Dos", 3.40), ("Tres", 4.00), ("Cuatro", 5.20), ("Cinco", 6.80), ("Seis", 7.50), ("Siete", 8.10), ("Ocho", 9.90), ("Nueve", 11.30), ("Diez", 14.00));
        Task<PtResult> Cargar() => e.Doc(id, (s, v) => s.CargarComparablesAsync(id, v, "30", "busqueda.xlsx", libro, "Base simulada", Consultado));
        var guardados = e.Archivos.Tipos.Count;
        Assert.Contains("C-EXT", (await Cargar()).Mensaje);
        await Bien((s, v) => s.PedirConsultaAsync(id, v, "Base simulada", "Comparables 2025"));
        var c1 = (await Analisis(e, id)).Consultas.Single().Id;
        Assert.False((await e.Doc(id, (s, v) => s.DecidirConsultaAsync(id, v, c1, true, null))).Ok);
        Assert.False((await e.Ger(id, (s, v) => s.DecidirConsultaAsync(id, v, c1, false, " "))).Ok);
        Assert.True((await e.Ger(id, (s, v) => s.DecidirConsultaAsync(id, v, c1, true, null))).Ok);
        Assert.False((await e.Ger(id, (s, v) => s.DecidirConsultaAsync(id, v, c1, false, "x"))).Ok); // ya se decidio
        Assert.Equal(guardados, e.Archivos.Tipos.Count);
        Assert.True((await Cargar()).Ok);
        Assert.Contains("ya est\u00e1n", (await Cargar()).Mensaje);
        var a = (await Analisis(e, id)).Analisis.Single();
        Assert.Equal(10, a.Z.R.Aceptados);
        Assert.Contains("busqueda.xlsx", a.Archivos[a.Z.Analisis!.Comparables.First().ArchivoId!.Value]);

        // Las cifras dan 3,00 %: fuera del rango [4,30 ; 9,45].
        await Bien((s, v) => s.GuardarAnalisisAsync(id, v, "30", "costos", "4563000000"));
        a = (await Analisis(e, id)).Analisis.Single();
        Assert.Equal((3.00m, 4.30m, 7.15m, 9.45m, 176_625_758m), (a.Z.R.Indicador!.Value, a.Z.R.Rango!.Q1, a.Z.R.Rango.Mediana, a.Z.R.Rango.Q3, a.Z.R.Propuesto!.Value));
        Assert.Contains("RN-PT-69", (await e.Doc(id, (s, v) => s.ConfirmarAnalisisAsync(id, v, "30", "2600000001", "Sustento de la cifra"))).Mensaje);
        Assert.Contains("distinta", (await e.Doc(id, (s, v) => s.ConfirmarAnalisisAsync(id, v, "30", "1000", null))).Mensaje);
        await Bien((s, v) => s.ConfirmarAnalisisAsync(id, v, "30", "176625758", null));
        a = (await Analisis(e, id)).Analisis.Single();
        Assert.Equal((PtAnalisisEstado.Completo, "Diego"), (a.Z.R.Estado, a.Z.Analisis!.ConfirmadoPor));

        // El paquete deja de ser borrador y lleva el rango y el ajuste.
        await Bien((s, v) => s.GuardarOperacionAsync(id, v, op, "deducible", "SI"));
        await Bien((s, v) => s.ResponderCasillaAsync(id, v, 87, false));
        await Bien((s, v) => s.ResponderCasillaAsync(id, v, 88, false));
        Assert.Empty((await Declaracion(e, id))!.SinAnalisis);
        await ConfirmadaAsync(e, id);
        await Bien((s, v) => s.GenerarPaqueteAsync(id, v, 1, 1));
        var p = (await Declaracion(e, id))!.Paquetes.Single();
        using var copia = new MemoryStream();
        await (await e.Como(e.Diego, s => s.PaqueteArchivoAsync(p.Id)))!.Content.CopyToAsync(copia);
        var xml = System.Text.Encoding.Latin1.GetString(copia.ToArray());
        foreach (var x in new[] { "liminp=\"4.300\"", "med=\"7.150\"", "limsup=\"9.450\"", "ajuste=\"176625758\"" }) { Assert.Contains(x, xml); }

        // RN-PT-109: rechazar y restaurar exigen motivo; el resultado cambia y vence la confirmacion y el paquete.
        var diez = a.Z.Analisis.Comparables.Single(c => c.Nombre == "Diez").Id;
        Assert.False((await e.Doc(id, (s, v) => s.DecidirComparableAsync(id, v, diez, false, ""))).Ok);
        await Bien((s, v) => s.DecidirComparableAsync(id, v, diez, false, "Tiene intangibles propios"));
        a = (await Analisis(e, id)).Analisis.Single();
        Assert.Equal((PtAnalisisEstado.Desactualizado, 6.80m), (a.Z.R.Estado, a.Z.R.Rango!.Mediana));
        Assert.False((await Declaracion(e, id))!.Paquetes.Single().Vigente);
        await Bien((s, v) => s.DecidirComparableAsync(id, v, diez, true, "Se revisaron sus notas"));
        a = (await Analisis(e, id)).Analisis.Single();
        Assert.Equal((PtAnalisisEstado.Completo, 2), (a.Z.R.Estado, a.Z.Analisis!.Comparables.Single(c => c.Id == diez).Cambios.Count));
        Assert.Contains("desactualizado", (await Analisis(e, id)).PaqueteViejo); // el ajuste vuelve a valer, el paquete no
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("RN-PT-109", StringComparison.Ordinal));
    }

    [Fact]
    public async Task E6_SoportesYAislamiento()
    {
        var (e, id) = await ActivoAsync("PTI Soportes");
        async Task Bien(Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await e.Doc(id, f); Assert.True(r.Ok, r.Mensaje); }
        byte[] pdf = [(byte)'%', (byte)'P', (byte)'D', (byte)'F'];
        Task<PtResult> Subir(string que, string nombre, byte[] b) => e.Doc(id, (s, v) => s.AdjuntarAnalisisAsync(id, v, "30", que, nombre, b));
        await Bien((s, v) => s.GuardarMetodoAsync(id, v, "30", Fc3));
        Assert.False((await Subir("certificacion", "cert.pdf", pdf)).Ok); // no esta segmentado
        await Bien((s, v) => s.GuardarAnalisisAsync(id, v, "30", "segmentado", "true"));
        Assert.Contains("programa", (await Subir("certificacion", "cert.pdf", [(byte)'M', (byte)'Z', 1])).Mensaje);
        Assert.False((await Subir("certificacion", "cert.exe", pdf)).Ok);
        foreach (var q in new[] { "certificacion", "estados", "hojas" }) { Assert.True((await Subir(q, $"{q}.pdf", pdf)).Ok); }
        Assert.DoesNotContain((await Analisis(e, id)).Analisis.Single().Z.R.Faltas, f => f.Contains("RN-PT-71", StringComparison.Ordinal));
        Assert.True((await Subir("hojas", "hojas.pdf", pdf)).Ok); // corregido, con el mismo nombre
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.Equal([1, 2], await ctx.PtArchivos.Where(a => a.EncargoId == id && a.Campo == "hojas 30").OrderBy(a => a.VersionArchivo).Select(a => a.VersionArchivo).ToListAsync()); }

        // El comparable sin fuente entra, pero el analisis no se completa (RN-PT-65).
        await Bien((s, v) => s.AgregarComparableAsync(id, v, "30", new("Uno", null, "2023: 4,1; 2024: 4,3", null, null)));
        var uno = (await Analisis(e, id)).Analisis.Single().Z.Analisis!.Comparables.Single();
        Assert.Equal(4.2m, uno.Valor);
        Assert.Contains("ya est\u00e1", (await e.Doc(id, (s, v) => s.AgregarComparableAsync(id, v, "30", new(" uno ", "5", null, null, null)))).Mensaje);
        Assert.False((await e.Doc(id, (s, v) => s.CorregirComparableAsync(id, v, uno.Id, new("Uno", "4,2", null, "Base", new DateOnly(2030, 1, 1))))).Ok);
        await Bien((s, v) => s.CorregirComparableAsync(id, v, uno.Id, new("Uno", "4,2", null, "Base", Consultado)));

        // Ni el cliente invitado ni otra empresa lo alcanzan.
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.Null(await e.Como(mario, s => s.AnalisisAsync(id)));
        var otra = await EscenarioAsync("PTI Soportes B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.AnalisisAsync(id)));
        var version = (await e.Ficha(id)).Version;
        Assert.False((await otra.Como(otra.Gerente, s => s.GuardarMetodoAsync(id, version, "30", Fc3))).Ok);
        Assert.False((await e.Como(mario, s => s.AgregarComparableAsync(id, version, "30", new("X", "1", null, null, null)))).Ok);
        await using var ajeno = _fixture.CreateContext(otra.Tenant);
        Assert.Equal((0, 0, 0), (await ajeno.PtAnalisisEconomicos.CountAsync(), await ajeno.PtComparables.CountAsync(), await ajeno.PtConsultasExternas.CountAsync()));
    }

    [Fact]
    public async Task E6_PrestamoFueraDelRango_YOpciones()
    {
        var (e, id) = await ActivoAsync("PTI Prestamo");
        async Task Bien(Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await e.Doc(id, f); Assert.True(r.Ok, r.Mensaje); }
        var op = (await e.Ficha(id)).Operaciones.Single().Id;
        foreach (var (campo, valor) in new[] { ("tipo", "42"), ("principal", "9000000000"), ("tasa", "7,4"), ("saldo", "0"), ("deducible", "SI") }) { await Bien((s, v) => s.GuardarOperacionAsync(id, v, op, campo, valor)); }
        var clave = $"42:{op:N}";
        Assert.Equal(clave, (await Analisis(e, id)).Analisis.Single().Z.Clave);
        Assert.False((await e.Doc(id, (s, v) => s.GuardarMetodoAsync(id, v, clave, Fc3))).Ok);
        foreach (var (campo, valor) in new[] { ("plazo", "36"), ("garantia", "Sin garantia"), ("calificacion", "BB"), ("solvencia", "Buena") }) { await Bien((s, v) => s.GuardarAnalisisAsync(id, v, clave, campo, valor)); }

        // La opcion del ano: sin exigir C-EXT, el archivo entra de una vez.
        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Opciones del analisis"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.False((await e.Par(e.Laura, (s, v) => s.GuardarOpcionesAnalisisAsync(2025, v, new(1)))).Ok);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarOpcionesAnalisisAsync(2025, v, new(8, false)))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Decision de la firma"))).Ok);
        await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025));
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v))).Ok);
        await Bien((s, v) => s.CargarComparablesAsync(id, v, clave, "tasas.xlsx", Busqueda(("A", 4.9), ("B", 5.4), ("C", 5.8), ("D", 6.1), ("E", 6.5), ("F", 6.9), ("G", 7.3)), "Banca simulada", Consultado));
        Assert.Contains("se necesitan 8", string.Join('|', (await Analisis(e, id)).Analisis.Single().Z.R.Faltas));
        await Bien((s, v) => s.AgregarComparableAsync(id, v, clave, new("H", "7,8", null, "Banca simulada", Consultado)));

        var z = (await Analisis(e, id)).Analisis.Single().Z;
        Assert.Equal((5.70m, 7.00m, false, null), (z.R.Rango!.Q1, z.R.Rango.Q3, z.R.Dentro!.Value, z.R.Propuesto));
        Assert.Contains("sustento", (await e.Doc(id, (s, v) => s.ConfirmarAnalisisAsync(id, v, clave, null, null))).Mensaje);
        await Bien((s, v) => s.ConfirmarAnalisisAsync(id, v, clave, null, "Deudor sin garantia real y plazo largo"));
        z = (await Analisis(e, id)).Analisis.Single().Z;
        Assert.Equal((PtAnalisisEstado.Completo, null), (z.R.Estado, z.Analisis!.AjusteMonto));
        await Bien((s, v) => s.GuardarOperacionAsync(id, v, op, "tasa", "7,6")); // cambia lo confirmado
        Assert.Equal(PtAnalisisEstado.Desactualizado, (await Analisis(e, id)).Analisis.Single().Z.R.Estado);
    }

    [Fact]
    public async Task E6_EgresosConJurisdiccionNoCooperante()
    {
        var (e, id) = await ActivoAsync("PTI JNC");
        var vin = (await e.Ficha(id)).Vinculados.Single().Id;
        var j = (await Analisis(e, id)).Jnc;
        if (j.Count == 0)
        {
            Assert.False((await e.Doc(id, (s, v) => s.GuardarJncAsync(id, v, vin, "funciones", "x"))).Ok);
            string pais;
            await using (var ctx = _fixture.CreateContext(e.Tenant)) { pais = await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).SelectMany(p => p.Jurisdicciones).Where(j => j.Nombre != "Bahamas").Select(j => j.Nombre).FirstAsync(); }
            Assert.True((await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vin, "pais", pais))).Ok);
        }
        Assert.Equal(5, (await Analisis(e, id)).Jnc.Single().Faltas.Count);
        foreach (var campo in new[] { "funciones", "activos", "riesgos", "costos" }) { Assert.True((await e.Doc(id, (s, v) => s.GuardarJncAsync(id, v, vin, campo, "Descrito"))).Ok); }
        Assert.True((await e.Doc(id, (s, v) => s.AdjuntarAnalisisAsync(id, v, vin.ToString(), "jnc", "soporte.pdf", [1, 2, 3]))).Ok);
        Assert.Empty((await Analisis(e, id)).Jnc.Single().Faltas);
    }
}
