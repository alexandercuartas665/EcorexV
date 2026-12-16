namespace Ecorex.Application.MenuConfig;

/// <summary>
/// Titulo de un modulo segun el MENU del usuario: el nombre que el tenant le puso al elemento en el
/// Administrador de Menu (p. ej. "Buzon factura compra electronica" para /autorizacion-compras-dian).
/// Asi el titulo de la pantalla coincide con lo que el usuario hizo clic. Puro y testeable.
/// </summary>
public static class MenuItemTitle
{
    /// <summary>Nombre del primer elemento (Item) cuya ruta coincide con <paramref name="route"/>
    /// (sin distinguir mayusculas ni la "/" inicial), recorriendo el arbol en orden; null si no esta.</summary>
    public static string? Find(ResolvedMenuDto? menu, string route)
    {
        if (menu is null || string.IsNullOrWhiteSpace(route)) { return null; }
        var target = Normalize(route);
        return Walk(menu.Roots, target);
    }

    private static string? Walk(IReadOnlyList<MenuNodeDto> nodes, string target)
    {
        foreach (var n in nodes.OrderBy(n => n.SortOrder))
        {
            if (n.Kind == Domain.Enums.MenuNodeKind.Item
                && !string.IsNullOrWhiteSpace(n.Name)
                && n.Route is not null
                && Normalize(n.Route) == target)
            {
                return n.Name.Trim();
            }
            var hit = Walk(n.Children, target);
            if (hit is not null) { return hit; }
        }
        return null;
    }

    private static string Normalize(string route)
    {
        var r = route.Trim();
        var q = r.IndexOfAny(['?', '#']);
        if (q >= 0) { r = r[..q]; }
        return r.Trim('/').ToLowerInvariant();
    }
}
