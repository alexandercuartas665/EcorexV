using Ecorex.Application.MenuConfig;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>El titulo de la pantalla sale del nombre que el tenant le dio al elemento en su menu.</summary>
public class MenuItemTitleTests
{
    private static MenuNodeDto Item(string name, string? route, int order = 0) =>
        new(Guid.NewGuid(), MenuNodeKind.Item, name, null, null, route, MenuNodeState.Ready, order, false, []);

    private static MenuNodeDto Section(string name, params MenuNodeDto[] children) =>
        new(Guid.NewGuid(), MenuNodeKind.Section, name, null, null, null, MenuNodeState.Ready, 0, false, children);

    private static ResolvedMenuDto Menu(params MenuNodeDto[] roots) => new(Guid.NewGuid(), "Completo", roots);

    [Fact]
    public void Finds_RenamedItem_InNestedSection()
    {
        var menu = Menu(Section("PROCESO",
            Item("Administrar actividades", "actividades"),
            Item("Buzon factura compra electronica", "autorizacion-compras-dian", 1)));

        Assert.Equal("Buzon factura compra electronica", MenuItemTitle.Find(menu, "autorizacion-compras-dian"));
    }

    [Theory]
    [InlineData("/autorizacion-compras-dian")]
    [InlineData("Autorizacion-Compras-DIAN")]
    [InlineData("autorizacion-compras-dian?x=1")]
    public void Matches_IgnoringSlashCaseAndQuery(string route)
    {
        var menu = Menu(Item("Buzon", "/autorizacion-compras-dian"));
        Assert.Equal("Buzon", MenuItemTitle.Find(menu, route));
    }

    [Fact]
    public void ReturnsNull_WhenRouteNotInMenu_OrNoMenu()
    {
        Assert.Null(MenuItemTitle.Find(Menu(Item("Otro", "otro")), "autorizacion-compras-dian"));
        Assert.Null(MenuItemTitle.Find(null, "autorizacion-compras-dian"));
    }

    [Fact]
    public void SectionWithSameSlug_IsNotAnItem()
    {
        var sec = new MenuNodeDto(Guid.NewGuid(), MenuNodeKind.Section, "COMPRAS", null, null,
            "autorizacion-compras-dian", MenuNodeState.Ready, 0, false, []);
        Assert.Null(MenuItemTitle.Find(Menu(sec), "autorizacion-compras-dian"));
    }
}
