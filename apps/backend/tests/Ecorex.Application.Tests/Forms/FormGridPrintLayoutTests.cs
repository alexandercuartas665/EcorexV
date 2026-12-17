using Ecorex.Application.Forms.Calc;

namespace Ecorex.Application.Tests.Forms;

/// <summary>Reparto de la tabla en el documento impreso: columnas que no se imprimen y anchos proporcionales.</summary>
public class FormGridPrintLayoutTests
{
    [Fact]
    public void PrintHidden_solo_quita_la_columna_del_impreso()
    {
        const string json = """[{"id":"formula","label":"Buscar","printHidden":true},{"id":"cod","label":"Codigo"}]""";

        Assert.Equal(new[] { "formula", "cod" }, FormGridCalculator.ParseColumns(json).Select(c => c.Id));
        Assert.Equal("cod", FormGridPrintLayout.Columns(json).Single().Column.Id);
        Assert.False(FormGridCalculator.ParseColumns(json)[0].Hidden);
    }

    [Fact]
    public void Los_anchos_son_proporcion_de_la_hoja_sin_contar_las_ocultas()
    {
        var cols = FormGridPrintLayout.Columns(
            """[{"id":"x","width":900,"printHidden":true},{"id":"a","width":300},{"id":"b"}]""");

        Assert.Equal(new[] { 75m, 25m }, cols.Select(c => c.WidthPercent));   // b sin ancho = 100
        Assert.Equal("75%", cols[0].CssWidth);
    }

    [Fact]
    public void La_palabra_mas_larga_no_se_parte_aunque_la_columna_sea_angosta()
    {
        const string json = """[{"id":"cod","label":"Cod","width":50},{"id":"texto","label":"Detalle","width":950}]""";
        var sin = FormGridPrintLayout.Columns(json);
        var con = FormGridPrintLayout.Columns(json, c => c.Id == "cod" ? new[] { "FORMULA INDIVIDUAL" } : new[] { "x" });

        Assert.True(con[0].WidthPercent * 4.6m >= 10 * 5.3m);   // caben las 10 letras de INDIVIDUAL
        Assert.True(con[0].WidthPercent > sin[0].WidthPercent);
        Assert.Equal(100m, Math.Round(con.Sum(c => c.WidthPercent), 0));
    }

    [Fact]
    public void Con_muchas_columnas_siempre_suma_la_hoja_completa()
    {
        var json = "[" + string.Join(",", Enumerable.Range(0, 25).Select(i => $$"""{"id":"c{{i}}","label":"Observaciones{{i}}"}""")) + "]";
        Assert.InRange(FormGridPrintLayout.Columns(json).Sum(c => c.WidthPercent), 99.5m, 100.5m);
    }

    [Fact]
    public void El_ancho_css_usa_punto_decimal_en_cualquier_cultura()
    {
        var antes = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("es-CO");
        try
        {
            Assert.Equal("33.33%", FormGridPrintLayout.Columns("""[{"id":"a"},{"id":"b"},{"id":"c"}]""")[0].CssWidth);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = antes; }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("""[{"id":"a","printHidden":true}]""")]
    public void Sin_columnas_para_imprimir_queda_vacio(string? json)
        => Assert.Empty(FormGridPrintLayout.Columns(json));
}
