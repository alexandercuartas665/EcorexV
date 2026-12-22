using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

public sealed class RequerimientoListaTests
{
    private static readonly DateTime Hoy = new(2026, 12, 22);

    [Fact]
    public void PorUrgencia_PrimeroLoQueSeNecesitaAntes_SinFechaDespues_YLoCompradoAlFinal()
    {
        var orden = RequerimientoLista.PorUrgencia(new[]
        {
            Fila("Sin fecha", null),
            Fila("Comprada y vieja", 1, RequerimientoEstado.Ejecutado),
            Fila("Para el 28", 28),
            Fila("Cerrada", 2, RequerimientoEstado.Cerrado),
            Fila("Vencida el 10", 10),
            Fila("B para el 24", 24),
            Fila("A para el 24", 24),
        });

        Assert.Equal(
            new[] { "Vencida el 10", "A para el 24", "B para el 24", "Para el 28", "Sin fecha", "Comprada y vieja", "Cerrada" },
            orden.Select(r => r.Descripcion));
    }

    [Fact]
    public void GruposPorUrgencia_CadaGrupoValeLoQueSuNecesidadPendienteMasUrgente()
    {
        var tarde = new[] { Fila("Tarde", 5, RequerimientoEstado.Cerrado), Fila("Tarde", 28) };
        var pronto = new[] { Fila("Pronto", null), Fila("Pronto", 23) };

        var orden = RequerimientoLista.GruposPorUrgencia(new[] { tarde, pronto });

        Assert.Equal(new[] { "Pronto", "Tarde" }, orden.Select(g => g[0].Descripcion));
        Assert.Equal(28, RequerimientoLista.FechaMasUrgente(tarde)!.Value.Day);
    }

    [Theory]
    [InlineData(RequerimientoEstado.Recibido, 21, true)]
    [InlineData(RequerimientoEstado.EnOrdenCompra, 21, true)]
    [InlineData(RequerimientoEstado.Recibido, 22, false)]
    [InlineData(RequerimientoEstado.Ejecutado, 21, false)]
    [InlineData(RequerimientoEstado.Cerrado, 21, false)]
    public void Vencida_SoloSiPasoLaFechaYSigueSinComprarse(RequerimientoEstado estado, int dia, bool esperado)
        => Assert.Equal(esperado, RequerimientoLista.Vencida(estado, Fecha(dia), Hoy));

    [Fact]
    public void Faltantes_NombraCadaDatoQueFalta()
    {
        Assert.Empty(RequerimientoLista.Faltantes("Taller", "Und", Fecha(1)));
        Assert.Equal(new[] { "fecha de necesidad", "unidad", "area" }, RequerimientoLista.Faltantes(" ", "", null));
        Assert.Equal(new[] { "area" }, RequerimientoLista.Faltantes(null, "Und", Fecha(1)));
    }

    private static DateTimeOffset? Fecha(int? dia) => dia is { } d ? new DateTimeOffset(2026, 12, d, 0, 0, 0, TimeSpan.Zero) : null;

    private static RequerimientoDto Fila(string nombre, int? dia, RequerimientoEstado estado = RequerimientoEstado.Recibido)
        => new(Guid.NewGuid(), null, null, "Taller", null, null, null, nombre, 1m, "Und", Fecha(dia), estado, nombre, 0, 0m, 0m,
            Array.Empty<RequerimientoHijoDto>());
}
