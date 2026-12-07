using System.Text.Json;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Workflows;

namespace Ecorex.Application.Tests;

/// <summary>Recepcion de mercancia de la Orden de compra: empate por clave, reparto entre lineas del mismo producto
/// y criterio de linea COMPLETA (recibido &gt;= pedido y sin novedad).</summary>
public class OcRecepcionTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    [Fact]
    public void Recibido_completo_sin_novedad_cierra_la_linea()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:guantes", 10m)], [new("d:guantes", 10m, "Sin novedad", null)]);
        Assert.True(r[0].Completa);
        Assert.Equal(10m, r[0].Recibida);
    }

    [Fact]
    public void Faltante_deja_la_linea_pendiente()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:guantes", 10m)], [new("d:guantes", 7m, "Faltante", "llegaron 7")]);
        Assert.False(r[0].Completa);
        Assert.Equal("Faltante", r[0].Novedad);
        Assert.Equal("llegaron 7", r[0].Observacion);
    }

    [Fact]
    public void Cantidad_completa_pero_con_novedad_no_cierra()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:guantes", 10m)], [new("d:guantes", 10m, "Danado", null)]);
        Assert.False(r[0].Completa);
    }

    [Fact]
    public void Linea_sin_fila_queda_pendiente_con_cero()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:guantes", 10m), new(B, "d:casco", 2m)], [new("d:guantes", 10m, null, null)]);
        Assert.True(r[0].Completa);
        Assert.False(r[1].Completa);
        Assert.Equal(0m, r[1].Recibida);
    }

    [Fact]
    public void Varias_lineas_del_mismo_producto_reparten_en_orden()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:lamina", 5m), new(B, "d:lamina", 5m)], [new("d:lamina", 7m, "", null)]);
        Assert.True(r[0].Completa);
        Assert.Equal(5m, r[0].Recibida);
        Assert.False(r[1].Completa);
        Assert.Equal(2m, r[1].Recibida);
    }

    [Fact]
    public void Faltante_con_cantidad_completa_se_da_por_resuelto()
    {
        var r = OcRecepcion.Evaluar([new(A, "d:casco", 8m)], [new("d:casco", 8m, "Faltante", null)]);
        Assert.True(r[0].Completa);
    }

    [Fact]
    public void Reposicion_suma_entregas_y_usa_la_novedad_mas_reciente()
    {
        var entregas = new List<IReadOnlyList<OcRecepcionFila>>
        {
            new List<OcRecepcionFila> { new("d:casco", 5m, "Faltante", "faltan 3"), new("d:guantes", 10m, "Sin novedad", null) },
            new List<OcRecepcionFila> { new("d:casco", 3m, "Sin novedad", "reposicion") },
        };
        var filas = OcRecepcion.Consolidar(entregas);
        var casco = Assert.Single(filas, f => f.Clave == "d:casco");
        Assert.Equal(8m, casco.Recibida);
        Assert.Null(casco.Novedad);
        Assert.Equal("faltan 3 | reposicion", casco.Observacion);

        var r = OcRecepcion.Evaluar([new(A, "d:casco", 8m), new(B, "d:guantes", 10m)], filas);
        Assert.All(r, x => Assert.True(x.Completa));
    }

    [Fact]
    public void Novedad_de_la_ultima_entrega_sigue_bloqueando()
    {
        var entregas = new List<IReadOnlyList<OcRecepcionFila>>
        {
            new List<OcRecepcionFila> { new("d:casco", 5m, "Sin novedad", null) },
            new List<OcRecepcionFila> { new("d:casco", 3m, "Danado", null) },
        };
        var r = OcRecepcion.Evaluar([new(A, "d:casco", 8m)], OcRecepcion.Consolidar(entregas));
        Assert.False(r[0].Completa);
        Assert.Equal("Danado", r[0].Novedad);
    }

    [Fact]
    public void Por_reponer_es_lo_que_falta_o_lo_pedido_si_hay_novedad()
    {
        Assert.Equal(3m, OcRecepcion.PorReponer(new(A, 8m, 5m, false, "Faltante", null)));
        Assert.Equal(8m, OcRecepcion.PorReponer(new(A, 8m, 8m, false, "Danado", null)));
        Assert.Equal(0m, OcRecepcion.PorReponer(new(A, 8m, 8m, true, null, null)));
    }

    [Theory]
    [InlineData("{\"value\":\"607860\",\"type\":\"Number\"}", "607.860")]
    [InlineData("{\"value\":\"1234.5\",\"type\":\"Number\"}", "1.234,5")]
    [InlineData("{\"value\":\"607860\",\"type\":\"Text\"}", null)]
    [InlineData("{\"value\":\"abc\",\"type\":\"Number\"}", null)]
    public void Token_numerico_con_miles(string json, string? esperado)
    {
        using var doc = JsonDocument.Parse(json);
        var value = doc.RootElement.GetProperty("value").GetString()!;
        Assert.Equal(esperado, NotifyTokenResolver.FormatNumber(doc.RootElement, value));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("SIN NOVEDAD", true)]
    [InlineData("Ninguna", true)]
    [InlineData("Faltante", false)]
    [InlineData("No corresponde", false)]
    public void Texto_de_novedad(string? novedad, bool sin) => Assert.Equal(sin, OcRecepcion.EsSinNovedad(novedad));

    [Theory]
    [InlineData("OC-0001 Orden de compra: PROVEEDOR PRUEBA (2 articulos)", "OC-0001")]
    [InlineData("OCA-0012 orden de compra: X", "OCA-0012")]
    [InlineData("Orden de compra: sin consecutivo", null)]
    [InlineData("Compra Sodimac", null)]
    [InlineData(null, null)]
    public void Numero_de_oc_desde_el_titulo(string? titulo, string? esperado)
        => Assert.Equal(esperado, RequerimientoService.OcNumeroDeTitulo(titulo));
}
