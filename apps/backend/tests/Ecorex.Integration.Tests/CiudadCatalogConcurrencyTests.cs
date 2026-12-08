using Ecorex.Application.Catalogos;
using Ecorex.Domain.Entities;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Catalogo de ciudades bajo lecturas CONCURRENTES (v0.16.454, crash de SOLDARCO): un formulario con campos Geografia
/// ya llenos (prellenado, conversion, respuesta guardada) dispara varias consultas de departamentos y municipios a la
/// vez sobre el mismo circuito. Con el contexto scoped compartido EF lanzaba "A second operation was started on this
/// context instance" y tumbaba el circuito; con la fabrica de contextos efimeros (ADR-0138) cada lectura usa el suyo.
/// </summary>
public abstract class CiudadCatalogConcurrencyTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CiudadCatalogConcurrencyTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task LecturasSolapadas_SobreElMismoCircuito_NoChocan()
    {
        // Catalogo GLOBAL (sin tenant): departamento con nombre unico para no depender de otras pruebas.
        var dep = "DEP-" + Guid.CreateVersion7().ToString("N")[..10];
        await using (var seed = _fixture.CreateContext(null))
        {
            seed.Ciudades.AddRange(
                new Ciudad { Nombre = "Zeta", Departamento = dep },
                new Ciudad { Nombre = "Alfa", Departamento = dep },
                new Ciudad { Nombre = "Media", Departamento = dep });
            await seed.SaveChangesAsync();
        }

        // Un solo contexto "del circuito" compartido + la fabrica, como en produccion.
        await using var circuito = _fixture.CreateContext(null);
        var svc = new CiudadCatalogService(circuito, new ApplicationDbContextFactory(() => _fixture.CreateContext(null)));

        var municipios = Enumerable.Range(0, 8).Select(_ => svc.ListMunicipiosAsync(dep)).ToList();
        var departamentos = Enumerable.Range(0, 4).Select(_ => svc.ListDepartamentosAsync()).ToList();
        await Task.WhenAll(municipios.Cast<Task>().Concat(departamentos));

        Assert.All(municipios, t => Assert.Equal(new[] { "Alfa", "Media", "Zeta" }, t.Result));
        Assert.All(departamentos, t => Assert.Contains(dep, t.Result));
    }
}

public sealed class CiudadCatalogConcurrencyTests_Postgres
    : CiudadCatalogConcurrencyTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public CiudadCatalogConcurrencyTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

public sealed class CiudadCatalogConcurrencyTests_SqlServer
    : CiudadCatalogConcurrencyTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public CiudadCatalogConcurrencyTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
