using System.Text.Json;
using Ecorex.Application.Forms;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests.Forms;

/// <summary>Diseno por contenedor (FormContainerStyle) y margenes/boton del diseno por control.</summary>
public class FormContainerStyleTests
{
    [Fact]
    public void Contenedor_SaneaYNoInyectaCss()
    {
        var s = FormContainerStyle.Parse(
            """{"marginTop":999,"padding":-5,"gap":8,"bg":"url(x);}","borderColor":"#ABCDEF","titleAlign":"CENTER","hideTitle":true}""");
        Assert.Equal(120, s.MarginTop);
        Assert.Equal(0, s.Padding);
        Assert.Null(s.Bg);
        Assert.Equal("#abcdef", s.BorderColor);
        Assert.Equal("center", s.TitleAlign);
        var css = s.InlineStyle();
        Assert.Contains("margin-top:120px;", css);
        Assert.Contains("border:1px solid #abcdef;", css);
        Assert.Contains("--fc-gap:8px;", css);
        Assert.DoesNotContain("url", css);
        Assert.Contains("fc-notitle", s.CssClasses());
        Assert.Contains("fc-gap", s.CssClasses());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no es json")]
    [InlineData("""{"bg":"rojo"}""")]
    public void Contenedor_SinAjustesNoGuardaNiPintaNada(string? json)
    {
        Assert.Null(FormContainerStyle.Normalize(json));
        Assert.Equal(string.Empty, FormContainerStyle.Parse(json).CssClasses());
        Assert.Equal(string.Empty, FormContainerStyle.Parse(json).InlineStyle("50%"));
    }

    [Fact]
    public void Contenedor_MargenesLateralesSeDescuentanDelAncho()
    {
        var s = FormContainerStyle.Parse("""{"marginLeft":10,"marginRight":5}""");
        Assert.Contains("--fc-mx:15px;width:calc(50% - var(--fc-mx));", s.InlineStyle("50%"));
        Assert.DoesNotContain("width:", s.InlineStyle()); // fila completa: no hace falta tocar el ancho
    }

    [Fact]
    public void Campo_MargenesLateralesYBotonAnchoCompleto()
    {
        var s = FormFieldStyle.Parse("""{"marginLeft":12,"marginRight":500,"fullWidth":true}""");
        Assert.Equal(120, s.MarginRight);
        Assert.Contains("fs-mx", s.CssClasses());
        Assert.Contains("fs-full", s.CssClasses());
        Assert.Contains("--fs-ml:12px;--fs-mr:120px;", s.InlineStyle());
        Assert.Contains("\"fullWidth\":true", FormFieldStyle.ToJson(s));
    }

    [Fact]
    public void Agente_ActualizarContenedor_ConservaDisenoYAnchoLibre()
    {
        var cur = new FormContainerDto(Guid.NewGuid(), "Datos", FormContainerType.Section, null, 0, null,
            FillFreeWidth: true, StyleJson: """{"padding":20}""");
        var renombrar = FormAuthoringToolset.BuildContainerRequest(JsonDocument.Parse("""{"name":"Otro"}""").RootElement, cur);
        Assert.Equal("""{"padding":20}""", renombrar.StyleJson);
        Assert.True(renombrar.FillFreeWidth);

        var estilo = FormAuthoringToolset.BuildContainerRequest(
            JsonDocument.Parse("""{"style_json":"{\"gap\":4}"}""").RootElement, cur);
        Assert.Equal("""{"gap":4}""", estilo.StyleJson);
    }
}
