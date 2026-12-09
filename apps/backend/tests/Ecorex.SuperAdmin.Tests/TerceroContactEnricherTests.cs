using System.Text.Json.Nodes;
using Ecorex.Domain.Entities;
using Ecorex.SuperAdmin.Agents;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Piezas puras del paso "Completar datos" (ADR-0230) y el arreglo de telefonos basura del sitio web.</summary>
public class TerceroContactEnricherTests
{
    [Fact]
    public void ExtractPhones_IgnoraNumerosDeScriptsYCorridasLargas()
    {
        // Lo que paso en Estacion Dental: decenas de "celulares" falsos salidos de JSON/scripts y de IDs largos.
        var html = @"
            <script>var ids=[3990976808,3262034434]; window.__d={""t"":""3218552354""};</script>
            <style>.x{content:'3123130455'}</style>
            <div data-id=""39410187663431635388"">Pedido 400123990976808</div>
            <footer>Llamanos: 601 744 2020 - WhatsApp 315 360 0000</footer>";

        var phones = ContactSearchRunner.DistinctKeep(ContactSearchRunner.ExtractPhones(html));

        Assert.Equal(new[] { "6017442020", "3153600000" }, phones);
    }

    [Fact]
    public void ExtractPhones_SigueLeyendoEnlacesTel()
    {
        var phones = ContactSearchRunner.ExtractPhones(@"<a href=""tel:+573001234567"">Llamar</a>").ToList();
        Assert.Contains("3001234567", phones);
    }

    [Theory]
    [InlineData("{\"title\":\"Acme - Google Maps\",\"text\":\"Cra 1\"}", true)]
    [InlineData("error: el navegador no respondio a tiempo.", false)]
    [InlineData("(la pagina no devolvio contenido legible)", false)]
    [InlineData("{\"url\":\"https://www.google.com/sorry/index?x=1\"}", false)]
    [InlineData("Our systems have detected unusual traffic from your computer network", false)]
    [InlineData("", false)]
    public void IsUsefulRead_DistingueLeerDeFallarOSerBloqueado(string lectura, bool esperado)
        => Assert.Equal(esperado, AiStepOrchestrator.IsUsefulRead(lectura));

    [Fact]
    public void ReadBaseFicha_LeeSitioYMaps()
    {
        var json = @"{""base"":{""sitio_web"":""https://acme.test/"",""maps_url"":""https://maps.google.com/?cid=1"",""direccion"":""Cra 1""}}";
        var (sitio, maps) = TerceroContactEnricher.ReadBaseFicha(json);
        Assert.Equal("https://acme.test/", sitio);
        Assert.Equal("https://maps.google.com/?cid=1", maps);
        Assert.Equal((null, null), TerceroContactEnricher.ReadBaseFicha("no es json"));
    }

    [Fact]
    public void MergeBaseFicha_AgregaSoloLoQueFaltaYConservaElResto()
    {
        var json = @"{""base"":{""sitio_web"":""https://ya.test/"",""direccion"":""Cra 1""},""otra"":{""x"":""1""}}";
        var merged = TerceroContactEnricher.MergeBaseFicha(json, "https://nuevo.test/", "https://maps.test/1");

        var root = JsonNode.Parse(merged!)!.AsObject();
        Assert.Equal("https://ya.test/", (string?)root["base"]!["sitio_web"]);   // no se pisa
        Assert.Equal("https://maps.test/1", (string?)root["base"]!["maps_url"]); // se agrega
        Assert.Equal("Cra 1", (string?)root["base"]!["direccion"]);
        Assert.Equal("1", (string?)root["otra"]!["x"]);

        Assert.Equal(json, TerceroContactEnricher.MergeBaseFicha(json, null, null));
        Assert.Contains("https://n.test/", TerceroContactEnricher.MergeBaseFicha(null, "https://n.test/", null));
    }

    [Fact]
    public void BuildInstruction_UsaLaFichaGuardadaOBuscaPorNombreYCiudad()
    {
        var agent = new AiAgent { Name = "Clasificador", SystemPrompt = "Eres un agente." };

        var conFicha = TerceroContactEnricher.BuildInstruction(agent, "Acme", "Bogota", "Colombia", "https://maps.google.com/?cid=9");
        Assert.Contains("https://maps.google.com/?cid=9", conFicha);
        Assert.Contains("guardar_filas", conFicha);

        var sinFicha = TerceroContactEnricher.BuildInstruction(agent, "Acme SAS", "Bogota", "Colombia", null);
        Assert.Contains("google.com/maps/search/Acme%20SAS%20Bogota%20Colombia", sinFicha);
        Assert.StartsWith("Eres un agente.", sinFicha);
    }
}
