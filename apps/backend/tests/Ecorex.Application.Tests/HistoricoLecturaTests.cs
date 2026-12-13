using Ecorex.Application.Historicos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Lectura de archivos del Historico (ADR-0232): lo que no se entiende se rechaza, nunca se adivina mal.</summary>
public sealed class HistoricoLecturaTests
{
    [Theory]
    [InlineData("1.234,56", true, "1234.56")]
    [InlineData("1234,5", true, "1234.5")]
    [InlineData("$ 1.234.567", true, "1234567")]
    [InlineData("-3", true, "-3")]
    [InlineData("(1.500,00)", true, "-1500")]
    [InlineData("1,234.56", false, "1234.56")]
    [InlineData("12.5", false, "12.5")]
    [InlineData("12.5", true, null)]
    [InlineData("1,5", false, null)]
    [InlineData("1.23.456", true, null)]
    [InlineData("abc", true, null)]
    [InlineData("1e5", false, null)]
    public void Numeros(string texto, bool coma, string? esperado)
    {
        var ok = HistoricoInterprete.TryNumero(texto, coma, out var v);
        Assert.Equal(esperado is not null, ok);
        if (ok) { Assert.Equal(decimal.Parse(esperado!, System.Globalization.CultureInfo.InvariantCulture), v); }
    }

    [Theory]
    [InlineData("2026-12-10", false, "2026-12-10")]
    [InlineData("2026-12-10T08:30:00Z", false, "2026-12-10")]
    [InlineData("10/12/2026", false, "2026-12-10")]
    [InlineData("12/10/2026", true, "2026-12-10")]
    [InlineData("5/1/26 14:00", false, "2026-01-05")]
    [InlineData("20261210", false, "2026-12-10")]
    [InlineData("31/02/2026", false, null)]
    [InlineData("13/13/2026", false, null)]
    [InlineData("ayer", false, null)]
    [InlineData("10/12", false, null)]
    public void Fechas(string texto, bool mesPrimero, string? esperado)
    {
        var ok = HistoricoInterprete.TryFecha(texto, mesPrimero, out var f);
        Assert.Equal(esperado is not null, ok);
        if (ok) { Assert.Equal(DateOnly.Parse(esperado!), f); }
    }

    [Fact]
    public void Deduce_el_decimal_y_el_orden_de_la_fecha()
    {
        Assert.True(HistoricoInterprete.DetectarComaDecimal(["10", "2,5", "1.000"]));
        Assert.False(HistoricoInterprete.DetectarComaDecimal(["10", "2.5"]));
        Assert.False(HistoricoInterprete.DetectarComaDecimal(["1,234.50"]));
        // "1.234" no dice nada por si solo: manda el valor por defecto.
        Assert.True(HistoricoInterprete.DetectarComaDecimal(["1.234"]));
        Assert.False(HistoricoInterprete.DetectarComaDecimal(["1.234"], sinPistas: false));
        Assert.True(HistoricoInterprete.DetectarMesPrimero(["01/02/2026", "12/25/2026"]));
        Assert.False(HistoricoInterprete.DetectarMesPrimero(["01/02/2026", "25/12/2026"]));
        Assert.False(HistoricoInterprete.DetectarMesPrimero(["2026-12-25"]));
    }

    [Fact]
    public void Lee_csv_con_comillas_y_saltos_dentro()
    {
        var filas = HistoricoCsv.Leer(new StringReader("a;b;c\r\n\"x;1\";\"dice \"\"hola\"\"\";\"dos\nlineas\"\n\n1;;3"), ';').ToList();
        Assert.Equal(3, filas.Count);
        Assert.Equal(["x;1", "dice \"hola\"", "dos\nlineas"], filas[1]);
        Assert.Equal(["1", "", "3"], filas[2]);
        Assert.Equal('\t', HistoricoCsv.DetectarSeparador("a\tb\tc,d"));
    }

    [Fact]
    public void Reconoce_los_encabezados_y_junta_factura_con_linea()
    {
        var s = HistoricoPapeles.Sugerir(["FECHA_FACTURA", "No.", "Factura", "L\u00ednea", "C\u00f3digo Art\u00edculo", "Cantidad", "Almac\u00e9n", "Otra"]);
        Assert.Equal(["FECHA_FACTURA"], s["fecha"]);
        Assert.Equal(["Factura", "L\u00ednea"], s["documento"]);
        Assert.Equal(["C\u00f3digo Art\u00edculo"], s["articulo"]);
        Assert.Equal(["Almac\u00e9n"], s["bodega"]);
        Assert.False(s.ContainsKey("precio"));
        Assert.Equal(["Art\u00edculo"], new HistoricoMapeo { Columnas = HistoricoPapeles.Sugerir(["Fecha", "Factura", "Cantidad"]) }.Faltantes());
    }

    [Fact]
    public void Un_libro_de_excel_se_lee_igual_que_un_csv()
    {
        var xlsx = Path.GetTempFileName();
        var csv = Path.GetTempFileName();
        try
        {
            using (var libro = new ClosedXML.Excel.XLWorkbook())
            {
                var h = libro.AddWorksheet("Ventas");
                h.Cell(1, 1).Value = "Fecha"; h.Cell(1, 2).Value = "Factura"; h.Cell(1, 3).Value = "Articulo"; h.Cell(1, 4).Value = "Cantidad";
                h.Cell(2, 1).Value = new DateTime(2026, 12, 10); h.Cell(2, 2).Value = 900123456; h.Cell(2, 3).Value = "Tornillo; 1/2\""; h.Cell(2, 4).Value = 1234.5;
                // La fila 3 queda vacia a proposito.
                h.Cell(4, 1).Value = new DateTime(2026, 12, 11); h.Cell(4, 2).Value = "F2"; h.Cell(4, 3).Value = "Tuerca"; h.Cell(4, 4).Value = -2;
                using var s = File.Create(xlsx);
                libro.SaveAs(s);
            }
            Assert.True(HistoricoExcel.EsLibro(xlsx));
            HistoricoExcel.ACsv(xlsx, csv);
            Assert.False(HistoricoExcel.EsLibro(csv));
            Assert.Equal(["Fecha;Factura;Articulo;Cantidad", "2026-12-10;900123456;\"Tornillo; 1/2\"\"\";1234,5", "2026-12-11;F2;Tuerca;-2"], File.ReadAllLines(csv));
        }
        finally { File.Delete(xlsx); File.Delete(csv); }
    }

    [Fact]
    public void Un_identificador_de_dos_columnas_necesita_las_dos()
    {
        var m = new HistoricoMapeo { Columnas = new() { ["fecha"] = ["F"], ["documento"] = ["D", "L"], ["articulo"] = ["A"], ["cantidad"] = ["C"] } };
        var i = new HistoricoInterprete(m, ["F", "D", "L", "A", "C"]);
        Assert.Equal("F1-2", i.Leer(["2026-01-01", "F1", "2", "X", "1"], out _)!.Documento);
        Assert.Null(i.Leer(["2026-01-01", "F1", "", "X", "1"], out var motivo));
        Assert.Contains("factura", motivo);
        // Misma factura y linea aunque cambien las mayusculas.
        Assert.Equal(i.Leer(["2026-01-01", "f1", "2", "X", "1"], out _)!.Clave, i.Leer(["2026-01-01", "F1", "2", "X", "1"], out _)!.Clave);
    }
}
