using System.Text;
using System.Xml.Linq;
using ClosedXML.Excel;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>Analisis economico: rango del DUR 1.2.2.2.4.5, indicador, ajuste a la mediana y lo que falta para darlo por completo.</summary>
public sealed class PtAnalisisReglasTests
{
    private const decimal MM = 1_000_000m;
    private static readonly decimal[] Diez = [14.00m, 2.10m, 3.40m, 4.00m, 5.20m, 6.80m, 7.50m, 8.10m, 9.90m, 11.30m];
    private static readonly decimal[] Tasas = [4.9m, 5.4m, 5.8m, 6.1m, 6.5m, 6.9m, 7.3m, 7.8m];
    private static readonly DateOnly Consulta = new(2026, 3, 1);

    private static (decimal, decimal, decimal) Q(IEnumerable<decimal> xs) { var r = PtAnalisisReglas.Rango(xs)!; return (r.Q1, r.Mediana, r.Q3); }

    [Fact]
    public void ElRangoEsElDelDecreto()
    {
        Assert.Equal((4.30m, 7.15m, 9.45m), Q(Diez));
        Assert.Equal((4.00m, 6.80m, 8.10m), Q(Diez.Where(x => x != 14.00m)));
        Assert.Equal((5.70m, 7.00m), (Q(Tasas).Item1, Q(Tasas).Item3));
        Assert.Equal((5.95m, 7.10m), (Q(Tasas.Skip(1)).Item1, Q(Tasas.Skip(1)).Item3));
        Assert.Equal((1.5m, 2m, 2.5m), Q([3, 1, 2]));
        Assert.Equal((1.25m, 1.5m, 1.75m), Q([1, 2]));
        Assert.Null(PtAnalisisReglas.Rango([5]));
        Assert.Equal(4, PtAnalisisReglas.Rango(Diez)!.Pasos.Count);
    }

    [Theory]
    [InlineData("7,15", 7.15)]
    [InlineData("-3.5", -3.5)]
    [InlineData("1.234,56", 1234.56)]
    public void LeeNumeros(string s, double n) { Assert.True(PtAnalisisReglas.TryNumero(s, out var v)); Assert.Equal((decimal)n, v); }

    [Fact]
    public void ElAjusteLlevaALaMediana()
    {
        var b = new PtBaseAnalisis(4700 * MM, 4563 * MM, null, null, false);
        Assert.Equal(3.00m, PtAnalisisReglas.Indicador("MCG", b));
        Assert.Equal(176_625_758m, PtAnalisisReglas.Ajuste("TU", "MCG", 1, true, b, 7.15m, 3m, 5400 * MM)!.Value.Monto);
        Assert.Equal(162_250_936m, PtAnalisisReglas.Ajuste("TU", "MCG", 1, true, b, 6.80m, 3m, 5400 * MM)!.Value.Monto);
        // Con el ajuste aplicado, cada indicador queda en la mediana, sea el tipo un egreso o un ingreso.
        foreach (var pli in new[] { "MCG", "MO", "MB", "MB2", "ROA" })
        {
            foreach (var egreso in new[] { true, false })
            {
                var x = new PtBaseAnalisis(4700 * MM, 4563 * MM, 4563 * MM, 2000 * MM, false);
                var a = PtAnalisisReglas.Ajuste("TU", pli, 1, egreso, x, 7.15m, PtAnalisisReglas.Indicador(pli, x)!.Value, 5400 * MM)!.Value.Monto;
                var y = egreso ? x with { Costos = x.Costos - a, CostoVentas = x.CostoVentas - a } : x with { Ingresos = x.Ingresos + a };
                Assert.InRange(PtAnalisisReglas.Indicador(pli, y)!.Value, 7.14m, 7.16m);
            }
        }
        Assert.Equal(0, PtAnalisisReglas.Ajuste("TU", "MCG", 1, true, b, 2m, 3m, 5400 * MM)!.Value.Monto); // ya favorece a Colombia
        Assert.Null(PtAnalisisReglas.Ajuste("TU", "MCG", 2, true, b, 7.15m, 3m, 5400 * MM)); // parte del exterior
        Assert.Null(PtAnalisisReglas.Ajuste("PU", null, 1, true, b, 7.15m, 3m, 5400 * MM));
        Assert.Equal(200, PtAnalisisReglas.Ajuste("PC", null, 1, true, b, 8m, 10m, 1000)!.Value.Monto);
        Assert.Equal(250, PtAnalisisReglas.Ajuste("PC", null, 1, false, b, 10m, 8m, 1000)!.Value.Monto);
    }

    [Fact]
    public void ElFC3ExigeCriteriosYDescartes()
    {
        string?[] cs = ["a", "b", "c", "d"];
        var ds = PtAnalisisReglas.DescartesTipo;
        Assert.Null(PtAnalisisReglas.FaltaMetodo("TU", "MCG", cs, ds));
        Assert.Contains("obligatorio", PtAnalisisReglas.FaltaMetodo("TU", null, cs, ds));
        Assert.Contains("vac\u00edo", PtAnalisisReglas.FaltaMetodo("PC", "MO", cs, ds));
        Assert.Contains("comparabilidad", PtAnalisisReglas.FaltaMetodo("TU", "MO", ["a", "b", " ", "d"], ds));
        Assert.Contains("PU", PtAnalisisReglas.FaltaMetodo("TU", "MO", cs, ds.Where(x => x.Key != "PU").ToDictionary(x => x.Key, x => x.Value)));
    }

    private static (PtEncargo E, PtAnalisis A) Caso(string tipo = "30")
    {
        var e = new PtEncargo
        {
            TiposDocumentados = tipo,
            Ingresos = 4700 * MM,
            Operaciones = [new() { Orden = 1, Tipo = tipo, Monto = 3000 * MM, Deducible = true }, new() { Orden = 2, Tipo = tipo, Monto = 1000 * MM, Deducible = true }],
        };
        var a = new PtAnalisis { Tipo = tipo, Metodo = "TU", Pli = "MCG", Parte = 1, MetodoEn = DateTimeOffset.UnixEpoch, Costos = 4563 * MM };
        a.Comparables = [.. Diez.Select((v, i) => new PtComparable { Orden = i, Nombre = $"C{i}", Valor = v, Fuente = "Base", FechaConsulta = Consulta })];
        return (e, a);
    }

    private static PtAnalizado Uno(PtEncargo e, PtAnalisis a, int minimo = 2) => PtAnalisisReglas.Todos(e, [a], [], minimo)[0];

    [Fact]
    public void LaConfirmacionSeVenceCuandoCambiaElResultado()
    {
        var (e, a) = Caso();
        var r = Uno(e, a).R;
        Assert.Equal((PtAnalisisEstado.PorConfirmar, false, 176_625_758m, 4000 * MM), (r.Estado, r.Dentro!.Value, r.Propuesto!.Value, r.Tope!.Value));
        (a.ConfirmadoHuella, a.AjusteMonto) = (r.Huella, 176_625_758m);
        Assert.Equal(PtAnalisisEstado.Completo, Uno(e, a).R.Estado);
        a.Comparables = [.. a.Comparables.Reverse()];
        Assert.Equal(PtAnalisisEstado.Completo, Uno(e, a).R.Estado); // el orden no cuenta
        var maximo = a.Comparables.Single(c => c.Valor == 14.00m);
        maximo.Estado = PtComparableEstado.Rechazado;
        r = Uno(e, a).R;
        Assert.Equal((PtAnalisisEstado.Desactualizado, 162_250_936m), (r.Estado, r.Propuesto!.Value));
        maximo.Estado = PtComparableEstado.Aceptado;
        Assert.Equal(PtAnalisisEstado.Completo, Uno(e, a).R.Estado);
        a.Costos = 4400 * MM; // 6,82 %, dentro del rango: no hay nada que confirmar
        Assert.Equal((PtAnalisisEstado.Completo, true, false), (Uno(e, a).R.Estado, Uno(e, a).R.Dentro!.Value, Uno(e, a).R.Confirmado));
    }

    [Fact]
    public void LoQueFalta()
    {
        var (e, a) = Caso();
        Assert.Contains("se necesitan 12", string.Join('|', Uno(e, a, 12).R.Faltas));
        a.Comparables.First().Fuente = null;
        Assert.Contains("RN-PT-65", string.Join('|', Uno(e, a).R.Faltas));
        a.Segmentado = a.BienBasico = true;
        a.FuentePrecio = PtFuentePrecio.PrecioInternoDelGrupo;
        var faltas = string.Join('|', Uno(e, a).R.Faltas);
        foreach (var x in new[] { "RN-PT-71", "RN-PT-62", "RN-PT-63" }) { Assert.Contains(x, faltas); }
        // El tope del ajuste son los egresos con vinculados que se piden como deduccion (RN-PT-69).
        (e, a) = Caso();
        e.Operaciones.First().Deducible = false;
        e.Operaciones.Last().Monto = 100 * MM;
        Assert.Equal((100 * MM, 100 * MM), (Uno(e, a).R.Tope!.Value, Uno(e, a).R.Propuesto!.Value));
        // Con PC, un comparable identico basta.
        (e, a) = Caso();
        (a.Metodo, a.Pli, a.Indicador, a.IndicadorSoporte) = ("PC", null, 2.10m, "Contrato");
        a.Comparables = [a.Comparables.First(c => c.Valor == 2.10m)];
        var r = Uno(e, a).R;
        Assert.Equal((PtAnalisisEstado.Completo, 2.10m), (r.Estado, r.Unico!.Value));
    }

    [Fact]
    public void ElPrestamoNoCalculaAjuste()
    {
        var (e, a) = Caso("42");
        e.Operaciones = [new() { Orden = 1, Tipo = "42", Monto = 95 * MM, Principal = 1800 * MM, Tasa = 7.4m, Deducible = true }];
        (a.OperacionId, a.Metodo, a.MetodoEn) = (e.Operaciones.First().Id, null, null);
        a.Comparables = [.. Tasas.Select((v, i) => new PtComparable { Orden = i, Nombre = $"T{i}", Valor = v, Fuente = "Base", FechaConsulta = Consulta })];
        Assert.Contains("el plazo", string.Join('|', Uno(e, a).R.Faltas));
        (a.PlazoMeses, a.Garantia, a.Calificacion, a.Solvencia) = (36, "Sin garantia", "BB", "Buena");
        var z = Uno(e, a);
        Assert.Equal((PtAnalisisEstado.PorConfirmar, false, null, $"42:{e.Operaciones.First().Id:N}"), (z.R.Estado, z.R.Dentro!.Value, z.R.Propuesto, z.Clave));
        a.ConfirmadoHuella = z.R.Huella;
        Assert.True(Uno(e, a).R.Completo);
        a.Garantia = "Pagare";
        Assert.Equal(PtAnalisisEstado.Desactualizado, Uno(e, a).R.Estado);
    }

    [Fact]
    public void LasCasillasDelXml()
    {
        var (e, a) = Caso();
        e.Vinculados = [new PtEncargoVinculado { Orden = 1, Nombre = "Muestra AG", Pais = "Suiza", TipoVinculacion = 1, TaxId = "1", Ciudad = "Basilea" }];
        foreach (var o in e.Operaciones) { (o.VinculadoId, o.Metodo, o.Pli) = (e.Vinculados.First().Id, "TU", "MCG"); }
        (a.ConfirmadoHuella, a.AjusteMonto) = (Uno(e, a).R.Huella, 176_625_758m);
        List<XElement> Items(PtOpcionesAnalisis op)
        {
            var zs = PtAnalisisReglas.Todos(e, [a], [], 2);
            var xml = Pt1125.Xml(new(1, 1, new DateTime(2026, 7, 15), 2025, false), Pt1125.Registros(e, false, Pt1125.PaisesBase, analisis: zs, opciones: op));
            return XDocument.Load(new MemoryStream(xml)).Root!.Elements("item").ToList();
        }
        var x = Items(new());
        Assert.Equal(["3.000", "3.000", "2", "2", "4.300", "7.150", "9.450", "1", "176625758"], new[] { "spos", "apos", "globseg", "tiprang", "liminp", "med", "limsup", "paranlz", "ajuste" }.Select(k => x[0].Attribute(k)?.Value));
        Assert.Null(x[1].Attribute("ajuste"));
        x = Items(new(AjusteRepartido: true));
        Assert.Equal(["132469318", "44156440"], x.Select(i => i.Attribute("ajuste")!.Value));
        a.AjusteMonto = 5;
        a.ConfirmadoHuella = "vieja";
        Assert.All(Items(new()), i => Assert.Null(i.Attribute("ajuste"))); // sin confirmar no se declara
    }

    [Fact]
    public void ElExcelDeLaBusqueda()
    {
        static byte[] Libro(params object?[][] filas)
        {
            using var w = new XLWorkbook();
            var h = w.AddWorksheet();
            for (var f = 0; f < filas.Length; f++) { for (var c = 0; c < filas[f].Length; c++) { h.Cell(f + 1, c + 1).Value = XLCellValue.FromObject(filas[f][c]); } }
            using var s = new MemoryStream();
            w.SaveAs(s);
            return s.ToArray();
        }
        var (filas, errores) = PtComparablesExcel.Leer(Libro(["Compa\u00f1\u00eda", "2023", "2024", "Fuente", "Fecha de consulta"], ["Uno", 4.1, 4.3, "Base", new DateTime(2026, 3, 1)], ["Dos", "5,2", null, null, null]));
        Assert.Empty(errores);
        Assert.Equal([new("Uno", 4.2m, "2023=4.1;2024=4.3", "Base", Consulta), new("Dos", 5.2m, "2023=5.2", null, null)], filas);
        Assert.Contains("Fila 2", PtComparablesExcel.Leer(Libro(["Comparable", "Valor"], ["Uno", "n/a"])).Errores[0]);
        Assert.Contains("Comparable", PtComparablesExcel.Leer(Libro(["Algo", "Valor"], ["Uno", 1])).Errores[0]);
        Assert.NotEmpty(PtComparablesExcel.Leer(Encoding.ASCII.GetBytes("no es un libro")).Errores);
    }
}
