using ClosedXML.Excel;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>Calidad, huella de emision y acuses.</summary>
public class PtEmisionReglasTests
{
    private static readonly DateOnly Publicada = new(2026, 7, 15), Hoy = new(2026, 9, 9);
    private static PtHallazgo H(PtSeveridad s, PtHallazgoEstado e = PtHallazgoEstado.Abierto) => new() { Severidad = s, Estado = e };

    [Fact]
    public void Semaforo_SoloCuentaLoNoResuelto()
    {
        Assert.Equal(PtColor.Verde, PtEmisionReglas.Semaforo([]));
        Assert.Equal(PtColor.Verde, PtEmisionReglas.Semaforo([H(PtSeveridad.A, PtHallazgoEstado.Cerrado), H(PtSeveridad.B, PtHallazgoEstado.Aceptado), H(PtSeveridad.C)]));
        Assert.Equal(PtColor.Amarillo, PtEmisionReglas.Semaforo([H(PtSeveridad.B, PtHallazgoEstado.Parcial)]));
        Assert.Equal(PtColor.Rojo, PtEmisionReglas.Semaforo([H(PtSeveridad.B), H(PtSeveridad.A, PtHallazgoEstado.Parcial)]));
        Assert.Equal("A 1 \u00b7 B 0 \u00b7 C 1 \u00b7 D 0", PtEmisionReglas.Conteo([H(PtSeveridad.A), H(PtSeveridad.B, PtHallazgoEstado.Cerrado), H(PtSeveridad.C)]));
    }

    [Theory]
    [InlineData("120123", "900123451", 2025, "2026-09-09", 0)]
    [InlineData("120123", "900.123.451", 2025, "2026-07-15", 0)]
    [InlineData("12A", "900123451", 2025, "2026-09-09", 1)]
    [InlineData("", "", null, null, 4)]
    [InlineData("120123", "800111222", 2024, "2026-09-10", 3)]
    [InlineData("120123", "900123451", 2025, "2026-07-14", 1)]
    public void Acuse_SeComparaConLaObligacion(string numero, string nit, int? anio, string? fecha, int faltas)
        => Assert.Equal(faltas, PtEmisionReglas.Revisar(new(numero, nit, anio, fecha is null ? null : DateOnly.Parse(fecha, System.Globalization.CultureInfo.InvariantCulture)), "120", "900123451", 2025, Publicada, Hoy).Count);

    [Fact]
    public void Acuse_AceptaElNitConSuDigito_YElCorreoNoLlevaNumero()
    {
        Assert.Empty(PtEmisionReglas.Revisar(new("1", "900123451" + PtCalendario.DigitoVerificacion("900123451"), 2025, Hoy), "120", "900123451", 2025, Publicada, Hoy));
        Assert.Empty(PtEmisionReglas.Revisar(new(null, "900123451", 2025, Hoy), PtEmisionReglas.PorCorreo, "900123451", 2025, Publicada, Hoy));
    }

    [Fact]
    public void PaisPorPais_NotificaDentroDel120SoloSiDeclara()
    {
        Assert.Null(PtEmisionReglas.Formulario(PtObligacion.CBC, false, true));
        Assert.Equal(PtEmisionReglas.PorCorreo, PtEmisionReglas.Formulario(PtObligacion.CBC, false, false)!.Value.Codigo);
        Assert.Equal("CBC", PtEmisionReglas.Formulario(PtObligacion.CBC, true, true)!.Value.Codigo);
    }

    [Fact]
    public void Huella_DiceQueCambio_YVolverAGenerarNoCorrige()
    {
        Dictionary<string, string> a = new() { ["la matriz"] = "1", [PtEmisionReglas.Paquete] = "1:G" };
        Dictionary<string, string> b = new(a) { [PtEmisionReglas.Paquete] = "2:G" };
        Assert.Equal([PtEmisionReglas.Paquete], PtEmisionReglas.Cambios(a, b));
        Assert.False(PtEmisionReglas.Corrige(a, b));
        Assert.True(PtEmisionReglas.Corrige(a, new Dictionary<string, string>(b) { ["la matriz"] = "2" }));
        Assert.Equal(PtEmisionReglas.HuellaRevision(a, []), PtEmisionReglas.HuellaRevision(b, []));
        Assert.NotEqual(PtEmisionReglas.HuellaRevision(a, []), PtEmisionReglas.HuellaRevision(a, [H(PtSeveridad.C)]));
    }

    [Fact]
    public void Archivos_NoEjecutanLoQueTraeElTexto()
    {
        var html = PtEmisionReglas.Html("T", "S", [("Uno", "<script>x</script>\n\n| A | B |\n| 1 | <b> |")]);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("<td>&lt;b&gt;</td>", html);
        using var wb = new XLWorkbook(new MemoryStream(PtEmisionReglas.Libro([("Hoja", ["A"], [["=1+1"]])])));
        Assert.False(wb.Worksheet(1).Cell(2, 1).HasFormula);
        Assert.Equal("=1+1", wb.Worksheet(1).Cell(2, 1).GetString());
    }
}
