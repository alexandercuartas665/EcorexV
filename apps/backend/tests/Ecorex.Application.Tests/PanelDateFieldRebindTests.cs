using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0210 (rebind DateField): un tile/KPI con DateField evalua los daterange del panel contra SU campo de fecha,
/// partiendo del conjunto SIN daterange. Reemplaza la fecha del filtro; no suma una segunda condicion.
/// Repro de AGRO: filtro Fecha sobre "Creada" = 27-nov y widget de cierres con DateField=ColumnEnteredAt.
/// </summary>
public class PanelDateFieldRebindTests
{
    private static PanelRow Row(string id, string creada, string entrada)
    {
        var r = new PanelRow();
        r["Id"] = id;
        r["Creada"] = DateTimeOffset.Parse(creada, System.Globalization.CultureInfo.InvariantCulture);
        r["ColumnEnteredAt"] = DateTimeOffset.Parse(entrada, System.Globalization.CultureInfo.InvariantCulture);
        return r;
    }

    private static readonly List<PanelRow> Rows =
    [
        Row("T01040", "2026-11-27T13:00:00Z", "2026-11-27T20:00:00Z"),
        Row("T01042", "2026-11-27T14:00:00Z", "2026-11-27T21:00:00Z"),
        Row("T01045", "2026-11-27T15:00:00Z", "2026-11-27T22:00:00Z"),
        Row("T01022", "2026-11-26T15:00:00Z", "2026-11-27T19:00:00Z"),   // Creada FUERA, entrada DENTRO -> IN
        Row("T00999", "2026-11-27T12:00:00Z", "2026-11-29T12:00:00Z"),   // Creada DENTRO, entrada FUERA -> OUT
    ];

    private static readonly DateTimeOffset Dia27 = new(2026, 11, 27, 0, 0, 0, TimeSpan.Zero);

    private static readonly List<PanelDataEngine.PanelDateRange> Fecha27 =
        [new("Creada", Dia27, Dia27)];

    private static string[] Ids(IEnumerable<PanelRow> rows) => rows.Select(r => (string)r["Id"]!).OrderBy(x => x).ToArray();

    [Fact]
    public void SinDateField_FiltraPorElCampoDelFiltro()
        => Assert.Equal(new[] { "T00999", "T01040", "T01042", "T01045" }, Ids(PanelDataEngine.ApplyDateRanges(Rows, Fecha27)));

    [Fact]
    public void ConDateField_ReemplazaLaFecha_NoLaSuma()
    {
        // El repro: los 4 cierres del 27-nov (incluida T01022, creada el 26) y NO la creada el 27 que cerro el 29.
        var rebind = PanelDataEngine.ApplyDateRanges(Rows, Fecha27, overrideField: "ColumnEnteredAt");
        Assert.Equal(new[] { "T01022", "T01040", "T01042", "T01045" }, Ids(rebind));
    }

    [Fact]
    public void SinRangosActivos_NoFiltraNada()
        => Assert.Equal(5, PanelDataEngine.ApplyDateRanges(Rows, [], "ColumnEnteredAt").Count);

    [Fact]
    public void RangoAbierto_SoloDesde_UsaElCampoReemplazado()
    {
        var desde28 = new List<PanelDataEngine.PanelDateRange> { new("Creada", Dia27.AddDays(1), null) };
        Assert.Equal(new[] { "T00999" }, Ids(PanelDataEngine.ApplyDateRanges(Rows, desde28, "ColumnEnteredAt")));
        Assert.Empty(PanelDataEngine.ApplyDateRanges(Rows, desde28));
    }

    [Fact]
    public void Spec_LeeDateField_EnWidgetYKpi_SinImportarMayusculas()
    {
        const string json = """
        {"title":"Pipeline","kpis":[{"label":"Cierres","agg":"count","dateField":"ColumnEnteredAt"}],
         "widgets":[{"type":"bar","title":"Cerradas por usuario","dim":"Comercial","DateField":"ColumnEnteredAt",
                     "when":[{"field":"Etapa","op":"eq","value":"Cierre"}]}]}
        """;
        var spec = System.Text.Json.JsonSerializer.Deserialize<PanelSpec>(json, PanelSpec.JsonOptions)!;
        Assert.Equal("ColumnEnteredAt", spec.Widgets[0].DateField);
        Assert.Equal("ColumnEnteredAt", spec.Kpis[0].DateField);
        // Round-trip: guardar el spec no pierde el DateField.
        Assert.Contains("\"DateField\": \"ColumnEnteredAt\"", spec.ToJson());
    }
}
