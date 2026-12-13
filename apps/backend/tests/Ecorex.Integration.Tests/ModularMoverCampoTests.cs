using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Directorio;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Directorio Modular: mover un campo a otra seccion lleva sus datos (la ficha de cada tercero) y no toca los de
/// otra empresa. Los campos de sistema y las claves repetidas en el destino no se mueven.
/// </summary>
public abstract class ModularMoverCampoTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ModularMoverCampoTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Mueve_el_campo_con_sus_datos_y_al_final_del_destino()
    {
        var a = await SeedTenantAsync("Mover A");
        var b = await SeedTenantAsync("Mover B");
        var campoA = await SeedCampoAsync(a, "mod_a", "zona");
        await SeedCampoAsync(a, "mod_b", "existente", sortOrder: 4);
        await SeedCampoAsync(b, "mod_a", "zona");
        var conDato = await SeedTerceroAsync(a, "{\"mod_a\":{\"zona\":\"Norte\",\"otro\":\"x\"}}");
        var sinDato = await SeedTerceroAsync(a, "{\"mod_a\":{\"otro\":\"y\"}}");
        var ajeno = await SeedTerceroAsync(b, "{\"mod_a\":{\"zona\":\"Sur\"}}");

        await using (var ctx = _fixture.CreateContext(a))
        {
            var (registros, error) = await Servicio(ctx, a).MoverCampoASeccionAsync(campoA, "mod_b");
            Assert.Null(error);
            Assert.Equal(1, registros);
        }

        await using var leer = _fixture.CreateContext(a);
        var def = await leer.TerceroFieldDefinitions.AsNoTracking().SingleAsync(f => f.Id == campoA);
        Assert.Equal("mod_b", def.FichaKey);
        Assert.Equal(5, def.SortOrder);
        var fichas = await FichasAsync(a, conDato);
        Assert.Equal("Norte", fichas["mod_b"]["zona"]);
        Assert.False(fichas["mod_a"].ContainsKey("zona"));
        Assert.Equal("x", fichas["mod_a"]["otro"]);
        Assert.False((await FichasAsync(a, sinDato)).ContainsKey("mod_b"));
        Assert.Equal("Sur", (await FichasAsync(b, ajeno))["mod_a"]["zona"]);   // otra empresa: intacta
    }

    [Fact]
    public async Task Sistema_y_clave_repetida_no_se_mueven()
    {
        var a = await SeedTenantAsync("Mover C");
        var sistema = await SeedCampoAsync(a, "mod_a", "codigo", isSystem: true);
        var repetida = await SeedCampoAsync(a, "mod_a", "zona");
        await SeedCampoAsync(a, "mod_b", "zona");

        await using var ctx = _fixture.CreateContext(a);
        var svc = Servicio(ctx, a);
        Assert.NotNull((await svc.MoverCampoASeccionAsync(sistema, "mod_b")).Error);
        Assert.NotNull((await svc.MoverCampoASeccionAsync(repetida, "mod_b")).Error);
        Assert.NotNull((await svc.MoverCampoASeccionAsync(repetida, "mod_no_existe")).Error);
    }

    // ---- Helpers ----

    private static DirectorioModularConfigService Servicio(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, ctx, new TestTenantContext(tenantId));

    private async Task<Dictionary<string, Dictionary<string, string>>> FichasAsync(Guid tenantId, Guid id)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var json = await ctx.Terceros.AsNoTracking().Where(t => t.Id == id).Select(t => t.FichasJson).SingleAsync();
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json!)!;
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
            foreach (var key in new[] { "mod_a", "mod_b" })
            {
                ctx.TerceroFichaDefinitions.Add(new TerceroFichaDefinition { TenantId = id, FichaKey = key, Title = key });
            }
            await ctx.SaveChangesAsync();
        }
        return id;
    }

    private async Task<Guid> SeedCampoAsync(Guid tenantId, string ficha, string key, bool isSystem = false, int sortOrder = 0)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var f = new TerceroFieldDefinition
        {
            TenantId = tenantId,
            FichaKey = ficha,
            FieldKey = key,
            Label = key,
            FieldType = TerceroFieldType.Text,
            IsSystem = isSystem,
            SortOrder = sortOrder
        };
        ctx.TerceroFieldDefinitions.Add(f);
        await ctx.SaveChangesAsync();
        return f.Id;
    }

    private async Task<Guid> SeedTerceroAsync(Guid tenantId, string fichasJson)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var t = new Tercero
        {
            TenantId = tenantId,
            Nombre = "T " + Guid.NewGuid().ToString("N")[..6],
            DirectoryEngine = DirectoryEngine.Modular,
            FichasJson = fichasJson
        };
        ctx.Terceros.Add(t);
        await ctx.SaveChangesAsync();
        return t.Id;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; }
    }
}

/// <summary>Motor PostgreSQL.</summary>
public sealed class ModularMoverCampoTests_Postgres
    : ModularMoverCampoTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ModularMoverCampoTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}
