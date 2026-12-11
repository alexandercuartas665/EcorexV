using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Importacion de terceros con ACTUALIZACION (ITerceroService.ImportRowAsync), en matriz dual PG / SQL Server:
/// crea los nuevos, actualiza los existentes SOLO con las celdas llenas (lo vacio conserva), cuenta "sin
/// cambios", omite si se apaga actualizar, no adivina ante documentos repetidos y no cruza de empresa.
/// La busqueda por documento usa Trim().ToLower() en la consulta: solo ejecutandola en cada motor se sabe
/// que traduce.
/// </summary>
public abstract class TerceroImportUpsertTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected TerceroImportUpsertTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Existente_se_actualiza_solo_con_celdas_llenas()
    {
        var tenantId = await SeedTenantAsync("Imp Upsert A");
        var existenteId = await SeedTerceroAsync(tenantId, new Tercero
        {
            Nombre = "Acme SAS",
            Tipo = TerceroTipo.Empresa,
            Perfiles = TerceroPerfil.Cliente,
            IdTipo = TerceroIdTipo.Nit,
            IdValor = "900111",
            Ciudad = "Cali",
            Email = "viejo@acme.test",
            Telefono = "3000000000",
            FichasJson = "{\"cliente\":{\"segmento\":\"Oro\"}}"
        });

        // Fila con documento igual (con espacios y otra caja), correo nuevo, ciudad y telefono VACIOS.
        var row = Row("Acme SAS", numeroId: " 900111 ", email: "nuevo@acme.test");
        var outcome = await RunAsync(tenantId, s => s.ImportRowAsync(row, actualizarExistentes: true));
        Assert.Equal(TerceroImportAccion.Actualizado, outcome.Accion);
        Assert.Equal(existenteId, outcome.Id);

        await using var ctx = _fixture.CreateContext(tenantId);
        var t = await ctx.Terceros.AsNoTracking().SingleAsync(x => x.Id == existenteId);
        Assert.Equal("nuevo@acme.test", t.Email);
        Assert.Equal("Cali", t.Ciudad);                  // celda vacia: conserva
        Assert.Equal("3000000000", t.Telefono);          // celda vacia: conserva
        Assert.Equal(TerceroPerfil.Cliente, t.Perfiles);  // perfiles vacio: no impone "Ninguno"
        Assert.Contains("Oro", t.FichasJson);             // fichas intactas
        Assert.Equal(1, await ctx.Terceros.CountAsync()); // no duplico

        // Reimportar la misma fila: ya no hay nada que cambiar.
        var again = await RunAsync(tenantId, s => s.ImportRowAsync(row, actualizarExistentes: true));
        Assert.Equal(TerceroImportAccion.SinCambios, again.Accion);
    }

    [Fact]
    public async Task Nuevo_se_crea_y_existente_se_omite_si_no_se_actualiza()
    {
        var tenantId = await SeedTenantAsync("Imp Upsert B");
        await SeedTerceroAsync(tenantId, new Tercero { Nombre = "Sin Documento Ltda", Tipo = TerceroTipo.Empresa, IdTipo = TerceroIdTipo.Ninguno });

        var creado = await RunAsync(tenantId, s => s.ImportRowAsync(Row("Nueva SAS", numeroId: "800222"), actualizarExistentes: true));
        Assert.Equal(TerceroImportAccion.Creado, creado.Accion);

        // Sin documento: identidad por nombre (normalizado). Con actualizar apagado, se omite.
        var omitido = await RunAsync(tenantId, s => s.ImportRowAsync(Row("  sin documento ltda ", email: "x@y.test"), actualizarExistentes: false));
        Assert.Equal(TerceroImportAccion.Omitido, omitido.Accion);

        await using var ctx = _fixture.CreateContext(tenantId);
        Assert.Equal(2, await ctx.Terceros.CountAsync());
        Assert.Null(await ctx.Terceros.Where(t => t.Nombre == "Sin Documento Ltda").Select(t => t.Email).SingleAsync());
    }

    [Fact]
    public async Task Documento_repetido_no_adivina_y_no_cruza_de_empresa()
    {
        var a = await SeedTenantAsync("Imp Upsert C1");
        var b = await SeedTenantAsync("Imp Upsert C2");
        await SeedTerceroAsync(a, new Tercero { Nombre = "Uno", Tipo = TerceroTipo.Empresa, IdTipo = TerceroIdTipo.Nit, IdValor = "700333" });
        await SeedTerceroAsync(a, new Tercero { Nombre = "Dos", Tipo = TerceroTipo.Empresa, IdTipo = TerceroIdTipo.Nit, IdValor = "700333" });

        var ambiguo = await RunAsync(a, s => s.ImportRowAsync(Row("Tres", numeroId: "700333"), actualizarExistentes: true));
        Assert.Equal(TerceroImportAccion.Fallido, ambiguo.Accion);
        Assert.Contains("varios terceros", ambiguo.Error);

        // El mismo documento en OTRA empresa: no ve los de A, crea el suyo.
        var enB = await RunAsync(b, s => s.ImportRowAsync(Row("Uno de B", numeroId: "700333"), actualizarExistentes: true));
        Assert.Equal(TerceroImportAccion.Creado, enB.Accion);

        await using var ctxA = _fixture.CreateContext(a);
        Assert.Equal(2, await ctxA.Terceros.CountAsync());
        Assert.DoesNotContain(await ctxA.Terceros.Select(t => t.Nombre).ToListAsync(), n => n == "Uno de B");
    }

    // ---- Helpers ----

    private static TerceroImportXlsx.TerceroImportRow Row(string nombre, string? numeroId = null, string? email = null)
        => new(RowNumber: 2, Nombre: nombre, Tipo: TerceroTipo.Empresa, Perfiles: TerceroPerfil.Ninguno,
            Estado: TerceroEstado.Activo, IdTipo: numeroId is null ? TerceroIdTipo.Ninguno : TerceroIdTipo.Nit,
            NumeroId: numeroId, Ciudad: null, Sector: null, Cargo: null, Email: email, Telefono: null,
            Vendedor: null, VendedorAsesorId: null, Error: null,
            TipoDado: false, PerfilesDado: false, EstadoDado: false, IdTipoDado: false);

    private async Task<TerceroImportOutcome> RunAsync(Guid tenantId, Func<ITerceroService, Task<TerceroImportOutcome>> action)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var tenant = new TestTenantContext(tenantId);
        var svc = new TerceroService(ctx, _fixture.CreateFactory(tenantId), tenant, new DirectoryVariantService(ctx, tenant),
            new DataLookupService(ctx, new DataContainerService(ctx, tenant)),
            new TerceroDefaultsService(ctx, new DataLookupService(ctx, new DataContainerService(ctx, tenant))));
        return await action(svc);
    }

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = name });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> SeedTerceroAsync(Guid tenantId, Tercero t)
    {
        t.Id = Guid.CreateVersion7();
        t.TenantId = tenantId;
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.Terceros.Add(t);
        await ctx.SaveChangesAsync();
        return t.Id;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class TerceroImportUpsertTests_Postgres
    : TerceroImportUpsertTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public TerceroImportUpsertTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class TerceroImportUpsertTests_SqlServer
    : TerceroImportUpsertTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public TerceroImportUpsertTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
