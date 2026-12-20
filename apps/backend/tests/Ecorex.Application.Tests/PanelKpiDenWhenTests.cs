using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0249: percentOfTotal con denominador propio (DenWhen). Pedido de AGRO en "Pipeline comercial - monto por
/// estado": "% ganadas" sobre los CIERRES (Etapa=Cierre, incluye los "Cerrado" viejos), no sobre todo el panel.
/// </summary>
public class PanelKpiDenWhenTests
{
    private static PanelRow Row(string etapa, string? motivo, decimal monto, string creada, string entrada)
    {
        var r = new PanelRow();
        r["Etapa"] = etapa;
        r["CloseReason"] = motivo;
        r["MontoCotizacion"] = monto;
        r["Creada"] = DateTimeOffset.Parse(creada, System.Globalization.CultureInfo.InvariantCulture);
        r["ColumnEnteredAt"] = DateTimeOffset.Parse(entrada, System.Globalization.CultureInfo.InvariantCulture);
        return r;
    }

    // 3 cierres (2 ganados, 1 "Cerrado" viejo) + 3 en otras etapas.
    private static readonly List<PanelRow> Rows =
    [
        Row("Cierre", "NEGOCIO GANADO", 100m, "2026-11-27T13:00:00Z", "2026-11-27T20:00:00Z"),
        Row("Cierre", "NEGOCIO GANADO", 300m, "2026-11-26T13:00:00Z", "2026-11-27T21:00:00Z"),   // creada FUERA, cierre DENTRO
        Row("Cierre", "Cerrado", 600m, "2026-11-27T14:00:00Z", "2026-11-27T22:00:00Z"),
        Row("Seguimiento", null, 1000m, "2026-11-27T15:00:00Z", "2026-11-27T15:00:00Z"),
        Row("Requerimiento", null, 2000m, "2026-11-27T16:00:00Z", "2026-11-27T16:00:00Z"),
        Row("Requerimiento", null, 4000m, "2026-11-27T17:00:00Z", "2026-11-27T17:00:00Z"),
    ];

    private static List<PanelWhere> Ganadas() =>
    [
        new() { Field = "Etapa", Op = "eq", Value = "Cierre" },
        new() { Field = "CloseReason", Op = "eq", Value = "NEGOCIO GANADO" },
    ];

    private static List<PanelWhere> Cierres() => [new() { Field = "Etapa", Op = "eq", Value = "Cierre" }];

    private static PanelKpi Kpi(string? field, List<PanelWhere>? denWhen) => new()
    {
        Label = "% ganadas",
        Agg = "percentOfTotal",
        Field = field,
        Format = "percent",
        When = Ganadas(),
        DenWhen = denWhen ?? new(),
    };

    [Fact]
    public void SinDenWhen_ElDenominadorEsTodoElPanel()
        => Assert.Equal(2m / 6m * 100m, PanelDataEngine.KpiValue(Rows, Kpi(null, null)));

    [Fact]
    public void ConDenWhen_Cantidad_GanadasSobreCierres()
        => Assert.Equal(2m / 3m * 100m, PanelDataEngine.KpiValue(Rows, Kpi(null, Cierres())));

    [Fact]
    public void ConDenWhen_Pesos_SumaGanadaSobreSumaDeCierres()
        => Assert.Equal(400m / 1000m * 100m, PanelDataEngine.KpiValue(Rows, Kpi("MontoCotizacion", Cierres())));

    [Fact]
    public void ConDateField_NumeradorYDenominadorSalenDelMismoRango()
    {
        // Filtro "Fecha" del panel sobre Creada = 27-nov, KPI con DateField=ColumnEnteredAt: cuenta la ganada creada
        // el 26 que cerro el 27, en el numerador Y en el denominador.
        var dia = new DateTimeOffset(2026, 11, 27, 0, 0, 0, TimeSpan.Zero);
        var rangos = new List<PanelDataEngine.PanelDateRange> { new("Creada", dia, dia) };
        var kbase = PanelDataEngine.ApplyDateRanges(Rows, rangos, overrideField: "ColumnEnteredAt");

        Assert.Equal(2m / 3m * 100m, PanelDataEngine.KpiValue(kbase, Kpi(null, Cierres())));
    }

    [Fact]
    public void ElPorcentajeNoCambiaSiCrecenOtrasEtapas()
    {
        var mas = Rows.Concat([Row("Seguimiento", null, 9000m, "2026-11-27T18:00:00Z", "2026-11-27T18:00:00Z")]).ToList();
        Assert.Equal(PanelDataEngine.KpiValue(Rows, Kpi(null, Cierres())), PanelDataEngine.KpiValue(mas, Kpi(null, Cierres())));
    }

    [Fact]
    public void OtrasAgregaciones_IgnoranDenWhen()
    {
        var k = new PanelKpi { Label = "Ganadas", Agg = "count", When = Ganadas(), DenWhen = Cierres() };
        Assert.Equal(2m, PanelDataEngine.KpiValue(Rows, k));
    }

    [Fact]
    public void DenominadorCero_DaCero()
    {
        var nada = new List<PanelWhere> { new() { Field = "Etapa", Op = "eq", Value = "No existe" } };
        Assert.Equal(0m, PanelDataEngine.KpiValue(Rows, Kpi(null, nada)));
    }

    [Fact]
    public void ElSpecLeeDenWhenDesdeJson()
    {
        var spec = PanelSpec.FromJson("""
            {"Title":"x","Sources":{"Main":{"Source":"native:taskitem"}},
             "Kpis":[{"Label":"% ganadas","Agg":"percentOfTotal","Format":"percent",
                      "When":[{"Field":"Etapa","Op":"eq","Value":"Cierre"}],
                      "denWhen":[{"Field":"Etapa","Op":"eq","Value":"Cierre"}]}]}
            """);
        Assert.NotNull(spec);
        Assert.Single(spec!.Kpis[0].DenWhen);
    }
}
