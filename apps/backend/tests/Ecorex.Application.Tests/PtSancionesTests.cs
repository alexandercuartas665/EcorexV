using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>Exposicion del art. 260-11 e informe pais por pais.</summary>
public class PtSancionesTests
{
    private const decimal MM = 1_000_000m;
    private static readonly DateOnly Vence = new(2026, 9, 9);
    private static PtReglas Reglas(Action<PtParametroAnio>? cambio = null) { var p = PtCatalogo.CrearBase(Guid.NewGuid(), 2025); cambio?.Invoke(p); return PtReglas.De(p); }
    private static decimal Miles(decimal x) => Math.Round(x / 1000, MidpointRounding.AwayFromZero) * 1000;

    [Fact]
    public void TodasLasConductas_TienenTarifaYTope()
    {
        var r = Reglas();
        foreach (var c in PtSanciones.Conductas)
        {
            foreach (var total in new[] { 1 * MM, 90_000 * MM })
            {
                Assert.True(PtSanciones.Calcular(r, c, total, total, Vence, new DateOnly(2026, 9, 11), false).Valor > 0, c.Clave);
                Assert.True(PtSanciones.Calcular(r, c, total, total, Vence, new DateOnly(2027, 1, 11), false).Valor > 0, c.Clave);
            }
        }
    }

    [Fact]
    public void Extemporaneidad_PorTramos()
    {
        var r = Reglas();
        var b1 = PtSanciones.De("B1");
        decimal V(decimal valor, DateOnly? cuando) => PtSanciones.Calcular(r, b1, valor, valor, Vence, cuando, false).Valor;
        Assert.Equal(0, V(5000 * MM, null));
        Assert.Equal(0, V(5000 * MM, Vence));
        Assert.Equal(Miles(5000 * MM * 0.0002m), V(5000 * MM, new DateOnly(2026, 9, 16)));   // 5 dias habiles
        Assert.Equal(Miles(5000 * MM * 0.001m), V(5000 * MM, new DateOnly(2026, 9, 17)));    // el sexto ya es un mes
        Assert.Equal(Miles(5000 * MM * 0.002m), V(5000 * MM, new DateOnly(2026, 10, 10)));   // fraccion de mes
        Assert.Equal(Miles(15000 * r.UvtSancion), V(900_000 * MM, new DateOnly(2028, 9, 9))); // tope total
        Assert.Equal(Miles(r.SancionMinima * r.UvtSancion), V(1000, new DateOnly(2026, 9, 10)));
    }

    [Theory]
    [InlineData("2026-09-09", "2026-09-10", 1)]
    [InlineData("2026-09-09", "2026-10-09", 1)]
    [InlineData("2026-09-09", "2026-10-10", 2)]
    [InlineData("2026-01-31", "2026-02-28", 1)]
    [InlineData("2026-01-31", "2026-03-01", 2)]
    public void Meses_CuentaLaFraccion(string desde, string hasta, int meses)
        => Assert.Equal(meses, PtSanciones.Meses(DateOnly.Parse(desde, System.Globalization.CultureInfo.InvariantCulture), DateOnly.Parse(hasta, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void LasOpcionesDelAno_CambianElResultado()
    {
        var omite = PtSanciones.De("B3");
        PtSancionResultado C(PtReglas r, bool reducida = false) => PtSanciones.Calcular(r, omite, 10_000 * MM, 10_000 * MM, null, null, reducida);
        var r = Reglas(p => p.UmbralTopeMenor = 500_000);
        Assert.Equal(Miles(1000 * r.UvtSancion), C(r).Valor);
        Assert.Contains("1.000 UVT", C(r).Limite);
        Assert.Contains("3.000 UVT", string.Join(" ", C(Reglas()).Pasos)); // con 80.000 UVT ya rige el tope mayor
        Assert.InRange(C(r, true).Valor - C(r).Valor * 0.5m, -1000, 1000);
        Assert.InRange(C(Reglas(p => (p.ReduccionSancion, p.UmbralTopeMenor) = (25, 500_000)), true).Valor - C(r).Valor * 0.75m, -1000, 1000);
    }

    [Fact]
    public void Correccion_DependeDeLaObligacionYDelMomento()
    {
        Assert.Equal(("B2", true), P(PtObligacion.DI, PtSituacion.Voluntaria));
        Assert.Equal(("B2", false), P(PtObligacion.DI, PtSituacion.TrasRequerimiento));
        Assert.Equal(("A7", false), P(PtObligacion.IL, PtSituacion.Voluntaria));
        Assert.Equal(("A7P", false), P(PtObligacion.IL, PtSituacion.TrasRequerimiento));
        static (string, bool) P(PtObligacion o, PtSituacion s) { var (c, r) = PtSanciones.DeCorreccion(o, s); return (c.Clave, r); }
    }

    [Fact]
    public void Base_UnPrestamoCuentaPorSuPrincipal()
    {
        var prestamo = PtSujecion.Tipos.First(t => t.EsPrestamo).Codigo;
        Assert.Equal(1100m, PtSanciones.Base([("30", 100, null), (prestamo, 5, 1000)]));
    }

    [Fact]
    public void PaisPorPais_DiceLoQueFalta()
    {
        var e = new PtEncargo();
        Assert.Equal(3, PtCbc.Faltas(e, false, [], []).Count);
        (e.CbcEntidad, e.CbcPais, e.CbcTaxId) = ("X", "Chile", "1");
        Assert.Empty(PtCbc.Faltas(e, false, [], []));
        Assert.Single(PtCbc.Faltas(e, true, [], []));
        var j = new PtCbcJurisdiccion { Pais = "Chile" };
        Assert.Equal(["9 cifra(s) de Chile", "las entidades de Chile"], PtCbc.Faltas(e, true, [j], []));
        foreach (var (campo, _) in PtCbc.Cifras) { PtCbc.Poner(j, campo, 0); Assert.Equal(0, PtCbc.Valor(j, campo)); }
        Assert.Empty(PtCbc.Faltas(e, true, [j], [new PtCbcEntidad { Pais = "Chile", Nombre = "X", Actividades = "1,13" }]));
        Assert.True(PtMaestro.SinMotivo(" No aplica. "));
        Assert.False(PtMaestro.SinMotivo("No aplica: el grupo no tiene intangibles"));
    }
}
