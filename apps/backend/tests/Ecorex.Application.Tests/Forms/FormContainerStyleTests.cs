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

    [Fact]
    public void Agente_ContenedorAnchoLibreOcultoFijoYPestanas()
    {
        var cur = new FormContainerDto(Guid.NewGuid(), "Datos", FormContainerType.Tabs, null, 0, null, FillFreeWidth: true);
        var apagar = FormAuthoringToolset.BuildContainerRequest(
            JsonDocument.Parse("""{"fill_free_width":false,"is_hidden":true,"is_locked":true}""").RootElement, cur);
        Assert.False(apagar.FillFreeWidth);
        Assert.True(apagar.IsHidden);
        Assert.True(apagar.IsLocked);

        var nuevo = FormAuthoringToolset.BuildContainerRequest(
            JsonDocument.Parse("""{"name":"Pasos","container_type":"Tabs","fill_free_width":true,"tabs_json":"{\"tabs\":[\"Uno\",\"Dos\"],\"presentation\":\"wizard\"}"}""").RootElement);
        Assert.True(nuevo.FillFreeWidth);
        Assert.True(FormTabsConfig.Parse(nuevo.TabsJson).IsWizard);
        Assert.Equal(new[] { "Uno", "Dos" }, FormTabsConfig.Parse(nuevo.TabsJson).Tabs);
    }

    [Fact]
    public void Agente_PreguntaOcultaYFija()
    {
        var oculta = FormAuthoringToolset.BuildQuestionRequest(
            JsonDocument.Parse("""{"field_code":"x","label":"X","control_type":"Text","is_hidden":true,"is_locked":true}""").RootElement, null);
        Assert.True(oculta.IsHidden);
        Assert.True(oculta.IsLocked);
    }
}
