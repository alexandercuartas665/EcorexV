using Ecorex.Application.Forms;
using Ecorex.Application.Forms.Calc;
using Xunit;

namespace Ecorex.Application.Tests.Forms;

// ADR-0216: plan de ACTIVIDADES por linea de un GridDetail (columna "type":"activities").
public class FormGridActivitiesTests
{
    private static FormGridColumn ActCol(string extra = "")
        => FormGridCalculator.ParseColumns(
            "[{\"id\":\"descripcion\",\"label\":\"Descripcion\"},{\"id\":\"actividad\",\"label\":\"Actividades\",\"type\":\"activities\"" + extra + "}]")[1];

    private static FormGridActivity Act(string id, int n, string label, string? objetivo = "obj", string? fecha = "2026-12-05")
        => new(id, n, label, objetivo, fecha, "Ana", "2026-12-01T00:00:00.0000000Z");

    [Fact]
    public void Columna_activities_se_parsea_con_assigneeFrom_y_catalogo_por_defecto()
    {
        var col = ActCol(",\"assigneeFrom\":\"asesor\"");
        Assert.True(col.IsActivities);
        Assert.False(col.IsSelect);
        Assert.Equal("asesor", col.AssigneeFrom);
        var catalog = FormGridActivities.CatalogOf(col);
        Assert.Equal(11, catalog.Count);
        Assert.Equal("Capacitacion", catalog[0].Label);
        Assert.Equal("Visita tecnica", catalog[10].Label);
    }

    [Fact]
    public void Columna_con_options_propias_usa_su_catalogo_y_conserva_desc()
    {
        var col = ActCol(",\"options\":[{\"id\":\"a\",\"label\":\"Llamada\",\"desc\":\"Llamar al cliente\"},{\"id\":\"b\",\"label\":\"Visita\"}]");
        var catalog = FormGridActivities.CatalogOf(col);
        Assert.Equal(2, catalog.Count);
        Assert.Equal("Llamar al cliente", catalog[0].Desc);
        Assert.Null(catalog[1].Desc);
    }

    [Fact]
    public void Upsert_y_Remove_mantienen_una_sola_vez_por_actividad_y_ordenan_por_numero()
    {
        string? cell = null;
        cell = FormGridActivities.Upsert(cell, Act("visita_tecnica", 11, "Visita tecnica"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion", objetivo: "nuevo"));
        var list = FormGridActivities.Parse(cell);
        Assert.Equal(2, list.Count);
        Assert.Equal("capacitacion", list[0].Id);
        Assert.Equal("nuevo", list[0].Objetivo);

        cell = FormGridActivities.Remove(cell, "capacitacion");
        Assert.Single(FormGridActivities.Parse(cell));
        cell = FormGridActivities.Remove(cell, "visita_tecnica");
        Assert.Null(cell);   // vacia -> null: una columna requerida exige al menos una
    }

    [Fact]
    public void Available_excluye_las_ya_asignadas_y_conserva_el_numero_de_catalogo()
    {
        var col = ActCol();
        var cell = FormGridActivities.Upsert(null, Act("contacto_cliente", 2, "Contacto con el cliente"));
        var available = FormGridActivities.Available(col, cell);
        Assert.Equal(10, available.Count);
        Assert.DoesNotContain(available, a => a.Option.Id == "contacto_cliente");
        Assert.Equal(3, available.Single(a => a.Option.Id == "demostracion").N);
    }

    [Fact]
    public void Formato_guardado_es_un_arreglo_json_con_claves_cortas()
    {
        var cell = FormGridActivities.Upsert(null, Act("reunion", 9, "Reunion presencial"));
        Assert.StartsWith("[{\"id\":\"reunion\",\"n\":9,\"label\":\"Reunion presencial\",\"objetivo\":\"obj\",\"fecha\":\"2026-12-05\",\"asignacion\":\"Ana\"", cell);
    }

    [Fact]
    public void Parse_tolera_vacio_json_invalido_y_elementos_sin_id()
    {
        Assert.Empty(FormGridActivities.Parse(null));
        Assert.Empty(FormGridActivities.Parse("texto libre"));
        Assert.Single(FormGridActivities.Parse("[{\"label\":\"sin id\"},{\"id\":\"reunion\",\"n\":9,\"label\":\"Reunion\"}]"));
    }

    [Fact]
    public void Summary_es_legible_y_no_pierde_texto_viejo()
    {
        var cell = FormGridActivities.Upsert(null, Act("reunion", 9, "Reunion presencial"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion", fecha: null));
        Assert.Equal("1. Capacitacion (Ana); 9. Reunion presencial (2026-12-05, Ana)", FormGridActivities.Summary(cell));
        // Una celda vieja de texto plano (columna "actividad" antes de ser de tipo activities) se muestra tal cual.
        Assert.Equal("Llamar el lunes", FormGridActivities.Summary("Llamar el lunes"));
    }

    [Fact]
    public void Validate_exige_objetivo_y_fecha()
    {
        Assert.NotNull(FormGridActivities.Validate(" ", "2026-12-05"));
        Assert.NotNull(FormGridActivities.Validate("Cerrar", null));
        Assert.Null(FormGridActivities.Validate("Cerrar", "2026-12-05"));
    }
}
