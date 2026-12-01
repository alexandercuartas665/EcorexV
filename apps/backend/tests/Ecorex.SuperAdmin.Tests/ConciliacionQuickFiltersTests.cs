using Ecorex.Application.Automatizaciones.ConciliacionDian;
using Ecorex.Domain.Enums;
using Ecorex.SuperAdmin.Components.Pages.Conciliacion;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// Filtros rapidos del conciliador: los valores de la barra se traducen a un FilterNode y se evaluan con el
/// MISMO evaluador del constructor. Fija: seleccion multiple = OR (incluido "vacio"), "contiene", rangos
/// numericos y de fecha INCLUSIVOS, operadores de Bool/Estado, y que solo cuentan los campos ANCLADOS.
/// </summary>
public sealed class ConciliacionQuickFiltersTests
{
    private static ConciliacionDianRenglonDto R(string prov, decimal total, DateTime fecha, bool aprobada = false, string oc = "")
        => new(Guid.NewGuid(), EstadoConciliacionDian.Conciliar, "01", new DateTimeOffset(fecha, TimeSpan.Zero),
            prov, "900", "F1", "", oc, 0, 0, 0, 0, 0, 0, 0, total, "Credito", aprobada, false, null,
            false, false, false, false, false, false, "cufe-" + prov, null, null, null, false,
            default, PresenciaConciliacionDian.SoloDian);

    private static readonly DateTime D0 = new(2026, 11, 7);

    private static bool Eval(FilterNode n, ConciliacionDianRenglonDto r)
        => ConciliacionFilter.Evaluate(n, r, _ => false, null, null);

    private static FilterNode Build(Dictionary<string, QuickVal> vals, params string[] pinned)
        => ConciliacionQuickFilters.Build(pinned, vals, null);

    [Fact]
    public void Seleccion_multiple_es_OR_e_incluye_vacio()
    {
        var n = Build(new() { ["oc"] = new QuickVal { Sel = new() { "OC-1", ConciliacionQuickFilters.EmptyToken } } }, "oc");
        Assert.True(Eval(n, R("A", 1, D0, oc: "OC-1")));
        Assert.True(Eval(n, R("A", 1, D0, oc: "")));
        Assert.False(Eval(n, R("A", 1, D0, oc: "OC-2")));
    }

    [Fact]
    public void Texto_libre_es_contiene_sin_mayusculas()
    {
        var n = Build(new() { ["proveedor"] = new QuickVal { Text = "acme" } }, "proveedor");
        Assert.True(Eval(n, R("ACME SAS", 1, D0)));
        Assert.False(Eval(n, R("OTRO", 1, D0)));
    }

    [Fact]
    public void Rangos_numero_y_fecha_son_inclusivos()
    {
        var vals = new Dictionary<string, QuickVal>
        {
            ["total"] = new QuickVal { V1 = "100", V2 = "200" },
            ["fecha"] = new QuickVal { V1 = "2026-11-05", V2 = "2026-11-10" },
        };
        var n = Build(vals, "total", "fecha");
        Assert.True(Eval(n, R("A", 100, new DateTime(2026, 11, 5))));
        Assert.True(Eval(n, R("A", 200, new DateTime(2026, 11, 10))));
        Assert.False(Eval(n, R("A", 201, new DateTime(2026, 11, 7))));
        Assert.False(Eval(n, R("A", 150, new DateTime(2026, 11, 11))));
    }

    [Fact]
    public void Bool_usa_el_operador_del_catalogo()
    {
        var n = Build(new() { ["aprobada"] = new QuickVal { Op = "isfalse" } }, "aprobada");
        Assert.True(Eval(n, R("A", 1, D0, aprobada: false)));
        Assert.False(Eval(n, R("A", 1, D0, aprobada: true)));
    }

    [Fact]
    public void Solo_cuentan_los_campos_anclados_con_valor()
    {
        var vals = new Dictionary<string, QuickVal>
        {
            ["proveedor"] = new QuickVal { Text = "acme" },
            ["total"] = new QuickVal(),                       // anclado sin valor
            ["oc"] = new QuickVal { Text = "x" },             // con valor pero NO anclado
        };
        Assert.Equal(1, ConciliacionQuickFilters.CountActive(new[] { "proveedor", "total" }, vals, null));
        var n = Build(vals, "proveedor", "total");
        Assert.True(Eval(n, R("ACME", 1, D0, oc: "zzz")));
    }

    [Fact]
    public void Resumen_del_chip()
    {
        var f = ConciliacionFilter.FieldByKey("proveedor")!;
        Assert.Equal("ACME +1", ConciliacionQuickFilters.Summary(new QuickVal { Sel = new() { "ACME", "B" } }, f));
        var t = ConciliacionFilter.FieldByKey("total")!;
        Assert.StartsWith("\u2265", ConciliacionQuickFilters.Summary(new QuickVal { V1 = "1000" }, t));
    }
}
