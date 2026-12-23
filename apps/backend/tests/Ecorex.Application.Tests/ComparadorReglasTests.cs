using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Comparador de cotizaciones: orden de la canasta y cuando hay de verdad una comparacion.</summary>
public sealed class ComparadorReglasTests
{
    [Fact]
    public void Canasta_OrdenaPorCobertura_LuegoSobreprecio_LuegoTotal()
    {
        // El de menor total es el que menos cubre: no puede quedar primero por eso.
        var filas = new[]
        {
            Fila("Cubre poco y barato", 3, 100m, 0m),
            Fila("Empata, mas caro", 6, 900m, 4.5m),
            Fila("Cubre mas", 7, 5000m, 12m),
            Fila("Empata, mejor precio", 6, 1200m, 1m),
            Fila("Empata igual, total menor", 6, 800m, 1m),
        };
        Assert.Equal(
            new[] { "Cubre mas", "Empata igual, total menor", "Empata, mejor precio", "Empata, mas caro", "Cubre poco y barato" },
            ComparadorReglas.OrdenarCanasta(filas).Select(f => f.ProveedorNombre));
    }

    [Fact]
    public void ProveedoresConPrecio_CuentaProveedoresDistintos_NoOfertas()
    {
        var a = Guid.NewGuid();
        Assert.Equal(0, ComparadorReglas.ProveedoresConPrecio(Array.Empty<CotizacionDto>()));
        Assert.Equal(1, ComparadorReglas.ProveedoresConPrecio(new[] { Oferta(a, 10m), Oferta(a, 12m), Oferta(Guid.NewGuid(), 0m) }));
        Assert.Equal(2, ComparadorReglas.ProveedoresConPrecio(new[] { Oferta(a, 10m), Oferta(Guid.NewGuid(), 12m) }));
    }

    private static BasketProveedorFilaDto Fila(string nombre, int cubre, decimal total, decimal sobreprecio)
        => new(Guid.NewGuid(), nombre, cubre, 0, total, false, sobreprecio);

    private static CotizacionDto Oferta(Guid prov, decimal precio)
        => new(Guid.NewGuid(), prov, "P", precio, "", "", "", null, null, default(RequerimientoCotizacionFuente), null, null, null);
}
