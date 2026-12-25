using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0260: WhenNot quita las filas que cumplen TODAS sus condiciones (NOT(A y B)). Caso AGRO: las archivadas a mano
/// en Seguimiento no deben contar, pero las archivadas de Cierre si.
/// </summary>
public class PanelWhenNotTests
{
    private static DateTimeOffset F(string s) => DateTimeOffset.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    private static PanelRow Row(string id, string etapa, bool archivada, decimal monto, string creada, string entrada) => new()
    {
        ["Id"] = id,
        ["Etapa"] = etapa,
        ["IsArchived"] = archivada, // booleano real, como lo entrega native:taskitem
        ["Monto"] = monto,
        ["Creada"] = F(creada),
        ["ColumnEnteredAt"] = F(entrada),
    };

    private static readonly List<PanelRow> Rows =
    [
        Row("seg-activa", "Seguimiento", false, 100m, "2026-12-01T15:00:00Z", "2026-12-02T15:00:00Z"),
        Row("seg-archivada", "Seguimiento", true, 200m, "2026-12-01T15:00:00Z", "2026-12-02T15:00:00Z"),
        Row("seg-activa-vieja", "Seguimiento", false, 400m, "2026-09-01T15:00:00Z", "2026-12-05T15:00:00Z"),
        Row("seg-archivada-vieja", "Seguimiento", true, 800m, "2026-09-01T15:00:00Z", "2026-12-05T15:00:00Z"),
        Row("cie-archivada", "Cierre", true, 1600m, "2026-12-03T15:00:00Z", "2026-12-04T15:00:00Z"),
        Row("cie-activa", "Cierre", false, 3200m, "2026-12-03T15:00:00Z", "2026-10-04T15:00:00Z"),
    ];

    private static readonly List<PanelDataEngine.PanelDateRange> Diciembre =
        [new("Creada", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero))];

    private static PanelWhere W(string f, string v) => new() { Field = f, Op = "eq", Value = v };

    private static List<PanelWhere> SeguimientoArchivada() => [W("Etapa", "Seguimiento"), W("IsArchived", "true")];

    private static string[] Ids(IEnumerable<PanelRow> rows) => rows.Select(r => (string)r["Id"]!).ToArray();

    private static List<PanelRow> Base(bool ignorarFecha, string? dateField)
        => PanelDataEngine.BaseSet(PanelDataEngine.ApplyDateRanges(Rows, Diciembre), Rows, Diciembre, ignorarFecha, dateField);

    [Fact]
    public void QuitaSoloLasFilasQueCumplenTodasLasCondiciones()
    {
        var w = new PanelWidget { WhenNot = SeguimientoArchivada() };
        Assert.Equal(["seg-activa", "seg-activa-vieja", "cie-archivada", "cie-activa"], Ids(PanelDataEngine.WidgetRows(Rows, w)));
    }

    [Fact]
    public void Vacio_EsIgualQueAntes()
    {
        Assert.Same(Rows, PanelDataEngine.WidgetRows(Rows, new PanelWidget()));
        var soloWhen = new PanelWidget { When = [W("Etapa", "Cierre")] };
        Assert.Equal(Ids(PanelDataEngine.Subset(Rows, soloWhen.When)), Ids(PanelDataEngine.WidgetRows(Rows, soloWhen)));
        Assert.Equal(6300m, PanelDataEngine.KpiValue(Rows, new PanelKpi { Agg = "sum", Field = "Monto" }));
    }

    [Fact]
    public void SeCombinaConWhen()
    {
        var w = new PanelWidget { When = [W("Etapa", "Seguimiento")], WhenNot = SeguimientoArchivada() };
        Assert.Equal(["seg-activa", "seg-activa-vieja"], Ids(PanelDataEngine.WidgetRows(Rows, w)));

        var k = new PanelKpi { Agg = "sum", Field = "Monto", When = w.When, WhenNot = w.WhenNot };
        Assert.Equal(500m, PanelDataEngine.KpiValue(Rows, k));
    }

    [Theory]
    [InlineData(false, null, new[] { "seg-activa", "cie-archivada", "cie-activa" })]                         // fecha del panel
    [InlineData(false, "ColumnEnteredAt", new[] { "seg-activa", "seg-activa-vieja", "cie-archivada" })]      // DateField
    [InlineData(true, null, new[] { "seg-activa", "seg-activa-vieja", "cie-archivada", "cie-activa" })]      // sin fecha
    public void RespetaLaFechaDelTile(bool ignorarFecha, string? dateField, string[] esperado)
    {
        var w = new PanelWidget { WhenNot = SeguimientoArchivada(), IgnoreDateRange = ignorarFecha, DateField = dateField };
        Assert.Equal(esperado, Ids(PanelDataEngine.WidgetRows(Base(ignorarFecha, dateField), w)));
    }

    [Fact]
    public void PercentOfTotal_RecortaNumeradorYDenominador()
    {
        var k = new PanelKpi { Agg = "percentOfTotal", When = [W("Etapa", "Seguimiento")], WhenNot = SeguimientoArchivada() };
        Assert.Equal(50m, PanelDataEngine.KpiValue(Rows, k)); // 2 de 4; solo el numerador seria 2 de 6

        k.When = [W("IsArchived", "false")];
        k.DenWhen = [W("Etapa", "Seguimiento")];
        Assert.Equal(150m, PanelDataEngine.KpiValue(Rows, k)); // 3 activas / 2 en Seguimiento (4 sin la exclusion)
    }

    [Fact]
    public void Matriz_Tabla_YPareto_UsanElConjuntoRecortado()
    {
        var data = PanelDataEngine.WidgetRows(Rows, new PanelWidget { WhenNot = SeguimientoArchivada() });

        var m = PanelDataEngine.Matrix(data, "Etapa", "IsArchived", "count", null);
        Assert.Equal(0d, Convert.ToDouble(m.Cell("Seguimiento", "True"), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(1d, Convert.ToDouble(m.Cell("Cierre", "True"), System.Globalization.CultureInfo.InvariantCulture));

        var tabla = PanelDataEngine.TableRows(data, "Etapa",
            [new PanelColumn { Label = "Etapa", Field = "Etapa" }, new PanelColumn { Label = "Monto", Agg = "sum", AggField = "Monto" }], null);
        Assert.Equal(500m, tabla.Single(r => (string)r[0]! == "Seguimiento")[1]);
        Assert.Equal(4800m, tabla.Single(r => (string)r[0]! == "Cierre")[1]);

        var (cats, bars, _) = PanelDataEngine.Pareto(data, "Etapa", "sum", "Monto");
        Assert.Equal(500d, bars[cats.IndexOf("Seguimiento")]);
    }

    [Fact]
    public void ElSpecLeeWhenNotDesdeJson()
    {
        var spec = PanelSpec.FromJson("""
            {"Title":"x","Kpis":[{"Label":"k","WhenNot":[{"Field":"Etapa","Op":"eq","Value":"Seguimiento"}]},{"Label":"sin"}],
             "Widgets":[{"Type":"donut","Dim":"Etapa","whenNot":[{"field":"Etapa","op":"eq","value":"Seguimiento"},
                                                                  {"field":"IsArchived","op":"eq","value":"true"}]}]}
            """)!;
        Assert.Single(spec.Kpis[0].WhenNot);
        Assert.Empty(spec.Kpis[1].WhenNot);
        Assert.Equal(["Etapa", "IsArchived"], spec.Widgets[0].WhenNot.Select(c => c.Field));
    }
}
