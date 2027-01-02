using ClosedXML.Excel;
using Ecorex.Application.PreciosTransferencia;

namespace Ecorex.Application.Tests;

/// <summary>Plantilla Excel de la matriz (casos C08 y NR09 del manual): lo que se escribe se lee igual y un libro malo no pasa.</summary>
public sealed class PtMatrizExcelTests
{
    private static readonly Guid Ref = Guid.Parse("01a2b7aa-7e8f-7d9f-bda3-fcf0c7e46b74");

    private static PtMatLibro Libro() => new("ENC-25-001",
        [new("Grupo Demo Holdings", "Panam\u00e1", 1, "155-1", "Panam\u00e1"), new("Demo Trading", "Estados Unidos", 5, null, null)],
        [new(2, Ref, "Grupo Demo Holdings", "42", 95_000_000, 1_800_000_000, 6.8m, true, 1_650_000_000), new(3, null, "Demo Trading", "36", 3_100_000_000, null, null, false), new(4, null, "Demo Trading", "61", 7_000_000, null, null, null, null, 2)],
        [new("Arrendamientos", 40_000_000)],
        new Dictionary<string, decimal> { ["ingresos"] = 4_700_000_000, ["egresosVinc"] = 2_000_000_000 });

    private static byte[] Cambiar(Action<XLWorkbook> cambio)
    {
        using var w = new XLWorkbook(new MemoryStream(PtMatrizExcel.Escribir(Libro())));
        cambio(w);
        using var s = new MemoryStream();
        w.SaveAs(s);
        return s.ToArray();
    }

    [Fact]
    public void LoQueSeEscribeSeLeeIgual()
    {
        var a = Libro();
        var b = PtMatrizExcel.Leer(PtMatrizExcel.Escribir(a));
        Assert.Empty(b.Errores);
        Assert.Equal(a.Codigo, b.Codigo);
        Assert.Equal(10, b.Hojas.Count);
        Assert.Equal(a.Vinculados, b.Vinculados);
        Assert.Equal(a.Operaciones, b.Operaciones);
        Assert.Equal(a.OtrosIngresos, b.OtrosIngresos);
        Assert.Equal(a.Cuadre, b.Cuadre);
    }

    [Fact]
    public void AceptaLoQueEscribeUnaPersona()
    {
        var m = PtMatrizExcel.Leer(Cambiar(w =>
        {
            var h = w.Worksheet("02 Reporte Operaciones");
            h.Cell("B2").Value = 42;
            h.Cell("D2").Value = "$ 4.400.000.000";
            h.Cell("E2").Value = 0.072;
            h.Cell("E2").Style.NumberFormat.Format = "0.0%";
            h.Cell("A3").Value = " demo trading ";
        }));
        Assert.Empty(m.Errores);
        Assert.Equal((4_400_000_000m, 7.2m), (m.Operaciones[0].Principal, m.Operaciones[0].Tasa));
        Assert.Equal("36", m.Operaciones[1].Tipo);
    }

    [Fact]
    public void DiceLaCeldaDeCadaError()
    {
        var m = PtMatrizExcel.Leer(Cambiar(w =>
        {
            var h = w.Worksheet("02 Reporte Operaciones");
            h.Cell("A2").Value = "Nadie";
            h.Cell("B3").Value = "99";
            h.Cell("C2").Value = "mucho";
            h.Cell("D3").Value = 5;
            h.Cell("F3").Value = "quiz\u00e1s";
            w.Worksheet("09 Garant\u00edas").Delete();
        }));
        foreach (var x in new[] { "A2", "B3", "C2", "F3", "Faltan hojas de la plantilla: 09" }) { Assert.Contains(m.Errores, e => e.Contains(x)); }
        Assert.Equal(9, m.Hojas.Count);
    }

    [Theory]
    [InlineData("C2", -5)]
    [InlineData("C2", 0)]
    [InlineData("D3", 100)]
    public void NoAceptaMontosImposibles(string celda, int valor)
        => Assert.Contains(PtMatrizExcel.Leer(Cambiar(w => w.Worksheet("02 Reporte Operaciones").Cell(celda).Value = valor)).Errores, e => e.Contains(celda));

    [Fact]
    public void UnArchivoQueNoEsLaPlantilla_NoLanza()
    {
        Assert.Contains("No se pudo leer", PtMatrizExcel.Leer([1, 2, 3]).Errores.Single());
        Assert.Contains("supera 10 MB", PtMatrizExcel.Leer(new byte[PtMatrizExcel.MaxBytes + 1]).Errores.Single());
        using var w = new XLWorkbook();
        w.AddWorksheet("Otra cosa");
        using var s = new MemoryStream();
        w.SaveAs(s);
        Assert.Contains("Faltan hojas", PtMatrizExcel.Leer(s.ToArray()).Errores.Single());
    }

    [Fact]
    public void NVC01_ColumnasEnOtroOrden_YSinUnaObligatoria()
    {
        var movida = PtMatrizExcel.Leer(Cambiar(w => w.Worksheet("02 Reporte Operaciones").Column(1).InsertColumnsBefore(1)));
        Assert.Empty(movida.Errores);
        Assert.Equal(Libro().Operaciones, movida.Operaciones);
        Assert.Equal("BCDEFGHIJ", movida.Letras);
        var sin = PtMatrizExcel.Leer(Cambiar(w => w.Worksheet("01 Vinculados").Column(4).Delete()));
        Assert.Contains("falta la columna \"Tax ID\"", sin.Errores.Single());
        Assert.Empty(sin.Operaciones);
    }

    [Fact]
    public void UnaPlantillaAnterior_SinSaldoNiNaturaleza_SeSigueLeyendo()
    {
        var m = PtMatrizExcel.Leer(Cambiar(w => w.Worksheet("02 Reporte Operaciones").Columns(8, 9).Delete()));
        Assert.Empty(m.Errores);
        Assert.Equal((3, null, null), (m.Operaciones.Count, m.Operaciones[0].Saldo, m.Operaciones[2].Naturaleza));
    }
}
