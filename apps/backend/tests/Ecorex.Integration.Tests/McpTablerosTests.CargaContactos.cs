using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.Directorio.CargaMasiva;
using Ecorex.Application.Mcp;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Carga masiva de contactos por la IA (ADR-0247): preparar, subir (simula), confirmar, guardar en segundo plano, reporte y
/// deshacer, con el servicio real. Cubre solo llenar vacios / reemplazar, dudas, repetidos, empresa nueva en el mismo archivo,
/// campos de la ficha, motor Modular, permisos, vencimiento del enlace y aislamiento entre empresas.
/// </summary>
public sealed class McpTablerosCargaContactosTests_Postgres : IClassFixture<PostgresTenantIsolationFixture>
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private readonly TenantIsolationDbFixture _fixture;

    public McpTablerosCargaContactosTests_Postgres(PostgresTenantIsolationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Recorrido_SimulaGuardaYDeshace_SoloLlenandoVacios()
    {
        var e = await EntornoAsync("Carga A");
        var ana = new Tercero { TenantId = e.Tenant, Nombre = "Ana Perez", Tipo = TerceroTipo.Persona, Telefono = "3001112233", Ciudad = "Cali" };
        var gemela1 = new Tercero { TenantId = e.Tenant, Nombre = "Luis Mora", Tipo = TerceroTipo.Persona, Email = "luis@x.test" };
        var gemela2 = new Tercero { TenantId = e.Tenant, Nombre = "Luis Mora", Tipo = TerceroTipo.Persona, Email = "luis@x.test" };
        await SembrarAsync(e, ana, gemela1, gemela2,
            new TerceroFieldDefinition { TenantId = e.Tenant, FichaKey = "comercial", FieldKey = "segmento", Label = "Segmento", FieldType = TerceroFieldType.Select, Options = "Oro\nPlata" });

        var nombres = e.Herramientas.GetSpecs().Select(s => s.Name).ToHashSet();
        Assert.Superset(new HashSet<string> { "preparar_carga_contactos", "estado_carga_contactos", "confirmar_carga_contactos", "deshacer_carga_contactos" }, nombres);
        Assert.Contains("estado_carga_contactos", e.Herramientas.ReadOnlyTools);
        Assert.Contains("deshacer_carga_contactos", e.Herramientas.DestructiveTools);

        var (id, token) = await PrepararAsync(e, new { });
        var csv = """
            nombre;tipo;telefono;email;ciudad;empresa;segmento;columna rara
            Ana Perez;persona;+57 300 111 2233;ana@x.test;Bogota;Nueva SAS;oro;x
            Nueva SAS;empresa;6015551234;info@nueva.test;Bogota;;Plata;
            Beto Ruiz;persona;3009998877;;Medellin;Nueva SAS;;
            Beto Ruiz;persona;3009998877;;Medellin;;;
            Luis Mora;persona;;luis@x.test;;;;
            Carla Diaz;persona;12;;;;;
            Dora Gil;persona;3005554433;;;;Bronce;
            Elsa Rey;persona;3007776655;;;;;
            """;
        var vista = await SubirAsync(e, token, csv);
        Assert.Equal(ContactBulkEstado.Revisada, vista.Estado);
        Assert.Equal(8, vista.Total);
        Assert.Equal(new Dictionary<string, int> { ["Crear"] = 3, ["Actualizar"] = 1, ["Repetida"] = 1, ["Revisar"] = 1, ["Error"] = 2 }, vista.Resumen.Filas);
        Assert.Equal(1, vista.Resumen.Conservados); // la ciudad de Ana no se toca
        Assert.Equal("columna rara", Assert.Single(vista.Resumen.Ignoradas).Columna);

        // Simular no guarda nada.
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.Equal(3, await ctx.Terceros.CountAsync()); }
        var estado = Root(await Call(e, "estado_carga_contactos", new { carga_id = id, ver = "actualizar" }));
        Assert.Equal("revisada", estado.GetProperty("carga").GetProperty("estado").GetString());
        Assert.Equal("ana@x.test", estado.GetProperty("filas").GetProperty("lista")[0].GetProperty("cambios").GetProperty("email").GetProperty("despues").GetString());
        Assert.EndsWith("/errores.csv", estado.GetProperty("reporte_url").GetString());

        // El reporte trae las cuatro filas que no entran.
        var reporte = Encoding.UTF8.GetString((await e.Servicio.ReporteAsync(id))!);
        Assert.Equal(5, reporte.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Contains("Bronce", reporte);

        var huella = estado.GetProperty("carga").GetProperty("huella").GetString();
        Assert.True((await Call(e, "confirmar_carga_contactos", new { carga_id = id, huella })).IsError);
        Assert.True((await Call(e, "confirmar_carga_contactos", new { carga_id = id, confirmar = true })).IsError);
        var ok = await Call(e, "confirmar_carga_contactos", new { carga_id = id, huella, confirmar = true });
        Assert.False(ok.IsError, ok.Json);
        Assert.True((await Call(e, "confirmar_carga_contactos", new { carga_id = id, huella, confirmar = true })).IsError);
        Assert.Contains((e.Tenant, id, e.Usuario), await e.Servicio.PendientesAsync());
        await e.Servicio.ProcesarAsync(id);

        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var t = await ctx.Terceros.AsNoTracking().ToListAsync();
            Assert.Equal(6, t.Count);
            var nueva = t.Single(x => x.Nombre == "Nueva SAS");
            Assert.Equal(TerceroTipo.Empresa, nueva.Tipo);
            Assert.Equal("Plata", JsonNode.Parse(nueva.FichasJson!)!["comercial"]!["segmento"]!.GetValue<string>());
            Assert.Equal(nueva.Id, t.Single(x => x.Nombre == "Beto Ruiz").EmpresaId);
            var a = t.Single(x => x.Id == ana.Id);
            Assert.Equal(("Cali", "ana@x.test", "3001112233", (Guid?)nueva.Id), (a.Ciudad, a.Email, a.Telefono, a.EmpresaId));
            Assert.Equal("Oro", JsonNode.Parse(a.FichasJson!)!["comercial"]!["segmento"]!.GetValue<string>());
        }
        vista = (await e.Servicio.VerAsync(id))!;
        Assert.Equal(ContactBulkEstado.Terminada, vista.Estado);
        Assert.Equal(3, vista.Resumen.Guardado!["Crear"]);
        Assert.Equal(1, vista.Resumen.Guardado["Actualizar"]);

        // Alguien corrige a Beto despues: al deshacer se conservan el y su empresa; lo demas vuelve a como estaba.
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            (await ctx.Terceros.SingleAsync(x => x.Nombre == "Beto Ruiz")).Cargo = "Gerente";
            await ctx.SaveChangesAsync();
        }
        Assert.True((await Call(e, "deshacer_carga_contactos", new { carga_id = id })).IsError);
        Assert.False((await Call(e, "deshacer_carga_contactos", new { carga_id = id, confirmar = true })).IsError);
        await e.Servicio.ProcesarAsync(id);
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var t = await ctx.Terceros.AsNoTracking().ToListAsync();
            Assert.Equal(TerceroEstado.Inactivo, t.Single(x => x.Nombre == "Elsa Rey").Estado);
            Assert.NotEqual(TerceroEstado.Inactivo, t.Single(x => x.Nombre == "Nueva SAS").Estado);
            Assert.NotEqual(TerceroEstado.Inactivo, t.Single(x => x.Nombre == "Beto Ruiz").Estado);
            var a = t.Single(x => x.Id == ana.Id);
            Assert.Equal((null, null), (a.Email, a.EmpresaId));
        }
        vista = (await e.Servicio.VerAsync(id))!;
        Assert.Equal(ContactBulkEstado.Deshecha, vista.Estado);
        Assert.Equal((1, 1, 2), (vista.Resumen.Deshecho!["creados_dados_de_baja"], vista.Resumen.Deshecho["actualizados_devueltos"], vista.Resumen.Deshecho["se_conservan"]));

        // Cargar otra vez el mismo archivo reactiva lo deshecho en lugar de duplicarlo.
        var (id2, token2) = await PrepararAsync(e, new { });
        vista = await SubirAsync(e, token2, csv);
        Assert.False(vista.Resumen.Filas.ContainsKey("Crear"));
        Assert.Null(await e.Servicio.ConfirmarAsync(id2, vista.Huella!));
        await e.Servicio.ProcesarAsync(id2);
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            Assert.Equal(6, await ctx.Terceros.CountAsync());
            Assert.Equal(TerceroEstado.Activo, (await ctx.Terceros.SingleAsync(x => x.Nombre == "Elsa Rey")).Estado);
        }
    }

    [Fact]
    public async Task Reemplazar_PisaLoQueTrae_YUnaCeldaVaciaNuncaBorra()
    {
        var e = await EntornoAsync("Carga B");
        var emp = new Tercero { TenantId = e.Tenant, Nombre = "Acme", Tipo = TerceroTipo.Empresa, IdValor = "900123456", Telefono = "6011111111", Ciudad = "Cali" };
        await SembrarAsync(e, emp);
        var (id, token) = await PrepararAsync(e, new { modo = "reemplazar", crear = false });
        var vista = await SubirAsync(e, token, """[{"nit":"900.123.456-7","telefono":"6022222222","ciudad":""},{"nombre":"Otra","tipo":"empresa"}]""");
        Assert.Equal((1, 1), (vista.Resumen.Filas["Actualizar"], vista.Resumen.Filas["Omitida"]));
        Assert.Null(await e.Servicio.ConfirmarAsync(id, vista.Huella!));
        await e.Servicio.ProcesarAsync(id);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var t = await ctx.Terceros.AsNoTracking().SingleAsync();
        Assert.Equal(("Acme", "6022222222", "Cali", "900123456"), (t.Nombre, t.Telefono, t.Ciudad, t.IdValor));
    }

    [Fact]
    public async Task Modular_ElNuevoQuedaConCodigoCategoriaYFichaAlDia()
    {
        var e = await EntornoAsync("Carga C", modular: true);
        var (id, token) = await PrepararAsync(e, new { valores_fijos = new { tipo = "empresa", ciudad = "Cali" } });
        var vista = await SubirAsync(e, token, "nombre,nit,correo\nUno SAS,900111222,uno@x.test\nDos SAS,900111333,dos@x.test\n");
        Assert.Null(await e.Servicio.ConfirmarAsync(id, vista.Huella!));
        await e.Servicio.ProcesarAsync(id);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var t = await ctx.Terceros.AsNoTracking().Include(x => x.Categorias).OrderBy(x => x.IdValor).ToListAsync();
        Assert.Equal(2, t.Count);
        Assert.All(t, x =>
        {
            Assert.Equal((DirectoryEngine.Modular, "Cali"), (x.DirectoryEngine, x.Ciudad));
            Assert.Equal("publico", Assert.Single(x.Categorias).CategoriaKey);
        });
        var publica = t.Select(x => JsonNode.Parse(x.FichasJson!)![DirectorioModularDefaults.SeccionKey("publica")]!).ToList();
        Assert.Equal(["TER-000001", "TER-000002"], publica.Select(p => p["codigo"]!.GetValue<string>()));
        Assert.Equal(("Uno SAS", "uno@x.test", "2026-12-16"),
            (publica[0]["nombre_empresa"]!.GetValue<string>(), publica[0]["correo"]!.GetValue<string>(), publica[0]["fecha_creacion"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Volumen_VariasTandas_NoDuplicaSiSeCortaYSeRetoma()
    {
        var e = await EntornoAsync("Carga D");
        var (id, token) = await PrepararAsync(e, new { valores_fijos = new { tipo = "persona" } });
        var sb = new StringBuilder("nombre;celular\n");
        for (var i = 0; i < 1250; i++) { sb.Append("Persona Numero").Append(i).Append(';').Append(3100000000 + i).Append('\n'); }
        var vista = await SubirAsync(e, token, sb.ToString());
        Assert.Equal(1250, vista.Resumen.Filas["Crear"]);
        Assert.Null(await e.Servicio.ConfirmarAsync(id, vista.Huella!));

        // Se "apaga" el servidor a mitad: lo que falta queda pendiente y otra vuelta lo termina.
        using (var corte = new CancellationTokenSource())
        {
            var tarea = e.Servicio.ProcesarAsync(id, corte.Token);
            await using var mirar = _fixture.CreateContext(e.Tenant);
            for (var i = 0; i < 400 && !tarea.IsCompleted && await mirar.Terceros.CountAsync() == 0; i++) { await Task.Delay(10); }
            await corte.CancelAsync();
            try { await tarea; } catch (OperationCanceledException) { }
        }
        e = e with { Servicio = Servicio(e.Tenant, e.Usuario, e.Reloj, false) };
        await e.Servicio.ProcesarAsync(id);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(1250, await ctx.Terceros.CountAsync());
        Assert.Equal(1250, await ctx.Terceros.Select(t => t.Telefono).Distinct().CountAsync());
        Assert.Equal(ContactBulkEstado.Terminada, (await e.Servicio.VerAsync(id))!.Estado);
    }

    [Fact]
    public async Task Enlace_VenceNoCruzaDeEmpresa_YPideLosPermisos()
    {
        var a = await EntornoAsync("Carga E1");
        var b = await EntornoAsync("Carga E2");
        var (id, token) = await PrepararAsync(a, new { minutos = 30 });

        // Otra empresa no ve la carga ni usa su enlace.
        Assert.Null(await b.Servicio.VerAsync(id));
        Assert.True((await Call(b, "estado_carga_contactos", new { carga_id = id })).IsError);
        var ticket = a.Servicio.LeerEnlace(token, true).Ticket!;
        Assert.NotNull((await b.Servicio.SubirAsync(ticket, Texto("nombre;tipo\nX;empresa\n"), "x.csv")).Error);
        Assert.Empty((await b.Servicio.UltimasAsync(10)));

        // Un archivo que no sirve deja la carga lista para otro.
        Assert.Contains("identifique", (await a.Servicio.SubirAsync(ticket, Texto("color;talla\nrojo;M\n"), "x.csv")).Error);
        Assert.Equal(ContactBulkEstado.EsperandoArchivo, (await a.Servicio.VerAsync(id))!.Estado);

        // A los 31 minutos ya no sube, pero todavia se puede leer el resultado.
        a.Reloj.Now = Inicio.AddMinutes(31);
        Assert.Contains("vencio", a.Servicio.LeerEnlace(token, true).Motivo);
        Assert.NotNull(a.Servicio.LeerEnlace(token, false).Ticket);
        Assert.Null(a.Servicio.LeerEnlace(token + "x", false).Ticket);

        // Sin permisos del Directorio no se prepara ni se consulta.
        var negado = a with { Herramientas = Herramientas(_fixture.CreateContext(a.Tenant), a.Servicio, new SinPermisos()) };
        Assert.True((await Call(negado, "preparar_carga_contactos", new { })).IsError);
        Assert.True((await Call(negado, "estado_carga_contactos", new { })).IsError);

        // Lo que no se entiende al preparar se dice de una vez.
        Assert.True((await Call(a, "preparar_carga_contactos", new { columnas = new { Cel = "telefonoo" } })).IsError);
        Assert.True((await Call(a, "preparar_carga_contactos", new { valores_fijos = new { telefono = "3001112233" } })).IsError);

        // La limpieza vence lo que nunca se confirmo.
        a.Reloj.Now = DateTimeOffset.UtcNow.AddDays(8);
        await a.Servicio.LimpiarAsync();
        Assert.Equal(ContactBulkEstado.Vencida, (await a.Servicio.VerAsync(id))!.Estado);
    }

    [Fact]
    public async Task Confirmar_SoloGuardaElArchivoQueSeReviso()
    {
        var e = await EntornoAsync("Carga F");
        var (id, token) = await PrepararAsync(e, new { });
        var revisada = await SubirAsync(e, token, "nombre;tipo\nAna Perez;persona\n");

        // Con el mismo enlace entra otro archivo (aqui, en el mismo instante) despues de que la persona vio la simulacion.
        var cambiada = await SubirAsync(e, token, "nombre;tipo\nOtra Persona;persona\n");
        Assert.NotEqual(revisada.Huella, cambiada.Huella);
        var r = await Call(e, "confirmar_carga_contactos", new { carga_id = id, huella = revisada.Huella, confirmar = true });
        Assert.True(r.IsError);
        Assert.Contains("otro archivo", r.Json);
        Assert.DoesNotContain(cambiada.Huella!, r.Json); // no se regala la nueva: hay que volver a mirar la simulacion
        Assert.Equal(ContactBulkEstado.Revisada, (await e.Servicio.VerAsync(id))!.Estado);
        Assert.DoesNotContain((await e.Servicio.PendientesAsync()), p => p.CargaId == id);

        Assert.False((await Call(e, "confirmar_carga_contactos", new { carga_id = id, huella = cambiada.Huella, confirmar = true })).IsError);
        Assert.Null((await e.Servicio.VerAsync(id))!.Huella);
        await e.Servicio.ProcesarAsync(id);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal("Otra Persona", (await ctx.Terceros.AsNoTracking().SingleAsync()).Nombre);
    }

    // ---- Armado ----

    private sealed record Entorno(Guid Tenant, Guid Usuario, MutableClock Reloj, ContactBulkImportService Servicio, TableroMcpToolset Herramientas);

    private async Task<Entorno> EntornoAsync(string nombre, bool modular = false)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = nombre, TimeZoneId = "America/Bogota" });
            await ctx.SaveChangesAsync();
        }
        var user = new PlatformUser { Email = $"ana-{Guid.NewGuid():N}@carga.test", DisplayName = "Ana", EmailVerified = true, Status = PlatformUserStatus.Active };
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            ctx.PlatformUsers.Add(user);
            await ctx.SaveChangesAsync();
        }
        var reloj = new MutableClock(Inicio);
        var svc = Servicio(tenantId, user.Id, reloj, modular);
        return new Entorno(tenantId, user.Id, reloj, svc, Herramientas(_fixture.CreateContext(tenantId), svc, null));
    }

    private ContactBulkImportService Servicio(Guid tenantId, Guid userId, TimeProvider reloj, bool modular)
    {
        var ctx = _fixture.CreateContext(tenantId);
        var tenant = new TestTenantContext(tenantId, userId);
        var lookups = new DataLookupService(ctx, null!);
        return new ContactBulkImportService(ctx, ctx, tenant, new ContactBulkEvaluador(ctx, ctx, new TerceroFieldService(ctx, tenant), lookups),
            new VarianteFija(modular), new TerceroDefaultsService(ctx, lookups), new SequenceService(ctx, tenant), new TestProtector(), reloj,
            new TestLinks(), new AuditWriter(ctx));
    }

    private static TableroMcpToolset Herramientas(EcorexDbContext ctx, IContactBulkImportService svc, IRolService? roles)
        => new(ctx, null!, null!, null!, roles: roles, audit: new AuditWriter(ctx), carga: svc);

    private async Task SembrarAsync(Entorno e, params object[] filas)
    {
        await using var ctx = _fixture.CreateContext(e.Tenant);
        ctx.AddRange(filas);
        await ctx.SaveChangesAsync();
    }

    private static async Task<(Guid Id, string Token)> PrepararAsync(Entorno e, object args)
    {
        var r = await Call(e, "preparar_carga_contactos", args);
        Assert.False(r.IsError, r.Json);
        var root = Root(r);
        var url = root.GetProperty("enlace").GetString()!;
        Assert.StartsWith("https://test.local/subir-contactos/", url);
        Assert.StartsWith("https://test.local/api/contactos/carga/", root.GetProperty("api_url").GetString());
        return (Guid.Parse(root.GetProperty("carga_id").GetString()!), url[(url.LastIndexOf('/') + 1)..]);
    }

    private static async Task<ContactBulkVista> SubirAsync(Entorno e, string token, string contenido)
    {
        var (ticket, motivo) = e.Servicio.LeerEnlace(token, true);
        Assert.True(ticket is not null, motivo);
        var (vista, error) = await e.Servicio.SubirAsync(ticket!, Texto(contenido), "contactos.csv");
        Assert.True(vista is not null, error);
        return vista!;
    }

    private static MemoryStream Texto(string s) => new(Encoding.UTF8.GetBytes(s));

    private static Task<McpToolResult> Call(Entorno e, string tool, object args)
        => e.Herramientas.ExecuteAsync(tool, JsonSerializer.Serialize(args), new McpActor(e.Tenant, Guid.NewGuid(), e.Usuario, "test", false, Guid.NewGuid()));

    private static JsonElement Root(McpToolResult r) => JsonDocument.Parse(r.Json).RootElement;

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }

    private sealed class VarianteFija(bool modular) : IDirectoryVariantService
    {
        public Task<DirectoryVariant> GetAsync(CancellationToken ct = default) => Task.FromResult(modular ? DirectoryVariant.Modular : default);
        public Task SetAsync(DirectoryVariant variant, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> CanUseModularAsync(CancellationToken ct = default) => Task.FromResult(modular);
    }

    private sealed class TestLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => "https://test.local" + pathOrUrl;
    }

    private sealed class TestProtector : IContactBulkTicketProtector
    {
        public string Protect(ContactBulkTicket ticket) => Convert.ToHexString(JsonSerializer.SerializeToUtf8Bytes(ticket));

        public ContactBulkTicket? Unprotect(string token)
        {
            try { return JsonSerializer.Deserialize<ContactBulkTicket>(Convert.FromHexString(token)); }
            catch (Exception) { return null; }
        }
    }

    private sealed class SinPermisos : IRolService
    {
        public Task<EffectivePermissions> ResolveEffectivePermissionsAsync(Guid platformUserId, CancellationToken ct = default)
            => Task.FromResult(EffectivePermissions.FromPermissions(Guid.NewGuid(), Array.Empty<ModulePermissionDto>()));
        public Task<IReadOnlyList<RolDto>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolDetailDto?> GetAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<RolDto>> SaveAsync(Guid? id, string name, string? description, bool isActive, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> DeleteAsync(Guid id, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> SavePermisosAsync(Guid rolId, IReadOnlyList<ModulePermissionDto> permisos, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ModuloInfo>> GetModuleCatalogAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RolResult<bool>> AssignRoleToUserAsync(Guid tenantUserId, Guid? rolId, Guid actorUserId, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
