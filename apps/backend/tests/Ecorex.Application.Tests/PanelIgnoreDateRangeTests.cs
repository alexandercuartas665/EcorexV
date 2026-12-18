using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0251: un tile/KPI con IgnoreDateRange muestra el valor PRESENTE: ignora el daterange del panel pero respeta
/// los demas filtros. Caso AGRO: "Monto en seguimiento" no debe bajar al poner un rango de fecha de creacion.
/// </summary>
public class PanelIgnoreDateRangeTests
{
    private static PanelRow Row(string etapa, string vendedor, decimal monto, string creada, string entrada)
    {
        var r = new PanelRow();
        r["Etapa"] = etapa;
        r["Vendedor"] = vendedor;
        r["MontoCotizacion"] = monto;
        r["Creada"] = DateTimeOffset.Parse(creada, System.Globalization.CultureInfo.InvariantCulture);
        r["ColumnEnteredAt"] = DateTimeOffset.Parse(entrada, System.Globalization.CultureInfo.InvariantCulture);
        return r;
    }

    private static readonly List<PanelRow> Rows =
    [
        Row("Seguimiento", "Jorge", 100m, "2026-12-01T15:00:00Z", "2026-12-02T15:00:00Z"),   // creada DENTRO
        Row("Seguimiento", "Jorge", 300m, "2026-10-01T15:00:00Z", "2026-10-05T15:00:00Z"),   // creada FUERA
        Row("Seguimiento", "Richard", 500m, "2026-09-01T15:00:00Z", "2026-09-03T15:00:00Z"), // creada FUERA
        Row("Cierre", "Jorge", 900m, "2026-12-03T15:00:00Z", "2026-12-04T15:00:00Z"),
    ];

    // Filtro "Fecha" del panel sobre Creada: diciembre.
    private static readonly List<PanelDataEngine.PanelDateRange> Diciembre =
        [new("Creada", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero))];

    private static (List<PanelRow> Filtered, List<PanelRow> NoDate) Panel(IEnumerable<PanelRow> rows)
    {
        // Igual que el renderer: primero los filtros sin fecha, luego el daterange sobre el campo del filtro.
        var noDate = rows.ToList();
        return (PanelDataEngine.ApplyDateRanges(noDate, Diciembre), noDate);
    }

    private static PanelKpi Seguimiento(bool ignorar) => new()
    {
        Label = "Monto en seguimiento",
        Agg = "sum",
        Field = "MontoCotizacion",
        Format = "moneyM",
        When = [new PanelWhere { Field = "Etapa", Op = "eq", Value = "Seguimiento" }],
        IgnoreDateRange = ignorar,
    };

    private static decimal Valor(PanelKpi k, IEnumerable<PanelRow> rows)
    {
        var (filtered, noDate) = Panel(rows);
        return PanelDataEngine.KpiValue(PanelDataEngine.BaseSet(filtered, noDate, Diciembre, k.IgnoreDateRange, k.DateField), k);
    }

    [Fact]
    public void SinLaBandera_SoloCuentaLoCreadoEnElRango()
        => Assert.Equal(100m, Valor(Seguimiento(false), Rows));

    [Fact]
    public void ConLaBandera_MuestraTodoLoQueEstaEnSeguimiento()
        => Assert.Equal(900m, Valor(Seguimiento(true), Rows));

    [Fact]
    public void ConLaBandera_LosDemasFiltrosSiguenAplicando()
    {
        // Filtro Vendedor=Jorge (ya viene aplicado en el conjunto sin fecha, como en ApplyFilters).
        var soloJorge = Rows.Where(r => (string)r["Vendedor"]! == "Jorge");
        Assert.Equal(400m, Valor(Seguimiento(true), soloJorge));
    }

    [Fact]
    public void LaBanderaGanaAunqueNoHayaRangos()
    {
        var noDate = Rows.ToList();
        Assert.Same(noDate, PanelDataEngine.BaseSet(Rows, noDate, [], ignoreDateRange: true, dateField: null));
        Assert.Same(Rows, PanelDataEngine.BaseSet(Rows, noDate, [], ignoreDateRange: false, dateField: "ColumnEnteredAt"));
    }

    [Fact]
    public void PercentOfTotal_NumeradorYDenominadorSinFecha()
    {
        var k = new PanelKpi
        {
            Label = "% seguimiento de Jorge",
            Agg = "percentOfTotal",
            Format = "percent",
            When = [new PanelWhere { Field = "Vendedor", Op = "eq", Value = "Jorge" }],
            DenWhen = [new PanelWhere { Field = "Etapa", Op = "eq", Value = "Seguimiento" }],
            IgnoreDateRange = true,
        };
        // Sin fecha: num = filas de Jorge (3), den = filas en Seguimiento (3) -> 100%. Con fecha seria 2/1.
        Assert.Equal(100m, Valor(k, Rows));
    }

    [Fact]
    public void ElSpecLeeLaBanderaDesdeJson()
    {
        var spec = PanelSpec.FromJson("""
            {"Title":"x","Sources":{"Main":{"Source":"native:taskitem"}},
             "Kpis":[{"Label":"Tareas en seguimiento","Agg":"count","Format":"int","ignoreDateRange":true,
                      "When":[{"Field":"Etapa","Op":"eq","Value":"Seguimiento"}]}],
             "Widgets":[{"Type":"bar","Title":"w","Dim":"Etapa","IgnoreDateRange":true}]}
            """);
        Assert.NotNull(spec);
        Assert.True(spec!.Kpis[0].IgnoreDateRange);
        Assert.True(spec.Widgets[0].IgnoreDateRange);
        Assert.False(PanelSpec.FromJson("""{"Title":"x","Kpis":[{"Label":"a"}]}""")!.Kpis[0].IgnoreDateRange);
    }
}
