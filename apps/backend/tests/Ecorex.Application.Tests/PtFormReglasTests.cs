using System.Text.Json.Nodes;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0269: validacion y calculos de los formularios de captura.</summary>
public sealed class PtFormReglasTests
{
    private static readonly PtFormContexto X = new("Cliente Ficticio S.A.S.", "999000001", "Pruebas", "a@cliente.test", true, "Grupo Demo (Panam\u00e1)", ["30", "33", "42", "54"], 1, 4_700_000_000m, 9_000_000_000m, 0, 49_799m, 81_000_000m);
    private static readonly Dictionary<string, PtBrechaEstado> SinBrechas = [];

    private static JsonObject Ejemplo(PtForm k) => PtEjemplos.Datos(PtFormCatalogo.De(k), X);
    private static IReadOnlyDictionary<string, string> Errores(PtForm k, JsonObject d) => PtFormReglas.Validar(PtFormCatalogo.De(k), d, SinBrechas);

    [Theory]
    [InlineData(PtForm.F1)]
    [InlineData(PtForm.F2)]
    [InlineData(PtForm.F3)]
    [InlineData(PtForm.F4)]
    [InlineData(PtForm.F5)]
    [InlineData(PtForm.F6)]
    [InlineData(PtForm.MAT)]
    public void ElEjemploPasaTodasLasValidaciones(PtForm k)
    {
        Assert.Empty(Errores(k, Ejemplo(k)));
        Assert.Equal(100, PtFormReglas.Avance(PtFormCatalogo.De(k), Ejemplo(k), SinBrechas));
        Assert.True(PtFormReglas.Propios(PtFormCatalogo.De(k), Ejemplo(k)) > 0);
        // RN-PT-40: lo que trae el sistema no cuenta como diligenciado.
        Assert.Equal(0, PtFormReglas.Propios(PtFormCatalogo.De(k), PtFormReglas.Datos(PtFormCatalogo.De(k), null, X)));
    }

    [Fact]
    public void Matriz_ResumenDelManual()
    {
        var d = Ejemplo(PtForm.F2);
        var r = PtFormReglas.Resumen(d);
        Assert.Equal((27, 8.7m, 5.9m, "Inventario y producto", 0), (r.N, r.Inherente, r.Residual, r.Familia, r.Incompletos));
        ((JsonObject)((JsonObject)d["matriz"]!)["MER1"]!)["prob"] = "";
        Assert.Contains("1 riesgo(s)", Errores(PtForm.F2, d)["matriz"]);
    }

    /// <summary>El F2 llega al 100 % solo con cada riesgo calificado o marcado "No" (decision del 2026-12-28).</summary>
    [Fact]
    public void Riesgos_AvanceSoloCompletoConTodosRespondidos()
    {
        var def = PtFormCatalogo.De(PtForm.F2);
        var d = Ejemplo(PtForm.F2);
        var m = (JsonObject)d["matriz"]!;
        int Avance() => PtFormReglas.Avance(def, d, SinBrechas);

        m.Remove("MER1");
        Assert.Equal(98, Avance()); // 39 de 40
        Assert.Contains("1 de 40", Errores(PtForm.F2, d)["matriz"]);
        m["MER1"] = new JsonObject { ["aplica"] = PtFormCatalogo.Si, ["prob"] = "3" };
        Assert.Equal(98, Avance()); // sin impacto no esta calificado
        m["MER1"] = new JsonObject { ["aplica"] = PtFormCatalogo.No };
        Assert.Equal(100, Avance());
        Assert.Empty(Errores(PtForm.F2, d));

        d["matriz"] = new JsonObject { ["MER1"] = new JsonObject { ["aplica"] = PtFormCatalogo.Si, ["prob"] = "3", ["imp"] = "2" } };
        Assert.Equal(3, Avance()); // la regla anterior daba 100
        Assert.Contains("39 de 40", Errores(PtForm.F2, d)["matriz"]);
        Assert.Contains("Faltan 39 riesgos por responder", PtFormReglas.NoSePuedeEnviar(def, d, Errores(PtForm.F2, d)));
    }

    /// <summary>Las notas internas entre corchetes no van en lo que lee el cliente.</summary>
    [Fact]
    public void Catalogo_SinNotasInternas()
    {
        var textos = Enum.GetValues<PtForm>().Select(PtFormCatalogo.De).SelectMany(f => new[] { f.Titulo, f.Descripcion }
            .Concat(f.Secciones.Select(s => s.Nombre)).Concat(f.Campos.SelectMany(c => new[] { c.Nombre, c.Ayuda }))).OfType<string>();
        Assert.DoesNotContain(textos, t => t.Contains('[') || t.Contains("PROPUESTA") || t.Contains("requerimiento"));
    }

    [Theory]
    [InlineData(true, null, false, false)]
    [InlineData(true, " ", false, false)]
    [InlineData(true, "prueba@ejemplo.test", false, true)]
    [InlineData(false, "prueba@ejemplo.test", false, false)]
    [InlineData(true, null, true, true)]
    public void Correos_FueraDeProduccionSoloSalenConDireccionDePrueba(bool enviar, string? prueba, bool produccion, bool sale)
        => Assert.Equal(sale, PtCorreoOpciones.De(enviar, prueba, produccion).Enviar);

    [Fact]
    public void Tasas_Sumas_YDigito()
    {
        var d = Ejemplo(PtForm.F4);
        d["tasaRef"] = "6800";
        Assert.Contains("RN-PT-51", Errores(PtForm.F4, d)["tasaRef"]);
        d = Ejemplo(PtForm.F1);
        ((JsonObject)((JsonArray)d["ventasCiudad"]!)[0]!)["pct"] = "50";
        Assert.Empty(Errores(PtForm.F1, d)); // avisa, no impide enviar
        Assert.Contains("suman 90 %", PtFormReglas.Avisos(PtFormCatalogo.De(PtForm.F1), d)["ventasCiudad"]);
        d["dv"] = PtCalendario.DigitoVerificacion("999000001") == 1 ? "2" : "1";
        Assert.Contains("DV no corresponde", Errores(PtForm.F1, d)["dv"]);
    }

    [Fact]
    public void Brecha_SoloCuentaMientrasNoSeRechace()
    {
        var def = PtFormCatalogo.De(PtForm.MAT);
        var d = Ejemplo(PtForm.MAT);
        d["contratos"] = "";
        Assert.Equal("Obligatorio", Errores(PtForm.MAT, d)["contratos"]);
        Assert.Empty(PtFormReglas.Validar(def, d, new Dictionary<string, PtBrechaEstado> { ["contratos"] = PtBrechaEstado.Propuesta }));
        Assert.Contains("no admiti\u00f3", PtFormReglas.Validar(def, d, new Dictionary<string, PtBrechaEstado> { ["contratos"] = PtBrechaEstado.Rechazada })["contratos"]);
    }

    [Fact]
    public void Normalizar_RechazaLoQueNoEsDelCampo()
    {
        var lista = PtFormCatalogo.Todos.SelectMany(f => f.Campos).First(c => c.Tipo == PtCampoTipo.Lista);
        Assert.NotNull(PtFormReglas.Normalizar(lista, "Inventada").Error);
        Assert.Null(PtFormReglas.Normalizar(lista, lista.Opciones[0]).Error);
        var tabla = PtFormCatalogo.De(PtForm.F1).Campo("ventasCiudad")!;
        Assert.NotNull(PtFormReglas.Normalizar(tabla, "texto").Error);
        var fila = (JsonObject)((JsonArray)PtFormReglas.Normalizar(tabla, new JsonArray(new JsonObject { ["ciudad"] = " Cali ", ["otra"] = "x" })).Valor!)[0]!;
        Assert.Equal("Cali", fila["ciudad"]!.GetValue<string>());
        Assert.False(fila.ContainsKey("otra"));
        Assert.NotNull(PtFormReglas.Normalizar(PtFormCatalogo.De(PtForm.F2).Campo("matriz")!, new JsonObject { ["MER1"] = new JsonObject { ["aplica"] = PtFormCatalogo.Si, ["prob"] = "9" } }).Error);
        Assert.NotNull(PtFormReglas.Normalizar(PtFormCatalogo.De(PtForm.MAT).Campo("eeff")!, "archivo-de-otro").Error);
    }
}
