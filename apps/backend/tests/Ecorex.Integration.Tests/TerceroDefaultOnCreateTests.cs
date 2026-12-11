using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Crm;
using Ecorex.Application.DataContainers;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.Gestor;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Valor por defecto al crear de un campo del Directorio (ADR-0231), en matriz dual PG / SQL Server: todo
/// registro nuevo nace con el, por cualquier puerta de entrada y en los dos motores; lo digitado manda y lo
/// existente no se toca.
/// </summary>
public abstract class TerceroDefaultOnCreateTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected TerceroDefaultOnCreateTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Organizacion_contacto_e_importado_nacen_con_el_primer_elemento()
    {
        var tenantId = await SeedTenantAsync("Def A");
        await SeedCampoAsync(tenantId, "comercial", TerceroFieldType.Select, "1. Registro inicial\n2. Cliente");

        await using var ctx = _fixture.CreateContext(tenantId);
        var svc = Terceros(ctx, tenantId);

        // Sin ningun perfil: en el modal la ficha comercial ni se veria, y aun asi nace con el estado.
        var org = (await svc.CreateAsync(new SaveTerceroRequest("Org SAS"))).Value!;
        var contacto = (await svc.CreateAsync(new SaveTerceroRequest("Ana", TerceroTipo.Persona, EmpresaId: org.Id))).Value!;
        var elegido = (await svc.CreateAsync(new SaveTerceroRequest("Elegido SAS",
            FichasJson: "{\"comercial\":{\"estado_ciclo\":\"2. Cliente\"}}"))).Value!;
        await svc.ImportRowAsync(Fila("Importada SAS"), actualizarExistentes: true);

        Assert.Equal("1. Registro inicial", await EstadoAsync(tenantId, org.Id));
        Assert.Equal("1. Registro inicial", await EstadoAsync(tenantId, contacto.Id));
        Assert.Equal("2. Cliente", await EstadoAsync(tenantId, elegido.Id));
        Assert.Equal("1. Registro inicial", await EstadoAsync(tenantId, await IdAsync(tenantId, "Importada SAS")));
    }

    [Fact]
    public async Task Al_editar_no_se_vuelve_a_estampar_y_sin_configurar_nace_vacio()
    {
        var tenantId = await SeedTenantAsync("Def B");
        await using var ctx = _fixture.CreateContext(tenantId);
        var svc = Terceros(ctx, tenantId);
        var viejo = (await svc.CreateAsync(new SaveTerceroRequest("Viejo SAS"))).Value!;
        Assert.Null(await EstadoAsync(tenantId, viejo.Id));

        await SeedCampoAsync(tenantId, "comercial", TerceroFieldType.Select, "1. Registro inicial\n2. Cliente");
        Assert.True((await svc.UpdateAsync(viejo.Id, new SaveTerceroRequest("Viejo SAS", Ciudad: "Cali"))).IsOk);
        Assert.Null(await EstadoAsync(tenantId, viejo.Id));
    }

    [Fact]
    public async Task Prospecto_incorporado_nace_con_el_valor()
    {
        var tenantId = await SeedTenantAsync("Def C");
        await SeedCampoAsync(tenantId, "comercial", TerceroFieldType.Select, "1. Registro inicial\n2. Cliente");
        var prospectoId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.ProspectosScrapeados.Add(new ProspectoScrapeado
        {
            Id = prospectoId,
            TenantId = tenantId,
            Fuente = "Maps",
            NombreCompleto = "Prospecto Uno",
            Direccion = "Calle 1"
        });
        await ctx.SaveChangesAsync();

        var tenant = new TestTenantContext(tenantId);
        var gestor = new GestorContactosService(ctx, tenant, new OportunidadEstadoService(ctx, tenant), Defaults(ctx, tenant));
        var res = await gestor.PromoverProspectoAsync(prospectoId);
        Assert.True(res.IsOk, res.Error);

        Assert.Equal("1. Registro inicial", await EstadoAsync(tenantId, res.Value));
        await using var leer = _fixture.CreateContext(tenantId);
        Assert.Contains("Calle 1", (await leer.Terceros.SingleAsync(t => t.Id == res.Value)).FichasJson);
    }

    [Fact]
    public async Task Lista_del_contenedor_primero_fijo_y_fila_borrada()
    {
        var tenantId = await SeedTenantAsync("Def D");
        var (tabla, col, filas) = await SeedTablaAsync(tenantId, "Sospechoso", "Contacto");
        var opciones = new DataLookupConfig(tabla, DisplayColumnId: col).ToJson();
        var campoId = await SeedCampoAsync(tenantId, "comercial", TerceroFieldType.Lookup, opciones);

        // Primer elemento = el primero que ve el usuario en la lista (orden alfabetico).
        Assert.Equal(filas["Contacto"].ToString(), await CrearYLeerAsync(tenantId, "Uno"));

        await CambiarDefaultAsync(tenantId, campoId, filas["Sospechoso"].ToString());
        Assert.Equal(filas["Sospechoso"].ToString(), await CrearYLeerAsync(tenantId, "Dos"));

        await CambiarDefaultAsync(tenantId, campoId, Guid.CreateVersion7().ToString());
        Assert.Null(await CrearYLeerAsync(tenantId, "Tres"));
    }

    [Fact]
    public async Task Cada_motor_y_cada_empresa_ven_solo_lo_suyo()
    {
        var a = await SeedTenantAsync("Def E1");
        var b = await SeedTenantAsync("Def E2");
        await SeedCampoAsync(a, "comercial", TerceroFieldType.Select, "Clasico");
        await SeedCampoAsync(a, "mod_comercial", TerceroFieldType.Select, "Modular");

        await using var ctxA = _fixture.CreateContext(a);
        var defA = Defaults(ctxA, new TestTenantContext(a));
        Assert.Equal(new TerceroDefaultValue("comercial", "estado_ciclo", "Clasico"), Assert.Single(await defA.GetAsync(DirectoryEngine.Clasico)));
        Assert.Equal(new TerceroDefaultValue("mod_comercial", "estado_ciclo", "Modular"), Assert.Single(await defA.GetAsync(DirectoryEngine.Modular)));

        await using var ctxB = _fixture.CreateContext(b);
        Assert.Empty(await Defaults(ctxB, new TestTenantContext(b)).GetAsync(DirectoryEngine.Clasico));
    }

    [Fact]
    public async Task Modular_estampa_organizacion_y_persona()
    {
        var tenantId = await SeedTenantAsync("Def F");
        await SeedCampoAsync(tenantId, "mod_comercial", TerceroFieldType.Select, "Prospecto\nCliente");
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.DirectorioCategorias.Add(new DirectorioCategoria { TenantId = tenantId, CategoriaKey = "publico", Title = "Publico" });
        await ctx.SaveChangesAsync();

        var tenant = new TestTenantContext(tenantId);
        var svc = new DirectorioModularFichaService(ctx, ctx, tenant, new SequenceService(ctx, tenant), TimeProvider.System,
            new SinRestriccion(), Defaults(ctx, tenant));
        var (id, error) = await svc.CreateTerceroAsync(new CreateModularTerceroRequest("publico", new()
        {
            ["mod_publica"] = new() { ["nombre_empresa"] = "Modular SAS", ["contacto"] = "Luis" }
        }));
        Assert.Null(error);

        await using var leer = _fixture.CreateContext(tenantId);
        var todos = await leer.Terceros.AsNoTracking().ToListAsync();
        Assert.Equal(2, todos.Count);   // organizacion + persona de contacto
        Assert.Contains(todos, t => t.Id == id);
        Assert.All(todos, t => Assert.Equal("Prospecto", Campo(t.FichasJson, "mod_comercial")));
    }

    // ---- Helpers ----

    private static TerceroDefaultsService Defaults(EcorexDbContext ctx, ITenantContext tenant)
        => new(ctx, new DataLookupService(ctx, new DataContainerService(ctx, tenant)));

    private TerceroService Terceros(EcorexDbContext ctx, Guid tenantId)
    {
        var tenant = new TestTenantContext(tenantId);
        return new TerceroService(ctx, _fixture.CreateFactory(tenantId), tenant, new DirectoryVariantService(ctx, tenant),
            new DataLookupService(ctx, new DataContainerService(ctx, tenant)), Defaults(ctx, tenant));
    }

    private async Task<string?> CrearYLeerAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var res = await Terceros(ctx, tenantId).CreateAsync(new SaveTerceroRequest(nombre));
        return await EstadoAsync(tenantId, res.Value!.Id);
    }

    private async Task<string?> EstadoAsync(Guid tenantId, Guid terceroId)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        return Campo((await ctx.Terceros.AsNoTracking().SingleAsync(t => t.Id == terceroId)).FichasJson, "comercial");
    }

    private async Task<Guid> IdAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        return await ctx.Terceros.Where(t => t.Nombre == nombre).Select(t => t.Id).SingleAsync();
    }

    private static string? Campo(string? json, string ficha)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty(ficha, out var f) && f.TryGetProperty("estado_ciclo", out var v) ? v.GetString() : null;
    }

    private static TerceroImportXlsx.TerceroImportRow Fila(string nombre)
        => new(RowNumber: 2, Nombre: nombre, Tipo: TerceroTipo.Empresa, Perfiles: TerceroPerfil.Ninguno,
            Estado: TerceroEstado.Activo, IdTipo: TerceroIdTipo.Ninguno, NumeroId: null, Ciudad: null, Sector: null,
            Cargo: null, Email: null, Telefono: null, Vendedor: null, VendedorAsesorId: null, Error: null,
            TipoDado: false, PerfilesDado: false, EstadoDado: false, IdTipoDado: false);

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = name });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> SeedCampoAsync(Guid tenantId, string ficha, TerceroFieldType tipo, string opciones)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.TerceroFieldDefinitions.Add(new TerceroFieldDefinition
        {
            Id = id,
            TenantId = tenantId,
            FichaKey = ficha,
            FieldKey = "estado_ciclo",
            Label = "Estado del ciclo de vida",
            FieldType = tipo,
            Options = opciones,
            DefaultOnCreate = TerceroFieldDefaults.First
        });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task CambiarDefaultAsync(Guid tenantId, Guid campoId, string valor)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        (await ctx.TerceroFieldDefinitions.SingleAsync(f => f.Id == campoId)).DefaultOnCreate = valor;
        await ctx.SaveChangesAsync();
    }

    private async Task<(Guid Tabla, Guid Columna, Dictionary<string, Guid> Filas)> SeedTablaAsync(Guid tenantId, params string[] valores)
    {
        Guid modelo = Guid.CreateVersion7(), tabla = Guid.CreateVersion7(), col = Guid.CreateVersion7();
        var filas = new Dictionary<string, Guid>();
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.DataModels.Add(new DataModel { Id = modelo, TenantId = tenantId, Name = "Catalogos" });
        ctx.DataContainers.Add(new DataContainer { Id = tabla, TenantId = tenantId, ModelId = modelo, Name = "Estados" });
        ctx.DataContainerColumns.Add(new DataContainerColumn
        {
            Id = col,
            TenantId = tenantId,
            ContainerId = tabla,
            Name = "Estado",
            Type = DataContainerColumnType.Text
        });
        foreach (var v in valores)
        {
            var fila = filas[v] = Guid.CreateVersion7();
            ctx.DataContainerRows.Add(new DataContainerRow { Id = fila, TenantId = tenantId, ContainerId = tabla });
            ctx.DataContainerCells.Add(new DataContainerCell { Id = Guid.CreateVersion7(), TenantId = tenantId, RowId = fila, ColumnId = col, Value = v });
        }
        await ctx.SaveChangesAsync();
        return (tabla, col, filas);
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }

    private sealed class SinRestriccion : IDirectorioModularAccessService
    {
        public Task<ModularAreaAccess> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new ModularAreaAccess(true, new HashSet<string>()));
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class TerceroDefaultOnCreateTests_Postgres
    : TerceroDefaultOnCreateTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public TerceroDefaultOnCreateTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class TerceroDefaultOnCreateTests_SqlServer
    : TerceroDefaultOnCreateTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public TerceroDefaultOnCreateTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
