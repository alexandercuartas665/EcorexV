using System.IO.Compression;
using Ecorex.Application.PreciosTransferencia;

namespace Ecorex.Application.Tests;

/// <summary>Revision de Excel adjuntos (RN-PT-44).</summary>
public sealed class PtAnexoExcelTests
{
    private static MemoryStream Libro(params (string Ruta, string Texto)[] partes)
    {
        var m = new MemoryStream();
        using (var z = new ZipArchive(m, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (ruta, texto) in partes) { using var w = new StreamWriter(z.CreateEntry(ruta).Open()); w.Write(texto); }
        }
        m.Position = 0;
        return m;
    }

    [Fact]
    public void EncuentraLoQueNoDeberiaVenir()
    {
        var r = PtAnexoExcel.Revisar(Libro(
            ("xl/workbook.xml", "<workbook><sheets><sheet name=\"Balance\"/><sheet name=\"Otra Empresa\" state=\"hidden\"/></sheets></workbook>"),
            ("xl/vbaProject.bin", "x"),
            ("xl/externalLinks/_rels/externalLink1.xml.rels", "<Relationships><Relationship Target=\"file:///C:/datos/consolidado%20grupo.xlsx\"/></Relationships>"),
            ("xl/worksheets/sheet1.xml", "<worksheet><c><f>#REF!+1</f></c></worksheet>"),
            ("xl/sharedStrings.xml", "<sst><si><t>Saldo con T\u00e9rcera Compa\u00f1\u00eda S.A.</t></si></sst>")), ["Otra Empresa S.A.S.", "Tercera Compania", "Uno"]);
        foreach (var x in new[] { "macros", "Hojas ocultas: \"Otra Empresa\"", "otro cliente de la firma: Otra Empresa S.A.S.", "consolidado grupo.xlsx", "#REF!", "Las celdas nombran a otro cliente de la firma: Tercera Compania" })
        {
            Assert.Contains(r, a => a.Contains(x));
        }
        Assert.Equal(6, r.Count);
    }

    [Fact]
    public void UnLibroLimpioNoAvisa_YUnoDanadoNoLanza()
    {
        Assert.Empty(PtAnexoExcel.Revisar(Libro(("xl/workbook.xml", "<workbook><sheets><sheet name=\"Otras empresas\"/></sheets></workbook>")), ["Otra Empresa"]));
        Assert.Contains("No se pudo revisar", PtAnexoExcel.Revisar(new MemoryStream([1, 2, 3]), []).Single());
        // RN-PT-44: al cliente solo le llega lo tecnico, nunca que el libro nombra a otra empresa.
        Assert.Null(PtAnexoExcel.ParaCliente(PtAnexoExcel.Revisar(Libro(("xl/workbook.xml", "<workbook><sheets><sheet name=\"Otra Empresa\"/></sheets></workbook>")), ["Otra Empresa"])));
        Assert.Contains("No se pudo revisar", PtAnexoExcel.Revisar(Libro(("xl/workbook.xml", "<!DOCTYPE a [<!ENTITY b \"c\">]><a>&b;</a>")), []).Single());
    }

    [Fact]
    public void ValidacionesDeLaMatriz()
    {
        var v = Guid.NewGuid();
        PtMatFila F(int n, string tipo, decimal monto, string? tax = "1", decimal? principal = null, decimal? tasa = null, bool? ded = null, string? met = null, string? pli = null) => new(n, tipo, v, "V", tax, monto, principal, tasa, ded, met, pli);
        IEnumerable<string> C(PtMatCruce c, params PtMatFila[] f) => PtMatrizReglas.Validar(f, 1, c, false).Select(a => a.Codigo);
        var nada = new PtMatCruce(null, null, null);
        Assert.Empty(C(nada, F(2, "36", 100, ded: true, met: "TU", pli: "MO")));
        Assert.Equal(["RN-PT-31", "V1", "V1"], C(nada, F(2, "01", 0, tax: null), F(3, "01", 5)));
        Assert.Equal(["R1125-05", "RN-PT-51", "R1125-05", "R1125-03"], C(nada, F(2, "42", 5, tasa: 650))); // sin principal y sin saldo
        Assert.Equal(["R1125-06", "R1125-07"], C(nada, F(2, "01", 5, met: "PC", pli: "MO"), F(3, "36", 5, ded: true, met: "TU")));
        Assert.Equal(["R1125-04"], C(nada, F(2, "36", 5, ded: false, met: "TU")));
        Assert.Empty(C(new(100, 1, 1), F(2, "36", 101, ded: true)));       // justo en la tolerancia del 1 %
        Assert.Equal(["V2", "V3", "V3"], C(new(100, 2, 3), F(2, "36", 102, ded: true)));
    }
}
