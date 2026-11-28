using Ecorex.Application.Analisis;
using Ecorex.Application.Reporting;

namespace Ecorex.Application.Tests;

/// <summary>
/// Cruce declarativo de fuentes (lookup) para widgets de libro: misma semantica que el panel por spec
/// (beforeDash en ambas claves, dedupe latest por fecha, primera coincidencia gana) y validacion legible.
/// </summary>
public class ReportLookupJoinTests
{
    private static readonly ReportSourceDescriptor Tareas = new("native:taskitem", "Actividades", ReportSourceKind.Native, new[]
    {
        new ReportField("Number", "Numero", ReportFieldType.Text),
        new ReportField("Stage", "Etapa", ReportFieldType.Text),
        new ReportField("Board", "Tablero", ReportFieldType.Text)
    });

    private static readonly ReportSourceDescriptor Cot = new("form:COT", "Cotizacion", ReportSourceKind.Native, new[]
    {
        new ReportField("tot_total", "Total", ReportFieldType.Decimal, CanAggregate: true),
        new ReportField("Reference", "Referencia", ReportFieldType.Text),
        new ReportField("SubmittedAt", "Enviada", ReportFieldType.Date),
        new ReportField("CreatedAt", "Creada", ReportFieldType.Date)
    });

    private static readonly ReportLookup Cruce = new()
    {
        SourceKey = "form:COT",
        MainKey = "Numero",
        Key = "Referencia",
        KeyTransform = "beforeDash",
        ReduceBy = "Reference",
        Bring = new[] { new ReportLookupBring("tot_total", "Monto") }
    };

    private static ReportDataSet Datos(IReadOnlyList<ReportColumn> cols, params object?[][] filas) =>
        new(cols, filas.Select(f => (IReadOnlyList<object?>)f).ToList());

    [Fact]
    public void Planear_agrega_el_alias_al_descriptor_y_resuelve_nombres_visibles()
    {
        var plan = ReportLookupJoin.Planear(Tareas, new[] { (Cruce, (ReportSourceDescriptor?)Cot) });

        var monto = plan.Descriptor.FindField("Monto");
        Assert.NotNull(monto);
        Assert.True(monto!.CanAggregate);
        Assert.Equal(ReportFieldType.Decimal, monto.Type);
        Assert.True(plan.EsAlias("Monto"));
        Assert.False(plan.EsAlias("Stage"));
        var c = Assert.Single(plan.Cruces);
        Assert.Equal("Number", c.CampoPrincipal);      // "Numero" (visible) -> clave real
        Assert.Equal("Reference", c.CampoClave);
        Assert.Equal(new[] { "SubmittedAt", "CreatedAt" }, c.CamposFecha);
    }

    [Theory]
    [InlineData("Number", "Reference", "tot_total", "Stage", "ya es un campo")]          // alias choca con la principal
    [InlineData("NoExiste", "Reference", "tot_total", "Monto", "NoExiste")]
    [InlineData("Number", "NoExiste", "tot_total", "Monto", "NoExiste")]
    [InlineData("Number", "Reference", "NoExiste", "Monto", "NoExiste")]
    public void Planear_rechaza_cruces_invalidos_con_mensaje(string main, string key, string traer, string alias, string mensaje)
    {
        var malo = Cruce with { MainKey = main, Key = key, Bring = new[] { new ReportLookupBring(traer, alias) } };
        var ex = Assert.Throws<ReportValidationException>(() => ReportLookupJoin.Planear(Tareas, new[] { (malo, (ReportSourceDescriptor?)Cot) }));
        Assert.Contains(mensaje, ex.Message);
    }

    [Fact]
    public void Planear_rechaza_fuente_inexistente_y_externas()
    {
        Assert.Throws<ReportValidationException>(() => ReportLookupJoin.Planear(Tareas, new[] { (Cruce, (ReportSourceDescriptor?)null) }));
        var externa = Cot with { Kind = ReportSourceKind.External };
        Assert.Throws<ReportValidationException>(() => ReportLookupJoin.Planear(Tareas, new[] { (Cruce, (ReportSourceDescriptor?)externa) }));
    }

    [Fact]
    public void Unir_usa_la_revision_mas_reciente_y_compara_antes_del_guion()
    {
        var plan = ReportLookupJoin.Planear(Tareas, new[] { (Cruce, (ReportSourceDescriptor?)Cot) });
        var principal = Datos(
            new[] { new ReportColumn("Number", "Numero", ReportFieldType.Text), new ReportColumn("Stage", "Etapa", ReportFieldType.Text) },
            new object?[] { "T00016", "Cierre" },
            new object?[] { " T00017 ", "Seguimiento" },
            new object?[] { "T00018", "Seguimiento" });
        var cot = Datos(
            new[]
            {
                new ReportColumn("Reference", "Referencia", ReportFieldType.Text),
                new ReportColumn("tot_total", "Total", ReportFieldType.Decimal),
                new ReportColumn("SubmittedAt", "Enviada", ReportFieldType.Date),
                new ReportColumn("CreatedAt", "Creada", ReportFieldType.Date)
            },
            new object?[] { "T00016-1", "100", "2026-11-01T10:00:00Z", "2026-11-01T10:00:00Z" },
            new object?[] { "T00016-1", "150", "2026-11-05T10:00:00Z", "2026-11-05T10:00:00Z" },   // mas reciente
            new object?[] { "T00017-2", "70", null, "2026-11-02T10:00:00Z" });                      // sin enviar: usa Creada

        var filas = ReportLookupJoin.Unir(plan, principal, new[] { cot });

        var monto = plan.Descriptor.Fields.ToList().FindIndex(f => f.Key == "Monto");
        Assert.Equal("150", filas[0][monto]);
        Assert.Equal("70", filas[1][monto]);
        Assert.Null(filas[2][monto]);                  // sin cotizacion
        Assert.Equal("Cierre", filas[0][1]);           // los campos principales se conservan
    }

    [Fact]
    public void Sin_dedupe_la_primera_fila_de_la_clave_gana()
    {
        var sinDedupe = Cruce with { ReduceBy = null };
        var plan = ReportLookupJoin.Planear(Tareas, new[] { (sinDedupe, (ReportSourceDescriptor?)Cot) });
        var c = plan.Cruces[0];
        Assert.DoesNotContain("SubmittedAt", ReportLookupJoin.ConsultaDelCruce(c).Fields);   // sin dedupe no pide fechas

        var cot = Datos(
            new[] { new ReportColumn("Reference", "Referencia", ReportFieldType.Text), new ReportColumn("tot_total", "Total", ReportFieldType.Decimal) },
            new object?[] { "T1-1", "10" },
            new object?[] { "T1-2", "20" });
        var mapa = ReportLookupJoin.Mapa(c, cot);
        Assert.Equal("10", Assert.Single(mapa).Value[0]);
    }

    [Fact]
    public void Diseno_del_widget_conserva_el_cruce_y_expone_el_alias_al_disenador()
    {
        var d = new WidgetDiseno
        {
            Tipo = Ecorex.Domain.Enums.AnalisisTipoWidget.BarrasHorizontales,
            Titulo = "Monto por estado",
            SourceKey = Tareas.Key,
            Funcion = ReportAggregateFunction.Sum,
            CampoMedida = "Monto",
            Dimension = "Stage",
            Cruces = new[] { Cruce }
        };

        var spec = WidgetDisenoMapper.ToSpec(d);
        Assert.Single(spec.Lookups!);

        var (fuente, error) = WidgetDisenoMapper.FuenteConCruces(Tareas, d.Cruces, new[] { Tareas, Cot });
        Assert.Null(error);
        Assert.Empty(WidgetDisenoMapper.Validar(d, fuente));

        // Sin el cruce la medida no existe: el validador lo dice.
        Assert.NotEmpty(WidgetDisenoMapper.Validar(d with { Cruces = Array.Empty<ReportLookup>() }, Tareas));
    }
}
