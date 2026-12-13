using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Directorio Modular: en el alta Organizacion + Persona el correo del contacto ("correo_contacto") va solo a la
/// persona y el general ("correo") solo a la organizacion. Antes habia un solo correo y la empresa quedaba con el
/// del contacto.
/// </summary>
public abstract class ModularCorreoContactoTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ModularCorreoContactoTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Alta_conjunta_reparte_cada_correo_a_su_registro()
    {
        var tenantId = await SeedTenantAsync("Correo A");
        var (orgId, persona) = await CrearAsync(tenantId, new()
        {
            ["nombre_empresa"] = "Banco SAS",
            ["contacto"] = "Oscar",
            ["correo"] = "info@banco.co",
            ["correo_contacto"] = "oscar@banco.co"
        });

        Assert.Equal("info@banco.co", (await LeerAsync(tenantId, orgId)).Email);
        Assert.Equal("oscar@banco.co", persona.Email);
        Assert.Equal(orgId, persona.EmpresaId);
    }

    [Fact]
    public async Task Solo_correo_del_contacto_deja_la_empresa_sin_correo()
    {
        var tenantId = await SeedTenantAsync("Correo B");
        var (orgId, persona) = await CrearAsync(tenantId, new()
        {
            ["nombre_empresa"] = "Banco Dos SAS",
            ["contacto"] = "Lina",
            ["correo_contacto"] = "lina@banco.co"
        });

        var org = await LeerAsync(tenantId, orgId);
        Assert.Null(org.Email);
        Assert.DoesNotContain("lina@banco.co", org.FichasJson ?? string.Empty);
        Assert.Equal("lina@banco.co", persona.Email);
    }

    [Fact]
    public async Task Persona_sola_con_el_correo_general_lo_conserva()
    {
        var tenantId = await SeedTenantAsync("Correo C");
        await using var ctx = _fixture.CreateContext(tenantId);
        var (id, error) = await Servicio(ctx, tenantId).CreateTerceroAsync(new CreateModularTerceroRequest("publico", new()
        {
            ["mod_publica"] = new() { ["contacto"] = "Pedro", ["correo"] = "pedro@mail.co" }
        }));
        Assert.Null(error);
        Assert.Equal("pedro@mail.co", (await LeerAsync(tenantId, id!.Value)).Email);
    }

    // ---- Helpers ----

    private async Task<(Guid OrgId, Tercero Persona)> CrearAsync(Guid tenantId, Dictionary<string, string> publica)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var (id, error) = await Servicio(ctx, tenantId).CreateTerceroAsync(
            new CreateModularTerceroRequest("publico", new() { ["mod_publica"] = publica }));
        Assert.Null(error);
        await using var leer = _fixture.CreateContext(tenantId);
        var persona = await leer.Terceros.AsNoTracking().SingleAsync(t => t.Tipo == TerceroTipo.Persona);
        return (id!.Value, persona);
    }

    private DirectorioModularFichaService Servicio(EcorexDbContext ctx, Guid tenantId)
    {
        var tenant = new TestTenantContext(tenantId);
        return new DirectorioModularFichaService(ctx, ctx, tenant, new SequenceService(ctx, tenant), TimeProvider.System,
            new SinRestriccion(), new TerceroDefaultsService(ctx, new DataLookupService(ctx, new DataContainerService(ctx, tenant))));
    }

    private async Task<Tercero> LeerAsync(Guid tenantId, Guid id)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        return await ctx.Terceros.AsNoTracking().SingleAsync(t => t.Id == id);
    }

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var id = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = id, Name = name });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(id))
        {
            ctx.DirectorioCategorias.Add(new DirectorioCategoria { TenantId = id, CategoriaKey = "publico", Title = "Publico" });
            await ctx.SaveChangesAsync();
        }
        return id;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; }
    }

    private sealed class SinRestriccion : IDirectorioModularAccessService
    {
        public Task<ModularAreaAccess> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new ModularAreaAccess(true, new HashSet<string>()));
    }
}

/// <summary>Motor PostgreSQL.</summary>
public sealed class ModularCorreoContactoTests_Postgres
    : ModularCorreoContactoTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ModularCorreoContactoTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}
