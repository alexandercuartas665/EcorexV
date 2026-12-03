using Ecorex.Application.Forms;
using Xunit;

namespace Ecorex.Application.Tests.Forms;

/// <summary>Visibilidad de un campo Boton por contexto (visor publico /f/{token} vs sesion).</summary>
public class FormButtonVisibilityTests
{
    [Theory]
    [InlineData(null, true, true)]
    [InlineData(null, false, true)]
    [InlineData("{}", true, true)]
    [InlineData("{\"visibility\":\"all\"}", false, true)]
    [InlineData("{\"visibility\":\"public\"}", true, true)]
    [InlineData("{\"visibility\":\"public\"}", false, false)]
    [InlineData("{\"visibility\":\"internal\"}", true, false)]
    [InlineData("{\"visibility\":\"INTERNAL\"}", false, true)]
    [InlineData("{\"visibility\":\"raro\"}", true, true)]
    [InlineData("[{\"value\":\"a\"}]", true, true)]
    [InlineData("no-json", false, true)]
    public void IsVisible_SegunContexto(string? optionsJson, bool isPublic, bool expected)
        => Assert.Equal(expected, FormButtonVisibility.IsVisible(optionsJson, isPublic));

    [Fact]
    public void Set_ConservaLasDemasClaves_YAllQuitaLaClave()
    {
        var json = FormButtonVisibility.Set("{\"otra\":1}", "internal");
        Assert.Equal(FormButtonVisibility.Internal, FormButtonVisibility.Parse(json));
        Assert.Contains("\"otra\":1", json);

        var back = FormButtonVisibility.Set(json, "all");
        Assert.Equal(FormButtonVisibility.All, FormButtonVisibility.Parse(back));
        Assert.Equal("{\"otra\":1}", back);

        Assert.Null(FormButtonVisibility.Set(null, "all"));
        Assert.Equal(FormButtonVisibility.Public, FormButtonVisibility.Parse(FormButtonVisibility.Set(null, "public")));
    }
}
