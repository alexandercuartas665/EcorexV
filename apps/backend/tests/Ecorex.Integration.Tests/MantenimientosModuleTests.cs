using Ecorex.Application.Common;
using Ecorex.Application.Mantenimientos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0222 (modulo de Mantenimientos, ola 1) en matriz dual PostgreSQL / SQL Server:
/// - Estructura: secciones propias y bloques de la biblioteca compartidos entre tipos; un campo nuevo en la biblioteca
///   aparece en todos los tipos; desvincular crea una copia propia y remapea los datos de los equipos de ESE tipo.
/// - Equipos: codigo consecutivo, cliente del Directorio, obligatorios, normalizacion de valores, calculados, tablas,
///   columnas dinamicas de la grilla, concurrencia optimista, duplicar, intervenciones y borrado logico.
/// - Aislamiento: otro tenant no ve tipos, equipos ni clientes ajenos.
/// </summary>
public abstract class MantenimientosModuleTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 5, 15, 0, 0, TimeSpan.Zero);

    private readonly TenantIsolationDbFixture _fixture;

    protected MantenimientosModuleTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Estructura_BibliotecaCompartidaYDesvincular()
    {
        var t = await SeedTenantAsync("Mtto Estructura");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);

        var motor = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Motores", "motor", "blue", 90,
            [new MttoMarcaDto("WEG", ["W22", "W22", " W21 "])]))).Id!.Value;
        var bomba = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Bombas", "bomba", "green", null, null))).Id!.Value;
        Assert.False((await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Motores", "motor", "blue", null, null))).Ok);

        var placa = (await cfg.CrearBloqueBibliotecaAsync("Placa", MttoBloqueKind.Campos, null)).Id!.Value;
        var potencia = (await cfg.GuardarCampoAsync(Campo(placa, "Potencia (kW)", "Number", grid: true))).Id!.Value;
        Assert.True((await cfg.AsociarBloqueAsync(motor, placa)).Ok);
        Assert.True((await cfg.AsociarBloqueAsync(bomba, placa)).Ok);
        Assert.False((await cfg.AsociarBloqueAsync(bomba, placa)).Ok); // ya asociado

        // Un campo nuevo en la biblioteca aparece en los dos tipos.
        Assert.True((await cfg.GuardarCampoAsync(Campo(placa, "Voltaje", "Number"))).Ok);
        var tipos = await cfg.ListTiposAsync();
        Assert.All(tipos, tp => Assert.Equal(2, tp.Secciones.Single(s => s.Bloque.Id == placa).Bloque.Campos.Count));
        Assert.Equal(new[] { "W22", "W21" }, tipos.Single(x => x.Id == motor).Marcas.Single().Modelos);
        var biblioteca = await cfg.ListBibliotecaAsync();
        Assert.Equal(new[] { "Bombas", "Motores" }, biblioteca.Single().UsadoEn);
        Assert.Equal("potencia_kw", biblioteca.Single().Campos[0].FieldKey);
        Assert.False((await cfg.EliminarBloqueAsync(placa)).Ok); // en uso

        // Equipos de ambos tipos con potencia.
        var eMotor = (await svc.CrearEquipoAsync(Equipo("Motor 1", motor, new() { [potencia] = "7,5" }))).Id!.Value;
        var eBomba = (await svc.CrearEquipoAsync(Equipo("Bomba 1", bomba, new() { [potencia] = "3" }))).Id!.Value;

        // Desvincular en Motores: copia propia + el dato del motor pasa a la copia; la bomba sigue en la biblioteca.
        var seccionMotor = (await cfg.ListTiposAsync()).Single(x => x.Id == motor).Secciones.Single(s => s.Bloque.Id == placa).SeccionId;
        var copia = (await cfg.DesvincularAsync(seccionMotor)).Id!.Value;
        var fMotor = (await svc.GetEquipoAsync(eMotor))!;
        var sMotor = fMotor.Secciones.Single(s => s.Nombre == "Placa");
        Assert.Equal(copia, sMotor.BloqueId);
        Assert.Equal(MttoBloqueAmbito.Propio, sMotor.Ambito);
        Assert.Equal("7.5", sMotor.Valores[sMotor.Campos.Single(c => c.FieldKey == "potencia_kw").Id]);
        var fBomba = (await svc.GetEquipoAsync(eBomba))!;
        Assert.Equal("3", fBomba.Secciones.Single(s => s.BloqueId == placa).Valores[potencia]);
        Assert.Equal(new[] { "Bombas" }, (await cfg.ListBibliotecaAsync()).Single().UsadoEn);

        // Formula: valida la sintaxis y rechaza ciclos.
        Assert.False((await cfg.GuardarCampoAsync(Campo(copia, "Malo", "Calculated", formula: "{a} +"))).Ok);
        var hp = await cfg.GuardarCampoAsync(Campo(copia, "Potencia HP", "Calculated", formula: "ROUND({potencia_kw} * 1.341, 2)"));
        Assert.True(hp.Ok, hp.Error);
        var fCalc = (await svc.GetEquipoAsync(eMotor))!.Secciones.Single(s => s.BloqueId == copia);
        Assert.Equal("10.06", fCalc.Valores[hp.Id!.Value]);

        // No se elimina un tipo con equipos; si no tiene, su seccion propia se va con el.
        Assert.False((await cfg.EliminarTipoAsync(motor)).Ok);
        var vacio = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Vacio", "servidor", "slate", null, null))).Id!.Value;
        var propia = (await cfg.AgregarSeccionAsync(vacio, "Datos", MttoBloqueKind.Campos)).Id!.Value;
        Assert.True((await cfg.EliminarTipoAsync(vacio)).Ok);
        Assert.False(await ctx.MttoBloques.AnyAsync(b => b.Id == propia));
        Assert.True(await ctx.MttoBloques.IgnoreQueryFilters().AnyAsync(b => b.Id == propia && b.IsDeleted));
    }

    [Fact]
    public async Task Equipos_AltaValidacionesTablasGrillaYHistorial()
    {
        var t = await SeedTenantAsync("Mtto Equipos");
        var cliente = await SeedTerceroAsync(t, "Agrometalicas S.A.S.", "900123456");
        var tecnico = await SeedUserAsync(t, "tecnico");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);

        var tipo = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Compresores", "compresor", "amber", 60, null))).Id!.Value;
        var datos = (await cfg.AgregarSeccionAsync(tipo, "Datos", MttoBloqueKind.Campos)).Id!.Value;
        var presion = (await cfg.GuardarCampoAsync(Campo(datos, "Presion", "Number", required: true, grid: true))).Id!.Value;
        var aceite = (await cfg.GuardarCampoAsync(Campo(datos, "Aceite", "Select", options: ["Mineral", "Sintetico"]))).Id!.Value;
        var revision = (await cfg.GuardarCampoAsync(Campo(datos, "Ultima revision", "Date"))).Id!.Value;
        var tabla = (await cfg.AgregarSeccionAsync(tipo, "Componentes", MttoBloqueKind.Tabla)).Id!.Value;
        await cfg.GuardarCampoAsync(Campo(tabla, "Componente", "Text"));
        await cfg.GuardarCampoAsync(Campo(tabla, "Cantidad", "Number"));
        var grilla = await cfg.GetBloqueGrillaAsync();
        var contrato = (await cfg.GuardarCampoAsync(Campo(grilla.Id, "Contrato", "Select", options: ["Integral", "Preventivo"]))).Id!.Value;

        // Validaciones: obligatorio, lista y cliente de otro tenant.
        Assert.False((await svc.CrearEquipoAsync(Equipo("Sin presion", tipo, new()))).Ok);
        Assert.False((await svc.CrearEquipoAsync(Equipo("Aceite malo", tipo, new() { [presion] = "8", [aceite] = "Agua" }))).Ok);
        var otro = await SeedTenantAsync("Mtto Equipos Otro");
        var clienteAjeno = await SeedTerceroAsync(otro, "Ajeno", "1");
        Assert.False((await svc.CrearEquipoAsync(Equipo("Ajeno", tipo, new() { [presion] = "8" }, clienteAjeno))).Ok);

        var filas = new Dictionary<Guid, IReadOnlyList<IReadOnlyDictionary<string, string?>>>
        {
            [tabla] = [new Dictionary<string, string?> { ["componente"] = "Filtro de aire", ["cantidad"] = "2" }, new Dictionary<string, string?>()]
        };
        var creado = await svc.CrearEquipoAsync(new CrearEquipoRequest(
            Datos("Compresor GA30", tipo, cliente, tecnico.TenantUserId, new DateOnly(2025, 3, 10)),
            new Dictionary<Guid, string?> { [presion] = "8,5", [aceite] = "sintetico", [revision] = "2026-11-30", [contrato] = "Integral" },
            filas));
        Assert.True(creado.Ok, creado.Error);
        Assert.Equal("EQ-0001", creado.Codigo);
        var segundo = await svc.CrearEquipoAsync(Equipo("Compresor 2", tipo, new() { [presion] = "7" }));
        Assert.Equal("EQ-0002", segundo.Codigo);

        var ficha = (await svc.GetEquipoAsync(creado.Id!.Value))!;
        Assert.Equal("Agrometalicas S.A.S.", ficha.Equipo.Cliente);
        Assert.False(ficha.Equipo.Propio);
        Assert.Equal("tecnico", ficha.Equipo.Responsable);
        var sDatos = ficha.Secciones.Single(s => s.BloqueId == datos);
        Assert.Equal("8.5", sDatos.Valores[presion]);
        Assert.Equal("Sintetico", sDatos.Valores[aceite]);
        var sTabla = ficha.Secciones.Single(s => s.BloqueId == tabla);
        Assert.Single(sTabla.Filas); // la fila vacia no se guarda
        Assert.Equal("2", sTabla.Filas[0].Celdas["cantidad"]);
        Assert.Equal("Integral", ficha.Secciones.Single(s => s.Ambito == MttoBloqueAmbito.Grilla).Valores[contrato]);
        Assert.Single(ficha.Intervenciones); // la instalacion queda en el historial
        Assert.Equal(MttoIntervencionTipo.Instalacion, ficha.Intervenciones[0].Tipo);

        // Grilla: columnas dinamicas = campo marcado + campo de la grilla; el equipo propio muestra la empresa.
        var cols = await svc.GridCamposAsync();
        Assert.Equal(new[] { contrato, presion }, cols.Select(c => c.CampoId).ToArray());
        var rows = await svc.ListEquiposAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal("8.5", rows[0].Valores[presion]);
        Assert.False(rows[0].Valores.ContainsKey(aceite));
        Assert.True(rows[1].Propio);
        Assert.Equal("Mtto Equipos", rows[1].Cliente);

        // Edicion con concurrencia optimista.
        var v1 = ficha.Version;
        var upd = await svc.ActualizarEquipoAsync(new ActualizarEquipoRequest(ficha.Equipo.Id, v1,
            Datos("Compresor GA30 editado", tipo, cliente, null, null), new Dictionary<Guid, string?> { [presion] = "9", [aceite] = "" }));
        Assert.True(upd.Ok, upd.Error);
        var stale = await svc.ActualizarEquipoAsync(new ActualizarEquipoRequest(ficha.Equipo.Id, v1,
            Datos("Otro nombre", tipo, cliente, null, null), null));
        Assert.False(stale.Ok);
        var ficha2 = (await svc.GetEquipoAsync(ficha.Equipo.Id))!;
        Assert.Equal("Compresor GA30 editado", ficha2.Equipo.Nombre);
        Assert.Null(ficha2.Secciones.Single(s => s.BloqueId == datos).Valores[aceite]);
        Assert.True(ficha2.Version > v1);

        // Filas: reemplazo completo.
        Assert.True((await svc.GuardarFilasAsync(ficha.Equipo.Id, tabla,
            [new Dictionary<string, string?> { ["componente"] = "Separador" }, new Dictionary<string, string?> { ["componente"] = "Valvula", ["cantidad"] = "1" }])).Ok);
        Assert.False((await svc.GuardarFilasAsync(ficha.Equipo.Id, tabla, [new Dictionary<string, string?> { ["cantidad"] = "x" }])).Ok);
        Assert.Equal(2, (await svc.GetEquipoAsync(ficha.Equipo.Id))!.Secciones.Single(s => s.BloqueId == tabla).Filas.Count);

        // Intervencion correctiva que deja el equipo en mantenimiento.
        var falla = await svc.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(ficha.Equipo.Id, new DateOnly(2026, 12, 4),
            MttoIntervencionTipo.Correctivo, "Cambio de valvula", "Fuga", tecnico.TenantUserId, 350000m, 2.5m, "T00812", MttoEquipoEstado.EnMantenimiento));
        Assert.True(falla.Ok, falla.Error);
        Assert.False((await svc.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(ficha.Equipo.Id, new DateOnly(2027, 1, 1),
            MttoIntervencionTipo.Preventivo, "Futuro", null, null, null, null, null, null))).Ok);
        var row = (await svc.ListEquiposAsync()).Single(r => r.Id == ficha.Equipo.Id);
        Assert.Equal(MttoEquipoEstado.EnMantenimiento, row.Estado);
        Assert.Equal(2, row.Intervenciones);
        Assert.Equal(350000m, row.CostoTotal);
        Assert.Equal(new DateOnly(2026, 12, 4), row.UltimaIntervencion);

        // Duplicar (sin serial) y borrado logico (el codigo no se reutiliza).
        var dup = await svc.DuplicarAsync(ficha.Equipo.Id);
        Assert.Equal("EQ-0003", dup.Codigo);
        Assert.Equal(2, (await svc.GetEquipoAsync(dup.Id!.Value))!.Secciones.Single(s => s.BloqueId == tabla).Filas.Count);
        Assert.True((await svc.EliminarEquipoAsync(dup.Id!.Value)).Ok);
        Assert.Equal(2, (await svc.ListEquiposAsync()).Count);
        Assert.Equal("EQ-0004", (await svc.CrearEquipoAsync(Equipo("Nuevo", tipo, new() { [presion] = "1" }))).Codigo);
        Assert.True((await svc.MarcarColorAsync(ficha.Equipo.Id, "red")).Ok);
        Assert.False((await svc.MarcarColorAsync(ficha.Equipo.Id, "fucsia")).Ok);

        // Clientes: busqueda por nombre o NIT dentro del tenant.
        Assert.Single(await svc.BuscarClientesAsync("9001234"));
        Assert.Empty(await svc.BuscarClientesAsync("Ajeno"));
    }

    [Fact]
    public async Task Aislamiento_OtroTenantNoVeNada()
    {
        var a = await SeedTenantAsync("Mtto TA");
        var b = await SeedTenantAsync("Mtto TB");
        Guid equipoA;
        await using (var ctxA = _fixture.CreateContext(a))
        {
            var cfg = Cfg(ctxA, a);
            Assert.True((await cfg.CrearPlantillaInicialAsync()).Ok);
            Assert.False((await cfg.CrearPlantillaInicialAsync()).Ok); // idempotente
            var tipos = await cfg.ListTiposAsync();
            Assert.Equal(4, tipos.Count);
            Assert.Contains(tipos, x => x.Secciones.Any(s => s.Bloque.Ambito == MttoBloqueAmbito.Biblioteca));
            var aire = tipos.Single(x => x.Ilustracion == "aire");
            var capacidad = aire.Secciones.SelectMany(s => s.Bloque.Campos).Single(c => c.FieldKey == "capacidad");
            equipoA = (await Svc(ctxA, a).CrearEquipoAsync(Equipo("Aire sala", aire.Id, new() { [capacidad.Id] = "24000" }))).Id!.Value;
        }

        await using var ctxB = _fixture.CreateContext(b);
        Assert.Empty(await Cfg(ctxB, b).ListTiposAsync());
        Assert.Empty(await Cfg(ctxB, b).ListBibliotecaAsync());
        var svcB = Svc(ctxB, b);
        Assert.Empty(await svcB.ListEquiposAsync());
        Assert.Null(await svcB.GetEquipoAsync(equipoA));
        Assert.False((await svcB.EliminarEquipoAsync(equipoA)).Ok);
        Assert.False((await svcB.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(equipoA, new DateOnly(2026, 12, 1),
            MttoIntervencionTipo.Inspeccion, "x", null, null, null, null, null, null))).Ok);
        Assert.Empty(await ctxB.MttoEquipoValores.ToListAsync());
    }

    // ============================================== Helpers ==============================================

    private static GuardarCampoRequest Campo(Guid bloque, string label, string type, bool required = false, bool grid = false,
        IReadOnlyList<string>? options = null, string? formula = null)
        => new(null, bloque, label, type, options, formula, null, required, true, grid, null);

    private static MttoEquipoDatos Datos(string nombre, Guid tipo, Guid? cliente = null, Guid? responsable = null, DateOnly? instalacion = null)
        => new(nombre, tipo, cliente, "Sede principal", "Planta 1", "Atlas Copco", "GA 30", "SN-1", MttoEquipoEstado.Operativo,
            MttoCriticidad.Alta, responsable, instalacion, null);

    private static CrearEquipoRequest Equipo(string nombre, Guid tipo, Dictionary<Guid, string?> valores, Guid? cliente = null)
        => new(Datos(nombre, tipo, cliente), valores, null);

    private static MantenimientoConfigService Cfg(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), new FixedClock(Ahora));

    private static MantenimientoService Svc(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), new FixedClock(Ahora));

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Guid> SeedTerceroAsync(Guid tenantId, string nombre, string nit)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var t = new Tercero { TenantId = tenantId, Nombre = nombre, IdValor = nit, Perfiles = TerceroPerfil.Cliente };
        ctx.Terceros.Add(t);
        await ctx.SaveChangesAsync();
        return t.Id;
    }

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@mtto.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class MantenimientosModuleTests_Postgres : MantenimientosModuleTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MantenimientosModuleTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MantenimientosModuleTests_SqlServer : MantenimientosModuleTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MantenimientosModuleTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
