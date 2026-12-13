using Ecorex.Application.Catalogos;
using Ecorex.Domain.Entities;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Ciudades de otros paises (ADR-0243): el campo Geografia las pide por pais; el Directorio (listado, busqueda,
/// departamentos y municipios) sigue viendo solo Colombia.
/// </summary>
public abstract class CiudadCatalogPaisTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CiudadCatalogPaisTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task CiudadesPorPais_FiltraPorPais_YElDirectorioSigueSoloEnColombia()
    {
        // Catalogo GLOBAL: pais y nombres unicos para no depender de otras pruebas.
        var sufijo = Guid.CreateVersion7().ToString("N")[..8];
        var pais = "Pais-" + sufijo;
        await using (var seed = _fixture.CreateContext(null))
        {
            seed.Ciudades.AddRange(
                new Ciudad { Nombre = "Zulu " + sufijo, Pais = pais },
                new Ciudad { Nombre = "Alfa " + sufijo, Pais = pais },
                new Ciudad { Nombre = "Otra " + sufijo, Pais = "Otro-" + sufijo });
            await seed.SaveChangesAsync();
        }

        await using var circuito = _fixture.CreateContext(null);
        var svc = new CiudadCatalogService(circuito, new ApplicationDbContextFactory(() => _fixture.CreateContext(null)));

        // Case-insensitive por pais, ordenado por nombre; y con termino.
        Assert.Equal(new[] { "Alfa " + sufijo, "Zulu " + sufijo }, await svc.ListCiudadesPorPaisAsync(pais.ToUpperInvariant()));
        Assert.Equal(new[] { "Zulu " + sufijo }, await svc.ListCiudadesPorPaisAsync(pais, "zul"));
        Assert.Empty(await svc.ListCiudadesPorPaisAsync(""));

        // El Directorio no ve ciudades de otros paises.
        Assert.Empty(await svc.SearchAsync(sufijo));
        Assert.DoesNotContain(await svc.ListAsync(), c => c.Nombre.EndsWith(sufijo, StringComparison.Ordinal));
    }

    [Fact]
    public void SeedMundo_EmbebidoValido_SinColombia_TopeTrescientos()
    {
        var filas = CiudadesMundoSeedData.Leer();
        Assert.True(filas.Count > 1000, $"el CSV embebido trae {filas.Count} filas");
        Assert.DoesNotContain(filas, f => f.Pais == GeoPaises.Colombia);
        Assert.All(filas, f => Assert.Contains(f.Pais, GeoPaises.Todos));
        Assert.All(filas.GroupBy(f => f.Pais), g => Assert.InRange(g.Count(), 1, 300));
        Assert.All(filas, f => Assert.DoesNotMatch("[^\\x20-\\x7E]", f.Nombre));
        Assert.Contains(("Mexico", "Guadalajara"), filas);
        Assert.Contains(("Peru", "Lima"), filas);

        Assert.Equal(new[] { ("Chile", "Santiago") }, CiudadesMundoSeedData.Parse("# comentario\n\nChile;Santiago\nmala\n;x\n"));
    }
}

public sealed class CiudadCatalogPaisTests_Postgres
    : CiudadCatalogPaisTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public CiudadCatalogPaisTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

public sealed class CiudadCatalogPaisTests_SqlServer
    : CiudadCatalogPaisTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public CiudadCatalogPaisTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
