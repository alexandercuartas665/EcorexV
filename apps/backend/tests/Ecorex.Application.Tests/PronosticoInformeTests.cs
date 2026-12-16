using System.Text.Json;
using ClosedXML.Excel;
using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>El informe de compra (ADR-0248): las cuentas de cada renglon, el archivo HTML y el Excel.</summary>
public sealed class PronosticoInformeTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 16);

    private static double[] Igual(double v, int n) => [.. Enumerable.Repeat(v, n)];

    /// <summary>Vende 30 al mes, sin error, y el pedido tarda 10 dias.</summary>
    internal static InformeArticulo Art(string codigo, decimal? hay, Func<InformeArticulo, InformeArticulo>? cambio = null)
    {
        var a = new InformeArticulo(codigo, "Producto " + codigo, null, 1000, "A", Igual(30, 24), [new("mez", Igual(30, 12), Igual(30, 6), 0, 0)], "mez", hay, 0, [], [], 10, null, null, false, false, false, 360, null, null, null, null, null, null);
        return cambio is null ? a : cambio(a);
    }

    internal static InformeDatos Datos(int cada, params InformeArticulo[] l) => new("Empresa demo", "Repuestos", Hoy, new(2026, 12, 1), cada, 180, 6,
        new Dictionary<string, string> { ["A"] = "A", ["B"] = "B", ["C"] = "C" }, new Dictionary<string, int> { ["A"] = 95, ["B"] = 90, ["C"] = 85 }, 80, 95, "C", true,
        [new("mez", "Mezcla", "El promedio de los mejores")], l);

    private static InformeLinea Una(int cada, InformeArticulo a, InformeEstado? e = null) => Assert.Single(InformeCompra.Calcular(Datos(cada, a), e));

    [Theory]
    [InlineData("1,1,1,1", "Pareja")]
    [InlineData("1,9,1,9", "Cambiante")]
    [InlineData("0,5,0,5", "De vez en cuando")]
    [InlineData("0,1,0,9", "Irregular")]
    [InlineData("0,0,0,0", "Sin venta")]
    public void Como_se_vende(string mes, string patron)
    {
        var cuatro = mes.Split(',').Select(double.Parse).ToArray();
        Assert.Equal(patron, InformeCompra.Patron([.. Enumerable.Range(0, 24).Select(i => cuatro[i % 4])]));
    }

    [Fact]
    public void Cada_producto_queda_en_su_estado()
    {
        string Estado(decimal? hay, Func<InformeArticulo, InformeArticulo>? c = null) => Una(15, Art("X", hay, c)).Estado;
        Assert.Equal("agotado", Estado(0));
        Assert.Equal("corto", Estado(5));
        Assert.Equal("pedir", Estado(20));  // alcanza para la entrega, no hasta la otra compra
        Assert.Equal("bien", Estado(60));
        Assert.Equal("sobra", Estado(300));
        Assert.Equal("contra", Estado(0, a => a with { Contra = true }));
        Assert.Equal("quieto", Estado(0, a => a with { Vendido12 = 0 }));
        Assert.Equal("sinhay", Estado(null));
        Assert.Equal("sinp", Estado(5, a => a with { Metodos = [] }));
    }

    [Fact]
    public void La_cantidad_respeta_el_minimo_el_empaque_y_lo_que_ya_se_pidio()
    {
        var sola = Una(15, Art("X", 0)).Cantidad; // 25 dias de venta, sin reserva
        Assert.Equal(25, sola);
        Assert.Equal(40, Una(15, Art("X", 0, a => a with { Minimo = 40 })).Cantidad);
        Assert.Equal(48, Una(15, Art("X", 0, a => a with { Minimo = 40, Empaque = 12 })).Cantidad);
        Assert.Equal(0, Una(15, Art("X", 0, a => a with { Pedido = 25, PedidoEl = Hoy })).Cantidad);
        Assert.Equal(0, Una(15, Art("X", 500, a => a with { Minimo = 40 })).Cantidad); // si no hace falta, el minimo no obliga
    }

    [Fact]
    public void Lo_que_mueve_la_persona_manda_y_el_escenario_cambia_la_cuenta()
    {
        InformeEstado E(InformeEscenario? s = null, decimal? mano = null, bool fuera = false) => new(s, mano is { } m ? new Dictionary<string, decimal> { ["X"] = m } : null, fuera ? ["X"] : null);
        Assert.Equal(7, Una(15, Art("X", 0), E(mano: 7)).Cantidad);
        Assert.Equal(0, Una(15, Art("X", 0), E(mano: 7, fuera: true)).Cantidad);
        Assert.Equal(49, Una(15, Art("X", 0), E(new(15, 0, 100))).Cantidad);  // el doble de ventas: 48,4
        Assert.Equal(30, Una(15, Art("X", 0), E(new(15, 5))).Cantidad);       // 5 dias mas de entrega
        Assert.Equal(40, Una(0, Art("X", 0)).Cantidad);                       // cuando haga falta: la entrega y un mes mas
    }

    [Fact]
    public void El_archivo_no_deja_colar_codigo_en_los_nombres()
    {
        const string malo = "</script><img src=x onerror=alert(1)>";
        var html = InformeCompra.Html(Datos(15, Art(malo, 0, a => a with { Nombre = malo, Proveedor = malo })) with { Empresa = malo });
        Assert.DoesNotContain("<img src=x", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@@DATOS@@", html, StringComparison.Ordinal);
        Assert.Equal(1, html.Split("</script>").Length - 1);
        Assert.DoesNotContain("https://", html, StringComparison.Ordinal); // se abre sin internet
    }

    [Fact]
    public void El_excel_trae_el_plan_y_los_totales_calculados()
    {
        var d = Datos(15, Art("A1", 0, a => a with { Minimo = 40, Camino = [new(5, Hoy.AddDays(3), "OC-77")], Viene = 5 }), Art("A2", 300), Art("=SUMA(1)", null, a => a with { Costo = null }));
        using var libro = new XLWorkbook(new MemoryStream(InformeExcel.Generar(d)));
        Assert.Equal(["Resumen", "Plan de compra", "Detalle", "M\u00e9todos", "Ventas", "Por vencer", "En camino", "Reglas"], libro.Worksheets.Select(h => h.Name));
        Assert.Equal((40d, 1d, 40000d), (libro.Worksheet(1).Cell("B5").CachedValue.GetNumber(), libro.Worksheet(1).Cell("B6").CachedValue.GetNumber(), libro.Worksheet(1).Cell("B7").CachedValue.GetNumber()));
        var plan = libro.Worksheet("Plan de compra");
        Assert.Equal("No alcanza", plan.Cell("C2").GetString()); // lo urgente va primero
        Assert.Contains(plan.Column(1).CellsUsed(), c => !c.HasFormula && c.GetString() == "=SUMA(1)"); // un codigo raro no se vuelve formula
        Assert.Equal("OC-77", libro.Worksheet("En camino").Cell("E2").GetString());
        Assert.Equal("Producto A1", libro.Worksheet("Detalle").Cell("B3").CachedValue.GetText());
    }

    [Fact]
    public void Lo_que_manda_la_pantalla_se_entiende()
    {
        var e = JsonSerializer.Deserialize<InformeEstado>("""{"escenario":{"cada":7,"demora":3,"ventas":-10},"mano":{"X":12.5},"fuera":["Y"]}""", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal((new InformeEscenario(7, 3, -10), 12.5m, "Y"), (e.Escenario, e.Mano!["X"], Assert.Single(e.Fuera!)));
    }
}
