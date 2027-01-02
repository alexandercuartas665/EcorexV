using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Ecorex.Application.PreciosTransferencia;

namespace Ecorex.Application.Tests;

/// <summary>Biblioteca metodologica y reglas del informe local.</summary>
public sealed class PtDocumentoReglasTests
{
    [Fact]
    public void LaBibliotecaInicialEsValida_YCubreElContenidoMinimo()
    {
        Assert.All(PtBiblioteca.Base, n => Assert.Null(PtBiblioteca.Error(n)));
        Assert.Empty(PtBiblioteca.SinCubrir(PtBiblioteca.Base));
        Assert.Equal(100, PtBiblioteca.Base.Sum(n => n.Peso));
        Assert.Equal(["RE", "1", "2.1", "2.2", "2.5", "2.8", "3.1", "3.2", "3.10", "4", "A"], PtBiblioteca.Base.Reverse().OrderBy(n => PtBiblioteca.Orden(n.Codigo)).Select(n => n.Codigo));
        Assert.Equal(PtBiblioteca.Escribir(PtBiblioteca.Base), PtBiblioteca.Escribir(PtBiblioteca.Leer(PtBiblioteca.Escribir(PtBiblioteca.Base))));
        Assert.Contains("IL-3.2", PtBiblioteca.SinCubrir(PtBiblioteca.Base.Where(n => n.Codigo != "3.2")));
        Assert.Contains("inventado", PtBiblioteca.Error(PtBiblioteca.Base[0] with { Plantilla = "{inventado}" }));
        Assert.NotNull(PtBiblioteca.Error(PtBiblioteca.Base[0] with { Codigo = "2.x" }));
    }

    [Fact]
    public void ElVinculoSeDescribe_YNoDesactualizaLoAprobado()
    {
        Assert.Equal("Sucursal", PtDocumentoReglas.Vinculacion(2));
        Assert.Equal("Subordinaci\u00f3n (matriz o filial)", PtDocumentoReglas.Vinculacion(1));
        var datos = PtBiblioteca.Datos.Keys.ToDictionary(k => k, _ => "");
        datos["vinculados"] = $"| Matriz Demo AG | 1 | Suiza | {PtDocumentoReglas.Vinculacion(1)} |";
        var n = PtBiblioteca.Base.First(x => PtBiblioteca.DatosDe(x.Plantilla).Contains("vinculados"));
        string Con(string tabla) => PtDocumentoReglas.Foto(n, new Dictionary<string, string>(datos) { ["vinculados"] = tabla });
        var vieja = datos["vinculados"].Replace("Subordinaci\u00f3n (matriz o filial)", "Subordinada (filial)", StringComparison.Ordinal);
        Assert.Empty(PtDocumentoReglas.Cambios(n, Con(vieja), datos));
        Assert.Single(PtDocumentoReglas.Cambios(n, Con(vieja.Replace("Suiza", "Panam\u00e1", StringComparison.Ordinal)), datos));
    }

    [Theory]
    [InlineData("No cuadra con los estados.. Soporte RI-07", "No cuadra con los estados. Soporte RI-07")]
    [InlineData("Termina en punto..", "Termina en punto.")]
    [InlineData("Sigue... y v1.2 queda igual.", "Sigue... y v1.2 queda igual.")]
    public void UnTextoQueYaTerminaEnPunto_NoLoRepite(string texto, string espera)
    {
        Assert.Equal(espera, PtTexto.UnPunto(texto));
        Assert.Equal(espera, PtResult.Bien(texto).Mensaje);
    }

    [Fact]
    public void LasMarcasSeCierranDeAUna()
    {
        const string t = "Antes [[validacion: uno]] y [[validacion: dos]] fin";
        Assert.Equal(["uno", "dos"], PtDocumentoReglas.Marcas(t));
        Assert.Equal("Antes [[validacion: uno]] y dato (RI-02) fin", PtDocumentoReglas.Resolver(t, 1, "dato (RI-02)"));
        Assert.Null(PtDocumentoReglas.Resolver(t, 2, "x"));
        Assert.Equal([false, true, false, true, false], PtDocumentoReglas.Trozos(t).Select(x => x.Marca));
    }

    [Fact]
    public void LosResiduosSeEncuentranYSeRetiran()
    {
        string[] otros = ["Comercial Andina S.A.S."];
        const string t = "Segun la respuesta (ver F1.12) y F2.3, COMERCIAL ANDINA S.A.S. vende. Comercial Andinas no es residuo.";
        Assert.Equal(3, PtDocumentoReglas.Residuos(t, otros).Count);
        var limpio = PtDocumentoReglas.SinResiduos(t, otros);
        Assert.Empty(PtDocumentoReglas.Residuos(limpio, otros));
        Assert.Contains("[[validacion: nombre retirado]]", limpio);
        Assert.Contains("Comercial Andinas", limpio);
        Assert.Empty(PtDocumentoReglas.Residuos("El margen fue 4,30 % y el art. 1.2.2.2.4.5 aplica.", otros));
        Assert.Single(PtDocumentoReglas.Residuos("Se compar\u00f3 con Comercial Andina en 2024", otros)); // sin el tipo de sociedad
        // El residuo se encuentra sin tildes ni puntuacion y tambien asi se retira.
        Assert.Empty(PtDocumentoReglas.Residuos(PtDocumentoReglas.SinResiduos("La comercial  andina, S.A.S vende", otros), otros));
    }

    [Fact]
    public void ElWordEsValido_YLlevaLaMarcaDeAgua()
    {
        var bytes = PtDocumentoWord.Crear("Informe", "Cliente", [("Cap. 1", "En revision", "Un parrafo <&>\n| A | B |\n| 1 | 2 |\n| solo |\nOtro\u0001"), ("Cap. 2", "Sin redactar", "")], "BORRADOR");
        using var ms = new MemoryStream(bytes);
        using var doc = WordprocessingDocument.Open(ms, false);
        Assert.Equal([], new OpenXmlValidator().Validate(doc).Select(e => $"{e.Path?.XPath}: {e.Description}"));
        Assert.Contains("BORRADOR", doc.MainDocumentPart!.HeaderParts.Single().Header!.OuterXml);
        Assert.Contains("Un parrafo <&>", doc.MainDocumentPart.Document!.InnerText);
        Assert.Empty(WordprocessingDocument.Open(new MemoryStream(PtDocumentoWord.Crear("I", "C", [], null)), false).MainDocumentPart!.HeaderParts);
    }
}
