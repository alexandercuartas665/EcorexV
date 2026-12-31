using System.Text;
using System.Xml.Linq;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>Formato 1125 v13 (Anexo T6.3). Casos del manual que cubren: D04, D05, D06, D07, D08, S14, OP01, OP02 y OP03.</summary>
public sealed class Pt1125Tests
{
    private const decimal MM = 1_000_000m;
    private static readonly Pt1125Cabeza Cabeza = new(1, 1, new DateTime(2026, 7, 15, 9, 0, 0), 2025, false);

    private static PtEncargo Encargo()
    {
        var a = new PtEncargoVinculado { Orden = 1, Nombre = "Muestra Chemicals AG", Pais = "Suiza", TipoVinculacion = 1, TaxId = "CHE-101.202.303", Ciudad = "Basilea" };
        var b = new PtEncargoVinculado { Orden = 2, Nombre = "Muestra Brasil & Cia", Pais = "Brasil", TipoVinculacion = 5, TaxId = "BR-112", Ciudad = "S\u00e3o Paulo - SP" };
        return new PtEncargo
        {
            AnioGravable = 2025,
            TiposDocumentados = "30,01",
            CostosCompartidos = false,
            Vinculados = [a, b],
            Operaciones =
            [
                new() { Orden = 1, Tipo = "30", VinculadoId = a.Id, Monto = 5400 * MM, Metodo = "TU", Pli = "MCG", Deducible = true },
                new() { Orden = 2, Tipo = "42", VinculadoId = a.Id, Monto = 95 * MM, Principal = 1800 * MM, Saldo = 1650 * MM, Tasa = 6.8m, Metodo = "PC", Deducible = true },
                new() { Orden = 3, Tipo = "01", VinculadoId = b.Id, Monto = 1700 * MM, Metodo = "TU", Pli = "MO" },
            ],
        };
    }

    private static IReadOnlyList<Pt1125Registro> Registros(PtEncargo e, bool? cas87 = false) => Pt1125.Registros(e, cas87, Pt1125.PaisesBase);

    private static List<string> Incumplen(PtEncargo e, bool? cas87 = false)
        => Pt1125.Chequear(e, Registros(e, cas87), PtMatrizReglas.Validar(PtMatrizReglas.Filas(e), new PtMatCruce(null, null, null), false), Pt1125.PaisesBase)
            .Where(c => c.Estado == PtChequeoEstado.Incumple).Select(c => c.Codigo).ToList();

    private static List<string> Archivo(byte[] xml, PtEncargo e, string? nombre = null)
        => Pt1125Archivo.Revisar(xml, nombre ?? Pt1125.Nombre(Cabeza), Registros(e), 2025, false).Where(c => c.Estado == PtChequeoEstado.Incumple).Select(c => c.Codigo).ToList();

    [Fact]
    public void D04_TotalesNombreYXml()
    {
        var rs = Registros(Encargo());
        Assert.Equal(new Pt1125Totales(3, 1700 * MM, 5495 * MM, 0, 0, 1650 * MM, 0), Pt1125.Totales(rs));
        Assert.Equal("Dmuisca_010112513202600000001.xml", Pt1125.Nombre(Cabeza));
        var xml = Pt1125.Xml(Cabeza, rs);
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"iso-8859-1\"", Encoding.Latin1.GetString(xml), StringComparison.OrdinalIgnoreCase);
        var doc = XDocument.Load(new MemoryStream(xml));
        Assert.Equal(["Ano", "CodCpt", "Formato", "Version", "NumEnvio", "FecEnvio", "FecInicial", "FecFinal", "ValorTotal", "CantReg"], doc.Root!.Element("Cab")!.Elements().Select(x => x.Name.LocalName));
        Assert.Equal(("7195000000", "2026-07-15T09:00:00"), (doc.Root.Element("Cab")!.Element("ValorTotal")!.Value, doc.Root.Element("Cab")!.Element("FecEnvio")!.Value));
        var prestamo = doc.Root.Elements("item").ElementAt(1);
        Assert.Equal(["tdoc", "nid", "raz", "tipvinc", "top", "pais", "ciudad", "monto", "cosdedren", "montoprin", "saldoprin", "met", "spos", "apos", "reest", "accost"], prestamo.Attributes().Select(x => x.Name.LocalName));
        Assert.Equal(("42", "CHE101202303", "756", "6.800", "1650000000"), (prestamo.Attribute("tdoc")!.Value, prestamo.Attribute("nid")!.Value, prestamo.Attribute("pais")!.Value, prestamo.Attribute("spos")!.Value, prestamo.Attribute("saldoprin")!.Value));
        Assert.Equal(("SAO PAULO SP", "Muestra Brasil & Cia"), (doc.Root.Elements("item").Last().Attribute("ciudad")!.Value, doc.Root.Elements("item").Last().Attribute("raz")!.Value));
    }

    [Fact]
    public void ValorTotal_PuedeSumarLaCasillaPais()
    {
        var rs = Registros(Encargo());
        var doc = XDocument.Load(new MemoryStream(Pt1125.Xml(Cabeza with { TotalPorPais = true }, rs)));
        Assert.Equal((756 + 756 + 76).ToString(), doc.Root!.Element("Cab")!.Element("ValorTotal")!.Value);
    }

    [Fact]
    public void D05_SinIdentificacionFiscal_Documento43ConSerieSeguida()
    {
        var e = Encargo();
        foreach (var v in e.Vinculados) { v.TaxId = null; }
        Assert.Contains("R1125-11", Incumplen(e));
        foreach (var v in e.Vinculados) { v.SinIdMotivo = "En su pais no se expide"; }
        Pt1125.Numerar(e);
        Assert.Equal([("43", "444444001"), ("43", "444444001"), ("43", "444444002")], Registros(e).Select(r => (r["tdoc"], r["nid"])));
        Assert.Empty(Incumplen(e));
        e.Vinculados.First().TaxId = "CHE-1";
        Pt1125.Numerar(e);
        Assert.Equal([("42", "CHE1"), ("42", "CHE1"), ("43", "444444001")], Registros(e).Select(r => (r["tdoc"], r["nid"])));
    }

    [Fact]
    public void BajoElTope_ElMetodoYElIndicadorSonOpcionales()
    {
        var e = Encargo(); // el 42 no se documenta
        e.TiposDocumentados = "30";
        List<(string, string, string)> Filas(PtOpcionesAnalisis? op) => Pt1125.Registros(e, false, Pt1125.PaisesBase, opciones: op).Select(r => (r["top"], r["met"], r["indrent"])).ToList();
        Assert.Equal([("30", "TU", "MCG"), ("42", "PC", ""), ("01", "TU", "MO")], Filas(null));
        var sin = new PtOpcionesAnalisis(MetodoBajoTope: false);
        Assert.Equal([("30", "TU", "MCG"), ("42", "", ""), ("01", "", "")], Filas(sin));
        // El archivo sin las dos casillas pasa sus propias reglas y conserva la tasa del prestamo.
        var rs = Pt1125.Registros(e, false, Pt1125.PaisesBase, opciones: sin);
        Assert.Equal("6.800", rs[1]["spos"]);
        Assert.DoesNotContain(Pt1125Archivo.Revisar(Pt1125.Xml(Cabeza, rs), Pt1125.Nombre(Cabeza), rs, 2025, false), c => c.Estado == PtChequeoEstado.Incumple);
        string Regla13(IReadOnlyList<Pt1125Registro> x) => Pt1125.Chequear(e, x, PtMatrizReglas.Validar(PtMatrizReglas.Filas(e), new PtMatCruce(null, null, null), false), Pt1125.PaisesBase).Single(c => c.Codigo == "R1125-13").Detalle;
        Assert.Contains("con m\u00e9todo", Regla13(Registros(e)));
        Assert.Contains("sin m\u00e9todo", Regla13(rs));
    }

    [Fact]
    public void ReglasQueImpidenGenerar()
    {
        Assert.Empty(Incumplen(Encargo()));
        Probar("R1125-03", e => Op(e, "30").Deducible = null);
        Probar("R1125-05", e => Op(e, "42").Saldo = null);
        Probar("R1125-05", e => Op(e, "42").Tasa = null);
        Probar("R1125-04", e => Op(e, "30").Deducible = false); // conserva metodo e indicador
        Probar("R1125-06", e => Op(e, "42").Pli = "MB");
        Probar("R1125-07", e => Op(e, "30").Pli = null);
        Probar("R1125-01", e => { Op(e, "01").Metodo = Op(e, "01").Pli = null; Op(e, "01").Tipo = "61"; });
        Probar("R1125-02", e => Op(e, "30").Naturaleza = 1);
        Probar("V1", e => Op(e, "30").Monto = 0);
        Probar("RN-PT-31", e => e.Vinculados.First().Ciudad = null);
        Probar("RN-PT-31", e => e.Vinculados.First().Pais = "Atlantida");
        Probar("R1125-12", e => e.Vinculados.First().TipoVinculacion = 6);
        Probar("R1125-87/88", e => e.CostosCompartidos = null);
        Assert.Contains("R1125-87/88", Incumplen(Encargo(), cas87: null));

        static PtEncargoOperacion Op(PtEncargo e, string tipo) => e.Operaciones.First(o => o.Tipo == tipo);
        static void Probar(string codigo, Action<PtEncargo> danar)
        {
            var e = Encargo();
            danar(e);
            Assert.Contains(codigo, Incumplen(e));
        }
    }

    [Fact]
    public void ZonaFrancaYPersonaNatural()
    {
        var e = Encargo();
        var (zf, natural) = (e.Vinculados.First(), e.Vinculados.Last());
        (zf.TipoVinculacion, zf.Pais, zf.TaxId) = (6, "Colombia (zona franca)", "900.123.456-8");
        (natural.Persona, natural.PrimerApellido, natural.PrimerNombre) = (PtPersona.Natural, "Silva", "Joao");
        Assert.Empty(Incumplen(e));
        var rs = Registros(e);
        Assert.Equal(("31", "900123456", "170"), (rs[0]["tdoc"], rs[0]["nid"], rs[0]["pais"]));
        Assert.Equal(("", "Silva", "Joao"), (rs[2]["raz"], rs[2]["apl1"], rs[2]["nom1"]));
        natural.PrimerApellido = null;
        Assert.Contains("RN-PT-31", Incumplen(e));
    }

    [Fact]
    public void Tipo61_YEgresoNoDeducible_NoLlevanLoDemas()
    {
        var e = Encargo();
        var o = e.Operaciones.Last();
        (o.Tipo, o.Naturaleza, o.Metodo, o.Pli) = ("61", 2, null, null);
        var p = e.Operaciones.First(x => x.Tipo == "42");
        (p.Deducible, p.Metodo) = (false, null);
        Assert.Empty(Incumplen(e));
        var rs = Registros(e);
        Assert.Equal(("2", "", ""), (rs[2]["natdeope"], rs[2]["met"], rs[2]["cosdedren"]));
        Assert.Equal(("NO", "", "", ""), (rs[1]["cosdedren"], rs[1]["montoprin"], rs[1]["saldoprin"], rs[1]["spos"]));
        Assert.Empty(Archivo(Pt1125.Xml(Cabeza, rs), e));
    }

    [Fact]
    public void OP01_OP02_ElArchivoPropioPasa_HastaQueCambiaLaMatriz()
    {
        var e = Encargo();
        var xml = Pt1125.Xml(Cabeza, Registros(e));
        Assert.Empty(Archivo(xml, e));
        e.Operaciones.First().Monto += 1;
        Assert.Equal(["X15"], Archivo(xml, e));
    }

    [Fact]
    public void OP03_UnArchivoDeOtroSistema()
    {
        var e = Encargo();
        var doc = XDocument.Load(new MemoryStream(Pt1125.Xml(Cabeza, Registros(e))));
        doc.Root!.Elements("item").First().SetAttributeValue("cosdedren", "5400000000");
        doc.Root.Elements("item").Last().SetAttributeValue("tdoc", "43");
        doc.Root.Element("Cab")!.SetElementValue("CantReg", 9);
        var utf8 = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?>" + doc.Root);
        Assert.Equal(["X02", "R1125-03", "R1125-11", "R1125-14", "X15"], Archivo(utf8, e));
        Assert.Contains("X03", Archivo(utf8, e, "1125.xml"));
    }

    [Theory]
    [InlineData("7.125", "8.250", "9.375", null)]
    [InlineData("8.250", "8.250", "8.250", null)]
    [InlineData("-9.375", "-8.250", "1.000", null)]
    [InlineData("9.375", "8.250", "7.125", "con inferior 9.375, mediana 8.250, superior 7.125")]
    [InlineData("-7.125", "-8.250", "-9.375", "con inferior -7.125, mediana -8.250, superior -9.375")]
    [InlineData("7.125", "", "9.375", "sin mediana")]
    public void X17_ElRangoVaEnOrden(string inferior, string mediana, string superior, string? detalle)
    {
        var e = Encargo();
        var doc = XDocument.Load(new MemoryStream(Pt1125.Xml(Cabeza, Registros(e))));
        var item = doc.Root!.Elements("item").First();
        void Poner(string pos, string neg, string v) { if (v.Length > 0) { item.SetAttributeValue(v[0] == '-' ? neg : pos, v.TrimStart('-')); } }
        item.SetAttributeValue("tiprang", "2");
        Poner("liminp", "liminn", inferior);
        Poner("med", "medn", mediana);
        Poner("limsup", "limsun", superior);
        var x17 = Pt1125Archivo.Revisar(Encoding.UTF8.GetBytes(doc.Root.ToString()), "x.xml", Registros(e), 2025, false).Single(c => c.Codigo == "X17");
        Assert.Equal(detalle is null ? PtChequeoEstado.Cumple : PtChequeoEstado.Incumple, x17.Estado);
        if (detalle is not null) { Assert.EndsWith(detalle, x17.Detalle); }
    }

    [Theory]
    [InlineData("no es xml")]
    [InlineData("<?xml version=\"1.0\"?><!DOCTYPE mas [<!ENTITY a SYSTEM \"file:///c:/windows/win.ini\">]><mas>&a;</mas>")]
    public void UnArchivoMalo_NoLanzaNiResuelveEntidades(string texto)
        => Assert.Contains("X01", Archivo(Encoding.UTF8.GetBytes(texto), Encargo()));

    [Fact]
    public void CodigosDePais()
    {
        var (error, normal) = Pt1125.NormalizarPaises("Atlantida=77; Suiza=999\nBrasil=076");
        Assert.Null(error);
        Assert.Equal("Atlantida=077; Suiza=999", normal); // el de Brasil es el inicial
        Assert.Equal(("077", "999", "076"), (Pt1125.Paises(normal)["atlantida"], Pt1125.Paises(normal)["Suiza"], Pt1125.Paises(normal)["Brasil"]));
        Assert.Equal((null, null), Pt1125.NormalizarPaises("  "));
        foreach (var malo in new[] { "Suiza", "Suiza=", "Suiza=abc", "Suiza=000", "=12", "Suiza=1234" }) { Assert.NotNull(Pt1125.NormalizarPaises(malo).Error); }
        Assert.All(PtEncargoTextos.Paises, p => Assert.True(Pt1125.PaisesBase.ContainsKey(p), p));
    }
}
