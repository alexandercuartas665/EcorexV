using Ecorex.Application.Tenancy;

namespace Ecorex.Application.Tests;

public class TaskModuleLinksTests
{
    [Fact]
    public void Parse_InternalRoute_KeepsUrlAndTitle()
    {
        var link = TaskModuleLinks.Parse("""{"enlace":"/pt-encargos?id=1&tab=formularios","titulo":"Encargo PT-001"}""");
        Assert.Equal(new TaskModuleLinkDto("/pt-encargos?id=1&tab=formularios", "Encargo PT-001"), link);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no es json")]
    [InlineData("[]")]
    [InlineData("""{"titulo":"sin enlace"}""")]
    [InlineData("""{"enlace":5}""")]
    [InlineData("""{"enlace":"/"}""")]
    [InlineData("""{"enlace":"pt-encargos"}""")]
    [InlineData("""{"enlace":"https://otro.sitio/x"}""")]
    [InlineData("""{"enlace":"//otro.sitio/x"}""")]
    [InlineData("""{"enlace":"/\\\\otro.sitio/x"}""")]
    [InlineData("""{"enlace":"/\t/otro.sitio"}""")]
    [InlineData("""{"enlace":"javascript:alert(1)"}""")]
    public void Parse_AnythingElse_IsIgnored(string? json) => Assert.Null(TaskModuleLinks.Parse(json));

    [Fact]
    public void Parse_WithoutTitle_UsesAGenericOne()
        => Assert.Equal("Abrir en el modulo", TaskModuleLinks.Parse("""{"enlace":"/pt-encargos"}""")!.Title);
}
