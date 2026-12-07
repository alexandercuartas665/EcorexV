using Ecorex.Application.Analisis;
using Ecorex.Application.Common;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;

namespace Ecorex.Application.Tests;

/// <summary>
/// Fechas relativas (v0.16.451): resolvedor de tokens del conector API, filtros de reporte "hoy-N" y rango relativo de
/// la hoja; y las funciones de conversion segura de celdas de contenedor (mismo contrato que las de BD).
/// </summary>
public class FechasRelativasTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 7);

    private static TimeZoneInfo Bogota => TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Bogota");

    // ---- Resolvedor ----

    [Theory]
    [InlineData("hoy", 0)]
    [InlineData(" HOY ", 0)]
    [InlineData("hoy-3", -3)]
    [InlineData("hoy - 30", -30)]
    [InlineData("hoy+1", 1)]
    public void TryParse_AceptaHoyYDesplazamientos(string valor, int esperado)
    {
        Assert.True(FechaRelativa.TryParse(valor, out var dias));
        Assert.Equal(esperado, dias);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-12-07")]
    [InlineData("manana")]
    [InlineData("hoy-")]
    [InlineData("hoy*2")]
    [InlineData("hoy-99999")] // fuera de rango (100 anios)
    public void TryParse_RechazaLoQueNoEsRelativo(string? valor) => Assert.False(FechaRelativa.TryParse(valor, out _));

    [Fact]
    public void Hoy_UsaLaZonaDelTenant()
    {
        var utc = new DateTimeOffset(2026, 12, 8, 3, 0, 0, TimeSpan.Zero); // 22:00 del 07 en Bogota
        Assert.Equal(new DateOnly(2026, 12, 7), FechaRelativa.Hoy(utc, Bogota));
        Assert.Equal(new DateOnly(2026, 12, 8), FechaRelativa.Hoy(utc, null));
    }

    [Fact]
    public void Expandir_ResuelveTokensEnLaUrl_YCodificaElValor()
    {
        var url = "https://www.datos.gov.co/resource/p6dx-8zbt.json?$where=fecha_de_ultima_publicaci >= '{hoy-3}' AND fecha_de_recepcion_de >= '{hoy}'&hasta={HOY+1}";
        var r = FechaRelativa.Expandir(url, Hoy, Uri.EscapeDataString, out var invalidos);
        Assert.Empty(invalidos);
        Assert.Equal("https://www.datos.gov.co/resource/p6dx-8zbt.json?$where=fecha_de_ultima_publicaci >= '2026-12-04' AND fecha_de_recepcion_de >= '2026-12-07'&hasta=2026-12-08", r);
    }

    [Fact]
    public void Expandir_AceptaTokensYaEscapados_YNoTocaOtrasLlaves()
    {
        var r = FechaRelativa.Expandir("x?d=%7Bhoy%2B2%7D&o={otro}&q=%7bhoy-1%7d", Hoy, Uri.EscapeDataString, out var invalidos);
        Assert.Empty(invalidos);
        Assert.Equal("x?d=2026-12-09&o={otro}&q=2026-12-06", r);
    }

    [Fact]
    public void Expandir_TokenFueraDeRango_QuedaLiteral_YSeReporta()
    {
        var r = FechaRelativa.Expandir("x?d={hoy-40000}", Hoy, null, out var invalidos);
        Assert.Equal("x?d={hoy-40000}", r);
        Assert.Equal(new[] { "{hoy-40000}" }, invalidos);
        Assert.True(FechaRelativa.TieneTokens("a {hoy} b"));
        Assert.False(FechaRelativa.TieneTokens("a {manana} b"));
    }

    [Theory]
    [InlineData(0, "hoy", "Hoy")]
    [InlineData(-1, "hoy-1", "Ayer")]
    [InlineData(-7, "hoy-7", "Hace 7 dias")]
    [InlineData(3, "hoy+3", "En 3 dias")]
    public void Texto_YEtiqueta(int dias, string texto, string etiqueta)
    {
        Assert.Equal(texto, FechaRelativa.Texto(dias));
        Assert.Equal(etiqueta, FechaRelativa.Etiqueta(texto));
    }

    // ---- Filtros de reporte ----

    private static ReportSourceDescriptor Fuente(ReportSourceKind kind, string key = "container:x") => new(key, "F", kind, new[]
    {
        new ReportField("f", "Fecha", ReportFieldType.Date, true, true, false),
        new ReportField("t", "Texto", ReportFieldType.Text, true, true, false)
    });

    [Fact]
    public void Resolver_Contenedor_PasaADia_YNoTocaTextosNiFijos()
    {
        var filtros = new[]
        {
            new ReportFilter("f", ReportFilterOperator.GreaterThanOrEqual, new[] { "hoy" }),
            ReportFilter.Between("f", "hoy-7", "2026-12-31"),
            ReportFilter.Eq("t", "hoy")
        };

        var r = ReportFechasRelativas.Resolver(filtros, Fuente(ReportSourceKind.Container), Hoy, Bogota);

        Assert.Equal(new[] { "2026-12-07" }, r[0].Values);
        Assert.Equal(new[] { "2026-11-30", "2026-12-31" }, r[1].Values);
        Assert.Equal(new[] { "hoy" }, r[2].Values);
    }

    [Fact]
    public void Resolver_Nativa_UsaDiasCompletosEnLaZonaDelTenant()
    {
        var fuente = Fuente(ReportSourceKind.Native, "native:taskitem");
        var r = ReportFechasRelativas.Resolver(new[]
        {
            new ReportFilter("f", ReportFilterOperator.LessThanOrEqual, new[] { "hoy" }),
            new ReportFilter("f", ReportFilterOperator.Equals, new[] { "hoy-1" })
        }, fuente, Hoy, Bogota);

        Assert.Equal(3, r.Count);
        Assert.Equal(ReportFilterOperator.LessThan, r[0].Operator);
        Assert.Equal("2026-12-08T00:00:00-05:00", r[0].Values[0]);
        Assert.Equal((ReportFilterOperator.GreaterThanOrEqual, "2026-12-06T00:00:00-05:00"), (r[1].Operator, r[1].Values[0]));
        Assert.Equal((ReportFilterOperator.LessThan, "2026-12-07T00:00:00-05:00"), (r[2].Operator, r[2].Values[0]));
    }

    [Fact]
    public void Resolver_Formulario_ComparaPorDiaAunqueSeaNativa()
    {
        var r = ReportFechasRelativas.Resolver(
            new[] { new ReportFilter("f", ReportFilterOperator.GreaterThan, new[] { "hoy" }) },
            Fuente(ReportSourceKind.Native, "form:COT"), Hoy, Bogota);
        Assert.Equal((ReportFilterOperator.GreaterThan, "2026-12-07"), (r.Single().Operator, r.Single().Values[0]));
    }

    // ---- Hoja ----

    [Fact]
    public void Hoja_RangoRelativo_SeResuelve_YSeGuardaCanonico()
    {
        var hoja = new HojaFiltros { DesdeRel = " HOY - 7 ", HastaRel = "hoy", Desde = new DateOnly(2020, 1, 1) };
        Assert.False(hoja.Vacio);

        var r = hoja.Resuelta(Hoy);
        Assert.Equal(new DateOnly(2026, 11, 30), r.Desde);
        Assert.Equal(Hoy, r.Hasta);
        Assert.False(r.TieneRelativas);

        var leida = HojaFiltros.Leer(hoja.ToJson());
        Assert.Equal("hoy-7", leida.DesdeRel);
        Assert.Equal("hoy", leida.HastaRel);
        Assert.Null(leida.Desde); // el extremo relativo manda: no se guarda la fecha fija
    }

    [Fact]
    public void Hoja_DentroDe_ConFijosRelativos_NoAmplia()
    {
        var fijos = new HojaFiltros { DesdeRel = "hoy-7" };
        var pedido = new HojaFiltros { Desde = new DateOnly(2026, 1, 1), Hasta = new DateOnly(2026, 12, 31) };

        var r = pedido.DentroDe(fijos, Hoy);
        Assert.Equal(new DateOnly(2026, 11, 30), r.Desde); // el piso relativo manda
        Assert.Equal(new DateOnly(2026, 12, 31), r.Hasta);

        // Un pedido relativo tambien se resuelve antes de acotar.
        var r2 = new HojaFiltros { DesdeRel = "hoy-30" }.DentroDe(new HojaFiltros { Desde = new DateOnly(2026, 12, 1) }, Hoy);
        Assert.Equal(new DateOnly(2026, 12, 1), r2.Desde);
    }

    [Fact]
    public void Hoja_Binder_AplicaElRangoResueltoAlCampoFecha()
    {
        var hoja = new HojaFiltros { DesdeRel = "hoy-1", HastaRel = "hoy-1" }.Resuelta(Hoy);
        var filtros = HojaFiltroBinder.Filtros(hoja, Fuente(ReportSourceKind.Container), null);
        Assert.Equal(2, filtros.Count);
        Assert.Equal(("f", ReportFilterOperator.GreaterThanOrEqual, "2026-12-06"), (filtros[0].FieldKey, filtros[0].Operator, filtros[0].Values[0]));
        Assert.Equal(("f", ReportFilterOperator.LessThan, "2026-12-07"), (filtros[1].FieldKey, filtros[1].Operator, filtros[1].Values[0]));
    }

    // ---- Conversion segura de celdas ----

    [Theory]
    [InlineData("2026-12-10T00:00:00.000", "2026-12-10")]
    [InlineData(" 2026-12-10 ", "2026-12-10")]
    [InlineData("2026-12-10", "2026-12-10")]
    [InlineData("10/12/2026", null)]
    [InlineData("2026-1-10", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void DateKey_SoloFechasIso(string? valor, string? esperado) => Assert.Equal(esperado, ContainerValueFunctions.DateKey(valor));

    [Theory]
    [InlineData("100", "100")]
    [InlineData(" -5.25 ", "-5.25")]
    [InlineData("+7", "7")]
    [InlineData(".5", "0.5")]
    [InlineData("1,500", null)]
    [InlineData("1e3", null)]
    [InlineData("1.2.3", null)]
    [InlineData("-", null)]
    [InlineData("abc", null)]
    public void Number_SoloFormatoInvariante(string valor, string? esperado) =>
        Assert.Equal(esperado is null ? null : decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), ContainerValueFunctions.Number(valor));

    [Fact]
    public void InMemory_VacioYConValor()
    {
        var vacio = new ReportFilter("t", ReportFilterOperator.IsNull, Array.Empty<string?>());
        Assert.True(InMemoryReportEngine.Matches(null, vacio, ReportFieldType.Text));
        Assert.True(InMemoryReportEngine.Matches("  ", vacio, ReportFieldType.Text));
        Assert.False(InMemoryReportEngine.Matches("x", vacio, ReportFieldType.Text));
        Assert.True(InMemoryReportEngine.Matches(5m, vacio with { Operator = ReportFilterOperator.IsNotNull }, ReportFieldType.Decimal));
    }
}
