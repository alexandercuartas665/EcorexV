using Ecorex.Application.Requerimientos;

namespace Ecorex.Application.Tests;

/// <summary>Frenos antes de ordenar: sin proveedor, precio o contacto no hay orden; la fecha pasada solo avisa.</summary>
public sealed class OcFrenosTests
{
    [Theory]
    [InlineData("ventas@acero.test", null, true)]
    [InlineData(null, "300 123 4567", true)]
    [InlineData("", "+57 (604) 555-1234", true)]
    [InlineData(null, null, false)]
    [InlineData("  ", " ", false)]
    [InlineData("-", "N/A", false)]
    [InlineData("@", "123", false)]
    [InlineData("ventas@", null, false)]
    public void TieneContacto_ExigeUnCorreoOTelefonoUtilizable(string? email, string? tel, bool esperado)
        => Assert.Equal(esperado, OcFrenos.TieneContacto(email, tel));

    [Fact]
    public void Faltantes_NombraTodoLoQueFalta()
    {
        Assert.Empty(OcFrenos.Faltantes(true, 100m, null, "3001234567"));
        Assert.Equal(new[] { OcFreno.SinPrecio }, OcFrenos.Faltantes(true, 0m, "a@b.co", null));
        Assert.Equal(new[] { OcFreno.SinContacto }, OcFrenos.Faltantes(true, 100m, null, null));
        Assert.Equal(new[] { OcFreno.SinPrecio, OcFreno.SinContacto }, OcFrenos.Faltantes(true, 0m, null, null));
        // Sin proveedor no se reclama ademas su contacto.
        Assert.Equal(new[] { OcFreno.SinProveedor, OcFreno.SinPrecio }, OcFrenos.Faltantes(false, 0m, null, null));
    }

    [Fact]
    public void FechaPasada_HoyNoEsPasadaYSinFechaTampoco()
    {
        var hoy = new DateTime(2026, 12, 22);
        Assert.True(OcFrenos.FechaPasada(hoy.AddDays(-1).AddHours(23), hoy));
        Assert.False(OcFrenos.FechaPasada(hoy, hoy));
        Assert.False(OcFrenos.FechaPasada(null, hoy));
    }
}
