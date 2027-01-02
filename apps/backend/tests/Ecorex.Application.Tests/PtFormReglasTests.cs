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

    /// <summary>Opciones de la firma sobre el art. 118-1 y la tasa: el valor inicial es el comportamiento de siempre.</summary>
    [Fact]
    public void Opciones_Certificacion118YTasa()
    {
        var def = PtFormCatalogo.De(PtForm.F4);
        var d = Ejemplo(PtForm.F4);
        d.Remove("cert118");
        PtControl Con(bool siempre, decimal relacion) => PtControl.Base with { Criterio = new PtCriterio { Cert118Siempre = siempre, Relacion118 = relacion } };
        bool Exige(PtControl? x) => PtFormReglas.Validar(def, d, SinBrechas, x).ContainsKey("cert118");
        void Deuda(string q) { d["patrimonioLiq"] = "1000"; d["deudaProm"] = q; }

        Deuda("2000"); // exactamente 2 a 1
        Assert.False(Exige(null));
        Assert.True(Exige(Con(true, 2)));
        Assert.True(Exige(Con(false, 1.5m)));
        Assert.True(PtFormReglas.Avance(def, d, SinBrechas, Con(true, 2)) < 100);
        Deuda("2500");
        Assert.True(Exige(null));
        Assert.Contains("2 a 1", PtFormReglas.Avisos(def, d)["ratio118"]);
        Assert.False(Exige(Con(false, 3)));
        Assert.DoesNotContain("ratio118", PtFormReglas.Avisos(def, d, Con(false, 3)).Keys);
        Assert.False(Exige(Con(true, 2).YaAceptado())); // lo aceptado no se vuelve incompleto
        d["prestamos"] = PtFormCatalogo.No;
        Assert.False(Exige(Con(true, 2)));

        Assert.Equal(default, new PtCriterio { Relacion118 = 2 });
        Assert.Equal(2, default(PtCriterio).Relacion118);
        Assert.Equal(2, default(PtCriterio).Frente(new PtCriterio { Cert118Siempre = true, Relacion118 = 1.5m }).Count());

        IEnumerable<string> Mat(decimal tasa, decimal eeff, PtControl? x) => PtMatrizReglas.Validar([new(2, "42", null, "V", "T-1", 100, 1000, tasa, true, null, null) { Saldo = 900 }], new(eeff, null, null), true, x).Select(a => a.Codigo);
        Assert.Empty(Mat(100, 101, null));
        Assert.Equal(["RN-PT-51", "V2"], Mat(100.5m, 102, null));
        Assert.Empty(Mat(100.5m, 102, PtControl.Base with { TasaAlerta = 200, ToleranciaEeff = 5 }));
        Assert.Contains("RN-PT-51", Mat(40, 100, PtControl.Base with { TasaAlerta = 30 }));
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

    /// <summary>Con cualquier error que impida enviar, el avance no dice 100 %.</summary>
    [Theory]
    [InlineData(PtForm.F1, "nit")]
    [InlineData(PtForm.F4, "patrimonioLiq")]
    [InlineData(PtForm.MAT, "ingresos")]
    public void Avance_UnDatoConErrorNoLlegaACien(PtForm k, string campo)
    {
        var (def, d) = (PtFormCatalogo.De(k), Ejemplo(k));
        Assert.Equal(100, PtFormReglas.Avance(def, d, SinBrechas));
        d[campo] = "abc";
        Assert.Contains(campo, PtFormReglas.Validar(def, d, SinBrechas).Keys);
        Assert.InRange(PtFormReglas.Avance(def, d, SinBrechas), 1, 99);
    }

    [Fact]
    public void F5_ConServicios_PideAlMenosUnaFilaCompleta()
    {
        var def = PtFormCatalogo.De(PtForm.F5);
        var campo = def.Campo("serviciosTabla")!;
        static JsonObject Fila(string servicio, string prestador, string monto) => new() { ["servicio"] = servicio, ["prestador"] = prestador, ["monto"] = monto };
        string? Error(string recibe, PtControl? x, params JsonObject[] filas)
            => PtFormReglas.Validar(def, new JsonObject { ["servicios"] = recibe, ["serviciosTabla"] = new JsonArray(filas) }, new Dictionary<string, PtBrechaEstado>(), x).GetValueOrDefault("serviciosTabla");

        Assert.Equal("Agregue al menos una fila completa: servicio, prestador, monto del a\u00f1o", Error(PtFormCatalogo.Si, null));
        Assert.StartsWith("Agregue al menos una fila", Error(PtFormCatalogo.Si, null, Fila("", "", "")));
        Assert.Equal("Fila 1: falta prestador, monto del a\u00f1o", Error(PtFormCatalogo.Si, null, Fila("Tesoreria", "", "")));
        Assert.Null(Error(PtFormCatalogo.Si, null, Fila("Tesoreria", "Demo", "100"), Fila("", "", ""))); // la fila en blanco no estorba
        Assert.Contains("solo n\u00fameros", Error(PtFormCatalogo.Si, null, Fila("Tesoreria", "Demo", "abc")));
        Assert.Null(Error(PtFormCatalogo.No, null)); // sin servicios no se pide
        Assert.Null(Error(PtFormCatalogo.Si, PtControl.Base.YaAceptado())); // lo aceptado antes no queda incompleto

        // Sin la fila el avance no llega a 100.
        int Avance(params JsonObject[] filas) => PtFormReglas.Avance(def, new JsonObject
        {
            ["servicios"] = "S\u00ed",
            ["serviciosTabla"] = new JsonArray(filas),
            ["pruebaPrestacion"] = "x",
            ["beneficio"] = "x",
            ["noDuplicidad"] = "S\u00ed",
            ["bajoValor"] = "No",
            ["intangibles"] = "No",
        }, new Dictionary<string, PtBrechaEstado>());
        Assert.True(Avance() < 100);
        Assert.True(Avance(Fila("Tesoreria", "", "")) < 100);
        Assert.Equal(100, Avance(Fila("Tesoreria", "Demo", "100")));
        Assert.True(Avance(Fila("Tesoreria", "Demo", "abc")) < 100); // un dato con error no cuenta como completo

        Assert.Equal("Solo n\u00fameros", PtFormReglas.ErrorCelda(campo.Columnas[2], "abc", [], PtControl.Base));
        Assert.Null(PtFormReglas.ErrorCelda(campo.Columnas[2], "", [], PtControl.Base));
        Assert.Null(PtFormReglas.ErrorCelda(campo.Columnas[2], "480.000.000", [], PtControl.Base));
    }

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
        // Con la opcion del ano impide enviar; la tolerancia es para el redondeo y lo ya aceptado no cambia.
        var exige = PtControl.Base with { SumaExigida = true };
        IReadOnlyDictionary<string, string> Con(PtControl x) => PtFormReglas.Validar(PtFormCatalogo.De(PtForm.F1), d, new Dictionary<string, PtBrechaEstado>(), x);
        Assert.Contains("suman 90 %", Con(exige)["ventasCiudad"]);
        Assert.Empty(Con(exige.YaAceptado()));
        // La firma lee la causa: no es un dato que falte.
        string Causa() => PtFormReglas.NoSePuedeAceptar(PtFormCatalogo.De(PtForm.F1), d, Con(exige));
        Assert.Equal("\"Ventas por ciudad (%)\": las participaciones suman 90 %; deben sumar 100 % (RN-PT-46)", Causa());
        var dv = d["dv"]!.DeepClone();
        d["dv"] = null;
        Assert.StartsWith("falta 1 dato obligatorio (", Causa());
        d["dv"] = dv;
        ((JsonObject)((JsonArray)d["ventasCiudad"]!)[0]!)["pct"] = "59,99";
        Assert.Contains("suman 99,99 %", Con(exige)["ventasCiudad"]);
        Assert.Empty(Con(exige with { ToleranciaSuma = 0.01m }));
        d["dv"] = PtCalendario.DigitoVerificacion("999000001") == 1 ? "2" : "1";
        Assert.Contains("DV no corresponde", Errores(PtForm.F1, d)["dv"]);
    }

    [Fact]
    public void AlCliente_NoLeLleganCodigosInternos()
    {
        foreach (var d in PtFormCatalogo.Todos.Select(PtTextoCliente.SinCodigos))
        {
            foreach (var t in d.Campos.Select(c => c.Ayuda).OfType<string>().Append(d.Descripcion))
            {
                Assert.DoesNotMatch(@"RN-|\bV[1-3]\b|\(\)|\( |  ", t);
                Assert.False(char.IsLower(t[0]), t);
            }
        }
        Assert.Equal("Escala sospechosa (x1.000)", PtTextoCliente.SinCodigos("Escala sospechosa (x1.000): RN-PT-51"));
        Assert.Equal("No son deducibles (art. 118-1 ET). Adjunte", PtTextoCliente.SinCodigos("No son deducibles (art. 118-1 ET; RN-PT-73). Adjunte"));
        Assert.Equal("La entidad analizada", PtTextoCliente.SinCodigos("RN-PT-34: la entidad analizada"));
        Assert.Equal("Se compara con la matriz", PtTextoCliente.SinCodigos("V3 lo compara con la matriz (RN-PT-49)"));
        // Ayudas que quedaron instaladas en el constructor con notas de trabajo.
        Assert.Null(PtTextoCliente.Ayuda("Mejora 6.3.2 del requerimiento: base \u00fanica de ingresos"));
        Assert.Equal("La exige cuando pasa de 2 a 1", PtTextoCliente.Ayuda("La exige cuando pasa de 2 a 1 [Verificar con asesor en qu\u00e9 casos aplica]"));
        Assert.Null(PtTextoCliente.Ayuda(null));
        Assert.EndsWith("macros, v\u00ednculos externos y hojas ocultas", PtTextoCliente.Ayuda(PtFormCatalogo.De(PtForm.MAT).Campo("anexos")!.Ayuda));
    }

    [Fact]
    public void AlCliente_ElArchivoVaSinReferenciaNiHuella()
    {
        var a = new PtArchivoDto(Guid.NewGuid(), "RI-01", 2, "matriz.xlsx", 18614, new string('a', 64), "Mario", DateTimeOffset.UnixEpoch);
        Assert.Equal("Versi\u00f3n 2 \u00b7 18 KB \u00b7 15/07/2026", PtFormTextos.Archivo(a, "15/07/2026", cliente: true));
        Assert.Equal("RI-01 \u00b7 v2 \u00b7 18 KB \u00b7 SHA-256 aaaaaaaa\u2026", PtFormTextos.Archivo(a, "15/07/2026", cliente: false));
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
