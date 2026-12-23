using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

public sealed class ProductoParecidosTests
{
    private static readonly IReadOnlyList<ProductoUsado> Catalogo = ProductoParecidos.Catalogo(new[]
    {
        Fila("DISCO DE CORTE 7 PULG", "Und"),
        Fila("DISCO DE CORTE 7 PULG PRUEBA 315", "Und"),
        Fila("Lamina Galvanizada Calibre 16", "und"),
        Fila("LAMINA GALVANIZADA CALIBRE 16", "Und"),
        Fila("LAMINA GALVANIZADA CALIBRE 20", "Und"),
        Fila("LAMINA A36 3 mm 1200 X 6000 mm", "Und"),
        Fila("Bisagra Tubular 1/2\"", "und"),
        Fila("RESMA PAPEL CARTA", "Und"),
        Fila("Resma papel carta", "Paquete"),
        Fila("Resma papel carta", "Paquete"),
    });

    [Theory]
    [InlineData("disco de corte 7 pulgadas", "DISCO DE CORTE 7 PULG")]
    [InlineData("  Discos   de c\u00f3rte 7\"", "DISCO DE CORTE 7 PULG")]
    [InlineData("l\u00e1mina galv cal 16", "Lamina Galvanizada Calibre 16")]
    [InlineData("lam. galvanizada cal.20", "LAMINA GALVANIZADA CALIBRE 20")]
    [InlineData("lamina A36 3mm 1200x6000mm", "LAMINA A36 3 mm 1200 X 6000 mm")]
    [InlineData("bisagra tubular 1/2 pulg", "Bisagra Tubular 1/2\"")]
    public void Sugerir_ReconoceElMismoProductoEscritoDeOtraForma(string escrito, string esperado)
    {
        var primera = ProductoParecidos.Sugerir(escrito, Catalogo)[0];
        Assert.Equal(esperado, primera.Producto.Nombre);
        Assert.True(primera.MismoProducto);
    }

    [Fact]
    public void Sugerir_MientrasSeEscribe_MuestraLosParecidosSinDecirQueSonElMismo()
    {
        var res = ProductoParecidos.Sugerir("lamina galvanizada calib", Catalogo);
        Assert.Equal(2, res.Count);
        Assert.All(res, s => Assert.False(s.MismoProducto));
    }

    [Theory]
    [InlineData("lamina galvanizada calibre 18 ")]
    [InlineData("cemento gris")]
    [InlineData("316")]
    [InlineData("la")]
    [InlineData("")]
    [InlineData(null)]
    public void Sugerir_NoMolestaConOtraMedidaNiConProductosDistintos(string? escrito)
        => Assert.Empty(ProductoParecidos.Sugerir(escrito, Catalogo));

    [Fact]
    public void Catalogo_JuntaElMismoProductoYTomaLaUnidadMasUsada()
    {
        var resma = Assert.Single(Catalogo, p => p.Nombre.StartsWith("RESMA", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(("Paquete", 3), (resma.Unidad, resma.Veces));
    }

    [Theory]
    [InlineData("Und", "unidades", true)]
    [InlineData("Unid.", "UNIDAD", true)]
    [InlineData("Kg", "kilos", true)]
    [InlineData("Gal\u00f3n", "galones", true)]
    [InlineData("Par", "Pares", true)]
    [InlineData("Und", "Paquete", false)]
    [InlineData("Lamina", "Und", false)]
    public void ClaveDeUnidad_SoloSepararUnidadesDeVerdadDistintas(string a, string b, bool iguales)
        => Assert.Equal(iguales, RequerimientoUnidades.Clave(a) == RequerimientoUnidades.Clave(b));

    [Fact]
    public void PorUnidad_SumaCadaUnidadPorSeparado()
        => Assert.Equal(
            new[] { ("Lamina", 20m), ("Und", 10m) },
            RequerimientoUnidades.PorUnidad(new[] { Fila("A", "Lamina"), Fila("A", "Und"), Fila("A", "laminas"), Fila("A", "") }));

    [Fact]
    public void Texto_NoSumaUnidadesDistintas_NiCompensaUnaConOtra()
    {
        static string T(params (string?, decimal)[] x) => RequerimientoUnidades.Texto(x, d => d.ToString("0"));
        Assert.Equal("20 Und + 10 Paquete", T(("Und", 15m), ("Paquete", 10m), ("unidades", 5m)));
        Assert.Equal("10 Paquete", T(("Und", 0m), ("Paquete", 10m)));
        Assert.Equal("-5 Und + 5 Paquete", T(("Und", -5m), ("Paquete", 5m)));
        Assert.Equal("20 Und + 3 sin unidad", T(("Und", 20m), ("", 3m)));
        Assert.Equal("0", T(("Und", 0m), ("Paquete", 0m)));
    }

    private static RequerimientoDto Fila(string nombre, string unidad)
        => new(Guid.NewGuid(), null, null, "Taller", null, null, null, nombre, 10m, unidad, null, RequerimientoEstado.Recibido, nombre, 0, 0m, 0m,
            Array.Empty<RequerimientoHijoDto>());
}
