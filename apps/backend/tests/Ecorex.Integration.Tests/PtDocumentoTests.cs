using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Biblioteca metodologica e informe local: borrador, marcas, aprobacion y verificacion cruzada.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static async Task<PtDocumentoDto> Documento(Escenario e, Guid id) => (await e.Como(e.Diego, s => s.DocumentoAsync(id)))!;
    private static async Task<PtSeccionDto> Seccion(Escenario e, Guid id, string codigo) => (await Documento(e, id)).Secciones.Single(s => s.Nodo.Codigo == codigo);

    private static async Task<PtResult> EnSeccion(Escenario e, Guid id, string codigo, Func<IPtEncargosService, long, Task<PtResult>> f)
    {
        var v = (await Seccion(e, id, codigo)).Version;
        return await e.Como(e.Diego, s => f(s, v));
    }

    /// <summary>Formularios aceptados con C-ARR, matriz confirmada y todos los analisis completos.</summary>
    private async Task ListoParaDocumentarAsync(Escenario e, Guid id)
    {
        async Task Bien(Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await e.Doc(id, f); Assert.True(r.Ok, r.Mensaje); }
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await AceptarTodosAsync(e, id, mario);
        var arr = await ArrAsync(e, id, e.Sofia);
        Assert.True(arr.Ok, arr.Mensaje);
        foreach (var o in (await e.Ficha(id)).Operaciones.Where(o => PtSujecion.Tipo(o.Tipo)!.Naturaleza == PtNaturaleza.Egreso && o.Deducible is null)) { await Bien((s, v) => s.GuardarOperacionAsync(id, v, o.Id, "deducible", "SI")); }
        Assert.Equal([], (await e.Ficha(id)).Alertas.Where(a => a.Alta).Select(a => $"{a.Codigo} {a.Texto}"));
        foreach (var j in (await Analisis(e, id)).Jnc)
        {
            foreach (var campo in new[] { "funciones", "activos", "riesgos", "costos" }) { await Bien((s, v) => s.GuardarJncAsync(id, v, j.VinculadoId, campo, "Descrito")); }
            await Bien((s, v) => s.AdjuntarAnalisisAsync(id, v, j.VinculadoId.ToString(), "jnc", "soporte.pdf", [1, 2, 3]));
        }
        await ConfirmadaAsync(e, id);
        foreach (var z in (await Analisis(e, id)).Analisis.Select(a => a.Z))
        {
            if (z.EsPrestamo) { foreach (var (campo, valor) in new[] { ("plazo", "36"), ("garantia", "Sin garantia"), ("calificacion", "BB"), ("solvencia", "Buena") }) { await Bien((s, v) => s.GuardarAnalisisAsync(id, v, z.Clave, campo, valor)); } }
            else
            {
                await Bien((s, v) => s.GuardarMetodoAsync(id, v, z.Clave, Fc3));
                await Bien((s, v) => s.GuardarAnalisisAsync(id, v, z.Clave, "costos", "4563000000"));
            }
            foreach (var (nombre, valor) in new[] { ("Uno", "1"), ("Dos", "9"), ("Tres", "10") }) { await Bien((s, v) => s.AgregarComparableAsync(id, v, z.Clave, new(nombre, valor, null, "Base simulada", Consultado))); }
        }
        if ((await e.Ficha(id)).Bitacora.Count > 0) { await ConfirmadaSiHaceFalta(e, id); }
        foreach (var a in (await Analisis(e, id)).Analisis.Where(a => !a.Z.R.Completo)) { await Bien((s, v) => s.ConfirmarAnalisisAsync(id, v, a.Z.Clave, a.Z.R.Propuesto?.ToString("0", System.Globalization.CultureInfo.InvariantCulture), null)); }
        Assert.Equal([], (await Analisis(e, id)).Analisis.SelectMany(a => a.Z.R.Faltas));
    }

    private static async Task ConfirmadaSiHaceFalta(Escenario e, Guid id) { if ((await Declaracion(e, id))!.ConfirmadaEn is null) { await ConfirmadaAsync(e, id); } }

    [Fact]
    public async Task E7_ElInformeLocal_DelBorradorAlCandidato()
    {
        var (e, id) = await ActivoAsync("PTJ Documento");
        async Task Bien(string codigo, Func<IPtEncargosService, long, Task<PtResult>> f) { var r = await EnSeccion(e, id, codigo, f); Assert.True(r.Ok, $"{codigo}: {r.Mensaje}"); }

        // Sin insumos aceptados no se redacta nada (RN-PT-85).
        var d = await Documento(e, id);
        Assert.Equal((PtDocumentoEstado.EnConstruccion, 1, true, 0, 11), (d.Estado, d.Biblioteca, d.Anclada, d.Avance, d.Secciones.Count));
        Assert.Contains("RN-PT-85", (await e.Como(e.Diego, s => s.RedactarAsync(id, "RE", 0))).Mensaje);
        Assert.False((await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0))).Ok);
        Assert.Null(await e.Como(e.Diego, s => s.DocumentoWordAsync(id)));

        await ListoParaDocumentarAsync(e, id);
        Assert.False((await e.Como(e.Sofia, s => s.RedactarAsync(id, null, 0))).Ok); // el socio no escribe
        var r = await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0));
        Assert.True(r.Ok, r.Mensaje);
        d = await Documento(e, id);
        Assert.All(d.Secciones, s => Assert.Equal((PtSeccionEstado.Borrador, false, 0), (s.Estado, s.Desactualizada, s.Residuos.Count)));
        Assert.All(d.Secciones, s => Assert.DoesNotMatch(@"\{\w+\}", s.Texto));

        // Un borrador no se aprueba; aceptado, tampoco mientras tenga marcas (RN-PT-82 y 84).
        Assert.Contains("RN-PT-84", (await EnSeccion(e, id, "2.5", (s, v) => s.AprobarSeccionAsync(id, "2.5", v))).Mensaje);
        await Bien("2.5", (s, v) => s.AceptarSeccionAsync(id, "2.5", v));
        Assert.Contains("RN-PT-82", (await EnSeccion(e, id, "2.5", (s, v) => s.AprobarSeccionAsync(id, "2.5", v))).Mensaje);
        Assert.Contains("soporte", (await EnSeccion(e, id, "2.5", (s, v) => s.ValidarMarcaAsync(id, "2.5", v, 0, "Dato", null))).Mensaje);
        Assert.False((await EnSeccion(e, id, "2.5", (s, v) => s.ValidarMarcaAsync(id, "2.5", v, 0, " ", d.Soportes[0].Id))).Ok);

        // Dos personas en la misma seccion: la segunda no pisa a la primera.
        var vieja = await Seccion(e, id, "1");
        await Bien("1", (s, v) => s.EditarSeccionAsync(id, "1", v, vieja.Texto + "\n\nParrafo de Diego."));
        Assert.Contains("Nada se pis", (await e.Como(e.Gerente, s => s.EditarSeccionAsync(id, "1", vieja.Version, "Texto de otra persona"))).Mensaje);
        Assert.Contains("Parrafo de Diego", (await Seccion(e, id, "1")).Texto);

        // Un codigo de pregunta es residuo: no se aprueba hasta retirarlo (RN-PT-88).
        await Bien("4", (s, v) => s.EditarSeccionAsync(id, "4", v, vieja.Texto + " (F1.12)"));
        Assert.Single((await Seccion(e, id, "4")).Residuos);
        Assert.True((await e.Como(e.Diego, s => s.QuitarResiduosAsync(id))).Ok);
        Assert.Empty((await Seccion(e, id, "4")).Residuos);

        // Lo que se borro del 4 (la conclusion) lo encuentra el cotejo (RN-PT-87) cuando exista ajuste; se restaura con el borrador original.
        var conclusion = (await Seccion(e, id, "4")).Historial.Single(h => h.Numero == 1).Texto;
        await Bien("4", (s, v) => s.EditarSeccionAsync(id, "4", v, conclusion));

        foreach (var codigo in d.Secciones.Select(s => s.Nodo.Codigo))
        {
            while ((await Seccion(e, id, codigo)).Marcas.Count > 0) { await Bien(codigo, (s, v) => s.ValidarMarcaAsync(id, codigo, v, 0, "Dato validado.", d.Soportes[0].Id)); }
            if ((await Seccion(e, id, codigo)).Estado == PtSeccionEstado.Borrador) { await Bien(codigo, (s, v) => s.AceptarSeccionAsync(id, codigo, v)); }
            await Bien(codigo, (s, v) => s.AprobarSeccionAsync(id, codigo, v));
        }
        d = await Documento(e, id);
        Assert.Equal([], d.Faltas);
        Assert.Equal((PtDocumentoEstado.ListoParaVerificar, 100), (d.Estado, d.Avance));
        r = await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id));
        Assert.True(r.Ok, r.Mensaje);
        d = await Documento(e, id);
        Assert.Equal((PtDocumentoEstado.Candidato, "Diego"), (d.Estado, d.VerificadoPor));

        // Con marca de agua mientras no se emita (RN-PT-89).
        await using (var w = (await e.Como(e.Diego, s => s.DocumentoWordAsync(id)))!.Content) { Assert.True(w.Length > 5000); }

        // El 3.10 sin la mediana no coincide con la declaracion.
        var rango = await Seccion(e, id, "3.10");
        await Bien("3.10", (s, v) => s.EditarSeccionAsync(id, "3.10", v, "Texto sin cifras."));
        await Bien("3.10", (s, v) => s.AprobarSeccionAsync(id, "3.10", v));
        Assert.Contains("RN-PT-87", (await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id))).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("con diferencias", StringComparison.Ordinal));
        await Bien("3.10", (s, v) => s.EditarSeccionAsync(id, "3.10", v, rango.Texto));
        await Bien("3.10", (s, v) => s.AprobarSeccionAsync(id, "3.10", v));
        Assert.True((await e.Como(e.Diego, s => s.VerificarDocumentoAsync(id))).Ok);

        // Cambia un dato: lo que lo usa queda desactualizado y el documento deja de ser Candidato (RN-PT-81).
        var clave = (await Analisis(e, id)).Analisis.First(a => !a.Z.EsPrestamo).Z;
        Assert.True((await e.Doc(id, (s, v) => s.DecidirComparableAsync(id, v, clave.Analisis!.Comparables.First().Id, false, "Tiene otra funcion"))).Ok);
        d = await Documento(e, id);
        Assert.Equal(PtDocumentoEstado.EnConstruccion, d.Estado);
        Assert.True(d.Secciones.Single(s => s.Nodo.Codigo == "3.10").Desactualizada);
        Assert.False(d.Secciones.Single(s => s.Nodo.Codigo == "2.1").Desactualizada);

        // Ni el cliente ni otra empresa lo alcanzan (RN-PT-95).
        var luisa = await ClienteAsync(e, id, "Luisa", PtAccesoRol.Administrador);
        Assert.Null(await e.Como(luisa, s => s.DocumentoAsync(id)));
        Assert.Null(await e.Como(luisa, s => s.DocumentoWordAsync(id)));
        Assert.Null(await e.Como(luisa, s => s.BibliotecaAsync()));
        Assert.False((await e.Como(luisa, s => s.EditarSeccionAsync(id, "1", 1, "x"))).Ok);
        var otra = await EscenarioAsync("PTJ Documento B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.DocumentoAsync(id)));
        await using var ajeno = _fixture.CreateContext(otra.Tenant);
        Assert.Equal((0, 0), (await ajeno.PtDocumentoSecciones.CountAsync(), await ajeno.PtDocumentoTextos.CountAsync()));
    }

    [Fact]
    public async Task E7_LaBiblioteca_SeVersionaYSeAnclaAlActivar()
    {
        var (e, activo) = await ActivoAsync("PTJ Biblioteca");
        var nodo = PtBiblioteca.Base.Single(n => n.Codigo == "2.8");
        Assert.False((await e.Como(e.Gerente, s => s.PrepararSeccionAsync(nodo with { Peso = 5 }, false))).Ok);
        Assert.Contains("RN-PT-90", (await e.Como(e.Laura, s => s.PrepararSeccionAsync(nodo with { Numerales = [] }, false))).Mensaje);
        Assert.False((await e.Como(e.Laura, s => s.PrepararSeccionAsync(nodo, true))).Ok); // ya existe
        Assert.True((await e.Como(e.Laura, s => s.PrepararSeccionAsync(nodo with { Codigo = "2.9", Titulo = "Riesgo pais" }, true))).Ok);
        Assert.Contains("Ya hay una versi", (await e.Como(e.Laura, s => s.PrepararSeccionAsync(nodo with { Peso = 5 }, false))).Mensaje);
        Assert.False((await e.Como(e.Laura, s => s.DecidirBibliotecaAsync(2, true, null))).Ok);
        Assert.False((await e.Como(e.Sofia, s => s.DecidirBibliotecaAsync(2, false, " "))).Ok);
        Assert.True((await e.Como(e.Sofia, s => s.DecidirBibliotecaAsync(2, false, "Falta la norma"))).Ok);
        Assert.Equal(1, (await e.Como(e.Laura, s => s.BibliotecaAsync()))!.Vigente);
        Assert.True((await e.Como(e.Laura, s => s.PrepararSeccionAsync(nodo with { Codigo = "2.9", Titulo = "Riesgo pais" }, true))).Ok);
        Assert.True((await e.Como(e.Sofia, s => s.DecidirBibliotecaAsync(3, true, null))).Ok);
        Assert.False((await e.Como(e.Sofia, s => s.DecidirBibliotecaAsync(3, true, null))).Ok); // ya se decidio
        var b = (await e.Como(e.Laura, s => s.BibliotecaAsync()))!;
        Assert.Equal((3, 12, 3), (b.Vigente, b.Nodos.Count, b.Nodos.Single(n => n.Codigo == "2.9").Desde));

        // El activo sigue con la suya; el que se activa ahora usa la nueva (RN-PT-04).
        var nuevo = await e.CrearAsync(Nuevo("900555444"));
        Assert.False((await Documento(e, nuevo)).Anclada);
        Assert.True((await e.Ger(nuevo, (s, v) => s.ActivarAsync(nuevo, v, new DateOnly(2026, 7, 31)))).Ok);
        Assert.Equal((1, 11), ((await Documento(e, activo)).Biblioteca, (await Documento(e, activo)).Secciones.Count));
        Assert.Equal((3, 12), ((await Documento(e, nuevo)).Biblioteca, (await Documento(e, nuevo)).Secciones.Count));
    }
}
