using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0254: ficha tecnica automatica del KPI (de donde sale el dato), derivada del spec y con las etiquetas del
/// catalogo, nunca con nombres internos.
/// </summary>
public class PanelHelpTextTests
{
    private static readonly Dictionary<string, string> Catalogo = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CreatedAt"] = "Creada",
        ["ColumnEnteredAt"] = "Entro a la etapa",
        ["CloseReason"] = "Motivo de cierre",
        ["MontoCotizacion"] = "Monto cotizacion",
        ["BoardName"] = "Tablero",
    };

    private static string Label(string f) => Catalogo.TryGetValue(f, out var l) ? l : f;

    private static PanelSpec Panel(bool conFecha = true) => new()
    {
        Title = "Pipeline",
        Filters = conFecha ? [new PanelFilter { Field = "CreatedAt", Control = "daterange" }] : [],
    };

    private static PanelWhere W(string f, string op, string? v) => new() { Field = f, Op = op, Value = v };

    [Theory]
    [InlineData("sum", "MontoCotizacion", "Mide: Suma de Monto cotizacion")]
    [InlineData("count", null, "Mide: Conteo de registros")]
    [InlineData("avg", "MontoCotizacion", "Mide: Promedio de Monto cotizacion")]
    [InlineData("countDistinct", "CloseReason", "Mide: Conteo distinto de Motivo de cierre")]
    [InlineData("percentOfTotal", null, "Mide: Porcentaje de registros sobre un total")]
    public void Mide_SegunLaAgregacion(string agg, string? field, string esperado)
        => Assert.Equal(esperado, PanelHelpText.ForKpi(new PanelKpi { Label = "x", Agg = agg, Field = field }, Panel(), Label)[0]);

    [Fact]
    public void Fecha_Precedencia_IgnoreDateRange_DateField_Panel()
    {
        Assert.Contains("Fecha: valor presente (no depende del filtro de fecha del panel)",
            PanelHelpText.ForKpi(new PanelKpi { Label = "x", IgnoreDateRange = true }, Panel(), Label));
        Assert.Contains("Fecha: se mide por Entro a la etapa",
            PanelHelpText.ForKpi(new PanelKpi { Label = "x", DateField = "ColumnEnteredAt" }, Panel(), Label));
        Assert.Contains("Fecha: se mide por Creada",
            PanelHelpText.ForKpi(new PanelKpi { Label = "x" }, Panel(), Label));
        Assert.DoesNotContain(PanelHelpText.ForKpi(new PanelKpi { Label = "x" }, Panel(conFecha: false), Label),
            l => l.StartsWith("Fecha:", StringComparison.Ordinal));
    }

    [Fact]
    public void PercentOfTotal_BaseConYSinDenWhen()
    {
        var con = PanelHelpText.ForKpi(new PanelKpi { Label = "x", Agg = "percentOfTotal", DenWhen = [W("Etapa", "eq", "Cierre")] }, Panel(), Label);
        Assert.Contains("Base (100%): Etapa = Cierre", con);
        var sin = PanelHelpText.ForKpi(new PanelKpi { Label = "x", Agg = "percentOfTotal" }, Panel(), Label);
        Assert.Contains("Base (100%): todo el panel", sin);
        Assert.DoesNotContain(PanelHelpText.ForKpi(new PanelKpi { Label = "x", Agg = "sum" }, Panel(), Label),
            l => l.StartsWith("Base", StringComparison.Ordinal));
    }

    [Fact]
    public void Excluye_SoloSiHayWhenNot()
    {
        var con = PanelHelpText.ForKpi(new PanelKpi { Label = "x", WhenNot = [W("Etapa", "eq", "Seguimiento"), W("Archivada", "eq", "true")] }, Panel(), Label);
        Assert.Contains("Excluye: Etapa = Seguimiento y Archivada = Si", con);
        Assert.DoesNotContain(PanelHelpText.ForKpi(new PanelKpi { Label = "x" }, Panel(), Label),
            l => l.StartsWith("Excluye", StringComparison.Ordinal));
    }

    [Fact]
    public void WhereToText_MapeaOperadores_YUsaEtiquetas()
    {
        var texto = PanelHelpText.WhereToText(
        [
            W("CloseReason", "eq", "NEGOCIO GANADO"), W("Etapa", "ne", "Cierre"), W("BoardName", "contains", "COMERCIAL"),
            W("MontoCotizacion", "gte", "100"), W("MontoCotizacion", "lt", "500"), W("CreatedAt", "lastDays", "7"),
        ], Label);
        Assert.Equal("Motivo de cierre = NEGOCIO GANADO y Etapa distinto de Cierre y Tablero contiene COMERCIAL y "
            + "Monto cotizacion >= 100 y Monto cotizacion < 500 y Creada en los ultimos 7 dias", texto);
        Assert.DoesNotContain("CloseReason", texto);
        Assert.Equal("Vencida = Si y Archivada = No",
            PanelHelpText.WhereToText([W("Vencida", "eq", "true"), W("Archivada", "eq", "False")], Label));
    }

    [Fact]
    public void CasoReal_CierresGanados_YAmbitoDelPanel()
    {
        var spec = Panel();
        spec.Where.Add(W("BoardName", "eq", "GESTION COMERCIAL"));
        var kpi = new PanelKpi
        {
            Label = "Cierres ganados",
            Agg = "count",
            When = [W("Etapa", "eq", "Cierre"), W("CloseReason", "eq", "NEGOCIO GANADO")],
            DateField = "ColumnEnteredAt",
        };

        Assert.Equal(
        [
            "Mide: Conteo de registros",
            "Filtro: Etapa = Cierre y Motivo de cierre = NEGOCIO GANADO",
            "Fecha: se mide por Entro a la etapa",
            "Ambito: Tablero = GESTION COMERCIAL",
        ], PanelHelpText.ForKpi(kpi, spec, Label));
        Assert.Contains("Filtro: sin filtro propio", PanelHelpText.ForKpi(new PanelKpi { Label = "x" }, spec, Label));
    }
}
