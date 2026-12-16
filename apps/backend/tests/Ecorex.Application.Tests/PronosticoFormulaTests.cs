using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Formulas con condiciones y campos calculados de la tabla (ADR-0234, caso CU-17).</summary>
public sealed class PronosticoFormulaTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 11);

    private sealed class Fila : IFormulaDatos
    {
        public Dictionary<string, object?> V { get; } = new()
        {
            ["a"] = 10d,
            ["b"] = 4d,
            ["cero"] = 0d,
            ["vacio"] = null,
            ["nombre"] = "Filtro de Aceite",
            ["si"] = true,
            ["fecha"] = new DateOnly(2026, 12, 1)
        };
        public object? Valor(string campo) => V.GetValueOrDefault(campo);
        public FormulaColumna Columna(string campo) => new([10, 30, 20, 20]);
        public DateOnly Hoy => PronosticoFormulaTests.Hoy;
    }

    private static object? Da(string f)
    {
        var l = PronosticoFormula.Leer(f);
        Assert.True(l.Nodo is not null, l.Error);
        return PronosticoFormula.Evaluar(l.Nodo!, new Fila());
    }

    [Theory]
    [InlineData("{a} + {b} * 2", 18d)]
    [InlineData("({a} + {b}) * 2", 28d)]
    [InlineData("-{a} + 1", -9d)]
    [InlineData("--3", 3d)]
    [InlineData("10 / 4", 2.5)]
    [InlineData("{vacio} + 1", 1d)]
    [InlineData("SUM({a}; {b}; 1)", 15d)]
    [InlineData("min({a}, {b}) + Max(1,2) + ABS(-3)", 9d)]
    [InlineData("ROUND(2.345, 2)", 2.35)]
    [InlineData("REDONDEAR(-2.5, 0)", -3d)]
    [InlineData("TOTAL({a})", 80d)]
    [InlineData("PROMEDIO({a})", 20d)]
    [InlineData("PUESTO({a})", 4d)]
    [InlineData("DIAS({fecha}, HOY())", 10d)]
    [InlineData("SI({a} > 5, \"Pedir\", \"Esperar\")", "Pedir")]
    [InlineData("SI({a} > 5 Y {b} > 5, 1, 2)", 2d)]
    [InlineData("SI({a} > 5 O {b} > 5 Y {cero} > 1, 1, 2)", 1d)] // Y manda sobre O
    [InlineData("SI({a} \u2265 10, 1, 2)", 1d)]
    [InlineData("SEGUN({a} < 5, \"poco\", {a} < 20, \"medio\", \"mucho\")", "medio")]
    [InlineData("IF(AND({a} > 1, NOT({si})), 1, 2)", 2d)]
    [InlineData("SI({nombre} = \"filtro de aceite\", 1, 2)", 1d)]
    [InlineData("SI(CONTIENE({nombre}, \"ACEITE\"), 1, 2)", 1d)]
    [InlineData("SI(VACIO({vacio}), 1, 2)", 1d)]
    [InlineData("SI(ENTRE({a}, 10, 20), 1, 2)", 1d)]
    [InlineData("SI({fecha} < FECHA(\"2026-12-31\"), 1, 2)", 1d)]
    [InlineData("SI({cero} = 0, 0, {a} / {cero})", 0d)] // solo calcula lo que hace falta
    public void Calcula(string formula, object esperado) => Assert.Equal(esperado, Da(formula));

    [Theory]
    [InlineData("{a} / {cero}")]
    [InlineData("1 + {a} / 0")]
    [InlineData("SI({a} / 0 > 1, 1, 2)")]
    [InlineData("DIAS({vacio}, HOY())")]
    [InlineData("{vacio}")]
    public void Lo_que_no_se_puede_calcular_queda_vacio(string formula) => Assert.Null(Da(formula));

    [Theory]
    [InlineData("", "Escribe la f")]
    [InlineData("{a} +", "Falta un valor")]
    [InlineData("({a}", "Falta cerrar el par")]
    [InlineData("{a", "Falta cerrar la llave")]
    [InlineData("\"hola", "comillas")]
    [InlineData("BORRAR({a})", "No existe la funci")]
    [InlineData("hola", "no se reconoce")]
    [InlineData("SI({a} > 1, 2)", "Se escribe as")]
    [InlineData("SEGUN({a} > 1, 2, {b} > 1, 3)", "dem\u00e1s casos")]
    [InlineData("1 < {a} < 5", "de a dos")]
    [InlineData("1.2.3", "no es un n\u00famero")]
    [InlineData("{a} {b}", "Sobra")]
    public void El_error_se_entiende(string formula, string parte) => Assert.Contains(parte, PronosticoFormula.Leer(formula).Error);

    /// <summary>Una formula hecha para tumbar el servidor: la pila no se puede agotar.</summary>
    [Fact]
    public void Una_formula_muy_anidada_o_muy_larga_no_tumba_nada()
    {
        Assert.Contains("par\u00e9ntesis", PronosticoFormula.Leer(new string('(', 1900)).Error);
        Assert.Contains("larga", PronosticoFormula.Leer(new string('1', 5000)).Error);
        Assert.Contains("Falta un valor", PronosticoFormula.Leer(new string('-', 1900)).Error);
        Assert.Equal(950d, Da(string.Join('+', Enumerable.Repeat("1", 950))));
        Assert.Equal(950d, Da("0" + string.Concat(Enumerable.Repeat("+1", 950))));
    }

    [Theory]
    [InlineData("{a} + {nombre}", "No se puede calcular con un texto")]
    [InlineData("{a} = {nombre}", "comparando un n")]
    [InlineData("SI({a}, 1, 2)", "SI necesita una condici")]
    [InlineData("SI({si}, 1, \"dos\")", "mismo tipo")]
    [InlineData("{nombre} > \"a\"", "solo se usa")]
    [InlineData("{fecha} - {fecha}", "usa DIAS")]
    [InlineData("TOTAL({a} + 1)", "un solo campo")]
    [InlineData("FECHA(\"31/12/2026\")", "La fecha se escribe")]
    public void Mezclar_tipos_se_explica(string formula, string parte)
    {
        var (tipo, error) = PronosticoFormula.Tipo(PronosticoFormula.Leer(formula).Nodo!, k => k switch { "nombre" => FormulaTipo.Texto, "si" => FormulaTipo.Condicion, "fecha" => FormulaTipo.Fecha, _ => FormulaTipo.Numero });
        Assert.Null(tipo);
        Assert.Contains(parte, error);
    }

    [Theory]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1234.56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("$ 1.500.000", 1500000)]
    [InlineData("12,5", 12.5)]
    [InlineData("-3", -3)]
    [InlineData("nada", 0)]
    public void Un_numero_escrito_por_una_persona(string texto, double n) => Assert.Equal(n, PronosticoFormula.Numero(texto));

    // ---- Campos ----

    private static readonly CampoBase[] Sistema = [new("articulo", "Art", FormulaTipo.Texto), new("venta", "Venta", FormulaTipo.Numero)];

    private static PronosticoCampo Calc(string clave, string formula) => new() { Clave = clave, Nombre = clave, Formula = formula };

    [Fact]
    public void Un_calculo_puede_usar_otro_pero_no_a_si_mismo()
    {
        PronosticoCampo[] c = [Calc("doble", "{venta} * 2"), Calc("cuadruple", "{doble} * 2"), Calc("parte", "ROUND({cuadruple} / TOTAL({cuadruple}) * 100, 0)")];
        Assert.All(c, x => Assert.Null(PronosticoCampos.Revisar(x, Sistema, c)));
        double[] ventas = [10, 30, 60];
        var v = PronosticoCampos.Calcular(3, (k, i) => k == "venta" ? ventas[i] : null, c, Hoy);
        Assert.Equal([40d, 120d, 240d], v["cuadruple"]);
        Assert.Equal([10d, 30d, 60d], v["parte"]);

        PronosticoCampo[] vuelta = [Calc("x", "{y} + 1"), Calc("y", "{x} + 1")];
        Assert.Contains("a s\u00ed mismo", PronosticoCampos.Revisar(vuelta[0], Sistema, vuelta));
        Assert.Contains("a s\u00ed mismo", PronosticoCampos.Revisar(Calc("z", "{z}"), Sistema, [Calc("z", "{z}")]));
        Assert.Single(PronosticoCampos.Calcular(1, (_, _) => null, vuelta, Hoy)["y"]); // y si llegara a guardarse, no se cuelga
        Assert.Contains("No existe el campo", PronosticoCampos.Revisar(Calc("w", "{nada}"), Sistema, c));
    }

    [Fact]
    public void Las_condiciones_armadas_con_listas_dan_la_formula()
    {
        var c = new PronosticoCampo
        {
            Clave = "hacer",
            Nombre = "Que hacer",
            PorCondiciones = true,
            Casos =
            [
                new() { Mostrar = "Promoci\u00f3n", Color = "rose", Condiciones = [new() { Campo = "venta", Operador = "<", Valor = "1.000,5" }, new() { Campo = "articulo", Operador = "contiene", Valor = "a\"ceite" }] },
                new() { Mostrar = "= {venta} * 2", Alguna = true, Condiciones = [new() { Campo = "venta", Operador = "vacio" }, new() { Campo = "articulo", Operador = "nvacio" }] }
            ],
            Sino = new() { Mostrar = "0" }
        };
        Assert.Equal("SEGUN({venta} < 1000.5 Y CONTIENE({articulo}, \"aceite\"), \"Promoci\u00f3n\", VACIO({venta}) O NO(VACIO({articulo})), {venta} * 2, 0)", PronosticoCampos.ArmarFormula(c, Sistema, [c]));

        c.Casos.RemoveAt(1);
        c.Sino = new() { Mostrar = "Nada", Color = "green" };
        c.Formula = PronosticoCampos.ArmarFormula(c, Sistema, [c]);
        Assert.Null(PronosticoCampos.Revisar(c, Sistema, [c]));
        Assert.Equal(("rose", "green", 0, 1), (PronosticoCampos.Color(c, "Promoci\u00f3n"), PronosticoCampos.Color(c, "Nada"), PronosticoCampos.Orden(c, "Promoci\u00f3n"), PronosticoCampos.Orden(c, "Nada")));

        c.Casos[0].Condiciones[0].Valor = "";
        Assert.Contains("Falta el valor", PronosticoCampos.Revisar(c, Sistema, [c]));
    }

    [Fact]
    public void La_clave_sale_del_nombre_y_no_se_repite()
    {
        Assert.Equal("que_hacer", PronosticoCampos.ClaveNueva(" \u00bfQu\u00e9 hacer? ", []));
        Assert.Equal("que_hacer_3", PronosticoCampos.ClaveNueva("Qu\u00e9 hacer", ["que_hacer", "que_hacer_2"]));
        Assert.Equal("campo", PronosticoCampos.ClaveNueva("???", []));
    }

    [Fact]
    public void Las_columnas_del_sistema_existen_en_la_fila()
    {
        var f = new PronosticoFila { Articulo = "A", Existencias = 5, EnCamino = 1, Alcanza = 9, ProximoMes = 2, Proximos12 = 24, Ultimos12 = 20, Metodo = "mm", Error = 3, Estado = PronosticoSemaforo.Bien, Compra = new(1, 1, 1, 2, 6, 0), Costo = 4, Proveedor = "Norte", Entrega = 15, Meta = 10, Diferencia = 1, Cambio = 2, Uso = 50, Referencia = "A", Empaque = 6, Minimo = 12, Lotes = [new(5, new DateOnly(2027, 1, 1))] };
        Assert.All(PronosticoColumnas.Sistema, c => Assert.NotNull(PronosticoColumnas.Valor(f, c.Clave)));
    }
}
