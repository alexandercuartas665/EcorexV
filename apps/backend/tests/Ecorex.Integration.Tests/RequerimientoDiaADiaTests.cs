using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Dia a dia de compras: borrado recuperable de necesidades y datos obligatorios al crear a mano.</summary>
public abstract class RequerimientoDiaADiaTestsBase
{
    private static readonly DateTimeOffset Fecha = new(2026, 12, 28, 0, 0, 0, TimeSpan.Zero);
    private readonly TenantIsolationDbFixture _fixture;

    protected RequerimientoDiaADiaTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Eliminar_LaOcultaDelModulo_PeroSeRecuperaEnLaBase()
    {
        var tenantId = await SembrarTenantAsync();
        Guid id;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            id = (await Servicio(ctx, tenantId).CrearAsync(Alta("Lamina", "Taller", "Und", Fecha)))!.Id;
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            Assert.True(await Servicio(ctx, tenantId).DeleteAsync(id));
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            Assert.Empty(await Servicio(ctx, tenantId).ListAsync(new RequerimientoFiltro()));
            Assert.False(await Servicio(ctx, tenantId).DeleteAsync(id));
            var fila = await ctx.RequerimientosCompra.IgnoreQueryFilters().SingleAsync(r => r.Id == id && r.TenantId == tenantId);
            Assert.True(fila.IsDeleted);
            Assert.NotNull(fila.DeletedAt);
            fila.IsDeleted = false;
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            Assert.Equal("Lamina", Assert.Single(await Servicio(ctx, tenantId).ListAsync(new RequerimientoFiltro())).Descripcion);
        }
    }

    [Fact]
    public async Task Eliminar_NoDejaSiYaTieneComprasPlanificadas()
    {
        var tenantId = await SembrarTenantAsync();
        await using var ctx = _fixture.CreateContext(tenantId);
        var r = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Tubo", Cantidad = 5, UnidadMedida = "Und" };
        ctx.RequerimientosCompra.Add(r);
        ctx.RequerimientoCompraHijos.Add(new RequerimientoCompraHijo { TenantId = tenantId, RequerimientoId = r.Id, Cantidad = 5 });
        await ctx.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Servicio(ctx, tenantId).DeleteAsync(r.Id));
        Assert.Single(await Servicio(ctx, tenantId).ListAsync(new RequerimientoFiltro()));
    }

    [Fact]
    public async Task Crear_AManoExigeLosDatos_DeRequisicionNo_YElAreaPuedeSalirDelOrigen()
    {
        var tenantId = await SembrarTenantAsync();
        await using var ctx = _fixture.CreateContext(tenantId);
        var origen = new RequerimientoOrigen { TenantId = tenantId, Nombre = "Proyectos", Area = "Ingenieria" };
        ctx.RequerimientoOrigenes.Add(origen);
        await ctx.SaveChangesAsync();
        var svc = Servicio(ctx, tenantId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CrearAsync(Alta("Disco", "", "", null)));
        Assert.Contains("fecha de necesidad, unidad, area", ex.Message);
        Assert.Empty(await svc.ListAsync(new RequerimientoFiltro()));

        var deRequisicion = await svc.CrearAsync(Alta("Disco", "", "", null) with { AltaManual = false });
        Assert.NotNull(deRequisicion);

        var conOrigen = await svc.CrearAsync(Alta("Broca", "", "Und", Fecha) with { OrigenId = origen.Id });
        Assert.Equal("Ingenieria", conOrigen!.Area);
    }

    [Fact]
    public async Task ActualizarDatos_CompletaLoQueFalta_PeroNoBorraNiTocaLoComprado()
    {
        var tenantId = await SembrarTenantAsync();
        await using var ctx = _fixture.CreateContext(tenantId);
        var svc = Servicio(ctx, tenantId);
        var id = (await svc.CrearAsync(Alta("Disco", "", "", null) with { AltaManual = false }))!.Id;

        var parcial = await svc.ActualizarDatosAsync(id, "", "Und", Fecha);
        Assert.Equal(("Und", Fecha, ""), (parcial!.UnidadMedida, parcial.FechaNecesidad, parcial.Area));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ActualizarDatosAsync(id, "Taller", "", Fecha));
        Assert.Contains("unidad", ex.Message);

        // Con una linea en orden de compra se puede corregir el area, no la unidad.
        ctx.RequerimientoCompraHijos.Add(new RequerimientoCompraHijo
        {
            TenantId = tenantId,
            RequerimientoId = id,
            Cantidad = 5,
            Estado = RequerimientoEstado.EnOrdenCompra,
        });
        await ctx.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ActualizarDatosAsync(id, "Taller", "Caja", Fecha));
        Assert.Equal("Taller", (await svc.ActualizarDatosAsync(id, "Taller", "Unidad", Fecha))!.Area);

        (await ctx.RequerimientosCompra.SingleAsync(r => r.Id == id)).Estado = RequerimientoEstado.Ejecutado;
        await ctx.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ActualizarDatosAsync(id, "Oficina", "Unidad", Fecha));
    }

    [Fact]
    public async Task RepetirLaReglaDeUnaRequisicion_NoCreaNada_NiAunqueSeCorrijaLaUnidad()
    {
        var tenantId = await SembrarTenantAsync();
        var requisicion = Guid.CreateVersion7();
        const string filas = """
            [{"producto":"Lamina HR","cantidad":"3","unidad":""},{"producto":"Tubo","cantidad":"2","unidad":"Metro"}]
            """;

        async Task<RuleVerbResult> EjecutarAsync()
        {
            await using var ctx = _fixture.CreateContext(tenantId);
            return await new GenerarRequerimientosDesdeTablaVerb(Servicio(ctx, tenantId), null!, ctx).ExecuteAsync(new RuleContext
            {
                TenantId = tenantId,
                RuleId = Guid.CreateVersion7(),
                TriggerKind = default,
                TaskItemId = requisicion,
                Params = new Dictionary<string, JsonElement> { ["tableField"] = JsonSerializer.SerializeToElement("detalle") },
                FormData = new Dictionary<string, string?> { ["detalle"] = filas },
            }, CancellationToken.None);
        }

        Assert.Equal(2, (await EjecutarAsync()).RecordsAffected);
        Assert.Equal(0, (await EjecutarAsync()).RecordsAffected);

        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var lamina = await ctx.RequerimientosCompra.SingleAsync(r => r.Descripcion == "Lamina HR");
            await Servicio(ctx, tenantId).ActualizarDatosAsync(lamina.Id, "Taller", "Und", Fecha);
        }
        Assert.Equal(0, (await EjecutarAsync()).RecordsAffected);

        await using var fin = _fixture.CreateContext(tenantId);
        Assert.Equal(2, await fin.RequerimientosCompra.CountAsync());
    }

    private static CrearRequerimientoRequest Alta(string producto, string area, string unidad, DateTimeOffset? fecha)
        => new(null, area, null, producto, 10m, unidad, fecha, AltaManual: true);

    private static RequerimientoService Servicio(IApplicationDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), null!, null!, null!, null!);

    private async Task<Guid> SembrarTenantAsync()
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Dia a dia" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class RequerimientoDiaADiaTests_Postgres(PostgresTenantIsolationFixture fixture)
    : RequerimientoDiaADiaTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class RequerimientoDiaADiaTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : RequerimientoDiaADiaTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
