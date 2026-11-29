using System.Text.Json;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Parseo de plantillas tal como las lista Gupshup (ADR-0215): containerMeta en string, estado en
/// minuscula, header de media por templateType, ejemplos alineando el cuerpo con sampleText.</summary>
public sealed class GupshupTemplateParserTests
{
    private static WhatsAppRemoteTemplate? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return GupshupTemplateParser.ParseItem(doc.RootElement);
    }

    [Fact]
    public void ParseItem_FormatoGupshup_ExtraeContenidoEstadoYEjemplos()
    {
        var meta = JsonSerializer.Serialize(new
        {
            data = "Hola {{1}}, tu pedido {{2}} esta listo.",
            header = "Pedido",
            footer = "ECOREX",
            sampleText = "Hola Ana, tu pedido 42 esta listo.",
            buttons = new object[] { new { type = "URL", text = "Ver", url = "https://x.co/{{1}}" }, new { type = "QUICK_REPLY", text = "Si" } }
        });
        var t = Parse(JsonSerializer.Serialize(new
        {
            id = "gs-uuid-1",
            elementName = "aviso_pedido",
            languageCode = "es",
            status = "approved",
            category = "UTILITY",
            templateType = "TEXT",
            containerMeta = meta
        }));

        Assert.NotNull(t);
        Assert.Equal("aviso_pedido", t!.Name);
        Assert.Equal("es", t.Language);
        Assert.Equal("APPROVED", t.Status);
        Assert.Equal("gs-uuid-1", t.Id);
        Assert.Equal("UTILITY", t.Category);
        Assert.Equal("TEXT", t.HeaderFormat);
        Assert.Equal("Pedido", t.HeaderText);
        Assert.Equal("Hola {{1}}, tu pedido {{2}} esta listo.", t.BodyText);
        Assert.Equal("ECOREX", t.FooterText);
        Assert.Equal(["Ana", "42"], t.VariableExamples);
        Assert.Equal(2, t.Buttons!.Count);
        Assert.True(t.Buttons[0].HasUrlVariable);
        Assert.Equal("QUICK_REPLY", t.Buttons[1].Type);
    }

    [Fact]
    public void ParseItem_HeaderDeImagen_PorTemplateType_YMotivoDeRechazo()
    {
        var t = Parse("""{"id":"x","elementName":"promo","languageCode":"es","status":"REJECTED","reason":"INVALID_FORMAT","templateType":"IMAGE","data":"Oferta"}""");
        Assert.Equal("IMAGE", t!.HeaderFormat);
        Assert.Null(t.HeaderText);
        Assert.Equal("Oferta", t.BodyText);
        Assert.Equal("INVALID_FORMAT", t.RejectedReason);
        Assert.Null(t.VariableExamples);
    }

    [Fact]
    public void ParseItem_FormatoMeta_ReusaElParserDeComponentes()
    {
        var t = Parse("""
            {"id":"m1","name":"hola","language":"es","status":"PENDING","components":[
              {"type":"BODY","text":"Hola {{1}}","example":{"body_text":[["Ana"]]}},
              {"type":"FOOTER","text":"pie"}]}
            """);
        Assert.Equal("hola", t!.Name);
        Assert.Equal("Hola {{1}}", t.BodyText);
        Assert.Equal(["Ana"], t.VariableExamples);
        Assert.Equal("pie", t.FooterText);
    }

    [Fact]
    public void ParseItem_SinNombre_DevuelveNull() => Assert.Null(Parse("""{"id":"x","status":"APPROVED"}"""));

    [Theory]
    [InlineData("Hola {{1}}", "Hola Ana", new[] { "Ana" })]
    [InlineData("{{2}} y {{1}}", "B y A", new[] { "A", "B" })]
    [InlineData("Precio $ {{1}} (iva)", "Precio $ 10.5 (iva)", new[] { "10.5" })]
    public void ExtractExamples_AlineaCuerpoYMuestra(string body, string sample, string[] expected)
        => Assert.Equal(expected, GupshupTemplateParser.ExtractExamples(body, sample));

    [Theory]
    [InlineData("Hola {{1}}", "Adios Ana")]
    [InlineData("Sin variables", "Sin variables")]
    [InlineData("Hola {{1}}", null)]
    public void ExtractExamples_NoAlineable_DevuelveNull(string body, string? sample)
        => Assert.Null(GupshupTemplateParser.ExtractExamples(body, sample));

    [Theory]
    [InlineData("FAILED", WhatsAppTemplateStatus.Rejected)]
    [InlineData("SUBMITTED", WhatsAppTemplateStatus.Submitted)]
    [InlineData("DEACTIVATED", WhatsAppTemplateStatus.Disabled)]
    [InlineData("approved", WhatsAppTemplateStatus.Approved)]
    public void StatusSync_MapeaEstadosDeGupshup(string status, WhatsAppTemplateStatus expected)
        => Assert.Equal(expected, WhatsAppTemplateStatusSync.MapStatus(status));
}
