using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Enums;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Condiciones de pago -> dias de credito (comparador y fecha de pago de la planificacion).</summary>
public class ComprasPagoTests
{
    [Theory]
    [InlineData("Contado", 0)]
    [InlineData("de contado contra entrega", 0)]
    [InlineData("Anticipado 50%", 0)]
    [InlineData("Pago inmediato", 0)]
    [InlineData("Credito 30 dias", 30)]
    [InlineData("45 dias", 45)]
    [InlineData("a 60", 60)]
    [InlineData("2 meses", 60)]
    [InlineData("3 semanas", 21)]
    public void DiasCredito_interpreta_el_texto(string texto, int esperado)
        => Assert.Equal(esperado, ComprasPago.DiasCredito(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a convenir")]
    public void DiasCredito_sin_dato_es_null(string? texto)
        => Assert.Null(ComprasPago.DiasCredito(texto));

    private static readonly DateTime Hoy = new(2026, 12, 22);

    [Theory]
    // Con orden emitida (4) o recibida (5): por pagar hasta su fecha de pago inclusive; despues se da por pagada.
    [InlineData(RequerimientoEstado.Cerrado, -20, 10, CompromisoSituacion.PorPagar)]
    [InlineData(RequerimientoEstado.Cerrado, -30, 0, CompromisoSituacion.PorPagar)]
    [InlineData(RequerimientoEstado.Cerrado, -31, -1, CompromisoSituacion.Pagada)]
    [InlineData(RequerimientoEstado.Ejecutado, -5, 25, CompromisoSituacion.PorPagar)]
    [InlineData(RequerimientoEstado.Ejecutado, -5, -5, CompromisoSituacion.Pagada)]
    // Sin orden emitida: manda la fecha de COMPRA, aunque el pago a credito caiga en el futuro.
    [InlineData(RequerimientoEstado.ConProveedor, -1, 29, CompromisoSituacion.SinComprar)]
    [InlineData(RequerimientoEstado.EnOrdenCompra, -1, 29, CompromisoSituacion.SinComprar)]
    [InlineData(RequerimientoEstado.ConProveedor, 0, 0, CompromisoSituacion.PorPagar)]
    [InlineData(RequerimientoEstado.EnOrdenCompra, 3, 33, CompromisoSituacion.PorPagar)]
    public void Situacion_de_la_compra_frente_a_la_caja(RequerimientoEstado estado, int diasCompra, int diasPago, CompromisoSituacion esperada)
        => Assert.Equal(esperada, ComprasPago.Situacion(estado, Hoy.AddDays(diasCompra), Hoy.AddDays(diasPago), Hoy));
}
