using Ecorex.Application.Auth;
using Ecorex.Application.Roles;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Application.Tests;

public sealed class ExternalPortalsTests
{
    private static readonly ExternalPortalRegistry Portals = new([new ExternalPortal("prueba", "/prueba-portal", "Mi portal")]);

    [Fact]
    public void El_modulo_registra_su_portal()
    {
        var services = new ServiceCollection().AddExternalPortal("prueba", "/prueba-portal", "Mi portal").AddExternalPortal("otro", "/otro", "Otro");
        var registry = services.BuildServiceProvider().GetRequiredService<ExternalPortalRegistry>();
        Assert.Equal("/prueba-portal", registry.Find("prueba")?.RoutePrefix);
        Assert.Equal(2, registry.All.Count);
        Assert.Null(registry.Find("Prueba"));
        Assert.Null(registry.Find(null));
    }

    [Theory]
    [InlineData("Prueba", "/x")]
    [InlineData("", "/x")]
    [InlineData("prueba", "x")]
    [InlineData("prueba", "/")]
    [InlineData("prueba", "/x/")]
    [InlineData("prueba", "/x/y")]
    [InlineData("prueba", "/api")]
    [InlineData("prueba", "/archivo")]
    [InlineData("prueba", "/_blazor")]
    public void Rechaza_claves_y_rutas_que_abririan_otra_cosa(string key, string prefix)
        => Assert.Throws<ArgumentException>(() => new ServiceCollection().AddExternalPortal(key, prefix, "Titulo"));

    [Fact]
    public void No_admite_repetidos()
    {
        Assert.Throws<InvalidOperationException>(() => new ExternalPortalRegistry([new("a", "/a", "A"), new("a", "/b", "B")]));
        Assert.Throws<InvalidOperationException>(() => new ExternalPortalRegistry([new("a", "/a", "A"), new("b", "/a", "B")]));
    }

    [Fact]
    public void Vence_al_terminar_el_ultimo_dia_en_la_hora_de_la_empresa()
    {
        var bogota = TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT");
        var expiry = ExternalAccessRules.ExpiryFor(new DateOnly(2027, 1, 31), bogota);
        Assert.Equal(new DateTimeOffset(2027, 2, 1, 5, 0, 0, TimeSpan.Zero), expiry);
        Assert.Equal(TimeSpan.Zero, expiry.Offset); // PostgreSQL solo guarda UTC
        Assert.Equal(new DateOnly(2027, 1, 31), ExternalAccessRules.LastDayOf(expiry, bogota));
        Assert.True(ExternalAccessRules.CanEnter("prueba", expiry, expiry.AddSeconds(-1), Portals));
        Assert.False(ExternalAccessRules.CanEnter("prueba", expiry, expiry, Portals));
        Assert.False(ExternalAccessRules.CanEnter("retirado", null, expiry, Portals));
        Assert.True(ExternalAccessRules.CanEnter(null, null, expiry, ExternalPortalRegistry.Empty));
    }

    [Fact]
    public void Un_externo_no_tiene_ningun_modulo()
    {
        var none = EffectivePermissions.NoAccess();
        Assert.False(none.Unrestricted);
        Assert.False(none.Can("actividades", PermissionAction.View));
    }
}
