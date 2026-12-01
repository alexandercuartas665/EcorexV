using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Marketing;
using Ecorex.Application.Mcp;
using Ecorex.Application.Roles;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// MCP del Estudio de contenido (marketing, ADR-0217) en matriz dual PostgreSQL / SQL Server. Capa delgada sobre
/// IMarketingService, por eso se prueba el cableado del toolset (parseo de args, estado derivado, confirmacion de
/// publicacion hacia afuera, aislamiento por tenant y gateo de permiso), no de nuevo las reglas del servicio.
/// </summary>
public abstract class McpTablerosEstudioTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero); // 10:00 en Bogota

    private readonly TenantIsolationDbFixture _fixture;

    protected McpTablerosEstudioTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Campanas_Piezas_Programar_ViaMcp()
    {
        var t = await SeedTenantAsync("Estudio MCP");
        var user = await SeedUserAsync(t, "ana");
        var evo = await SeedLineAsync(t, WhatsAppProvider.Evolution);
        await using var ctx = _fixture.CreateContext(t);
        var ts = Toolset(ctx, t, user, new MemFiles(), roles: null);
        var actor = Actor(t, user);

        // Campana
        var c = await Call(ts, actor, "estudio_guardar_campana", new { nombre = "Verano", color = "#FF0000" });
        Assert.False(c.IsError, c.Json);
        var campId = GuidProp(c, "campana", "id");
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_campanas", new { }), "total"));

        // Pieza en Listo (texto + campana), sin medios
        var p = await Call(ts, actor, "estudio_guardar_pieza",
            new { titulo = "Promo", texto = "Hola equipo", hashtags = "verano, oferta", campana = campId.ToString(), estado_inicial = "listo" });
        Assert.False(p.IsError, p.Json);
        var pieceId = GuidProp(p, "pieza", "id");
        var version = LongProp(p, "pieza", "version");
        Assert.Equal("Listo", StrProp(p, "pieza", "estado_clave"));
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_tablero", new { }), "total"));

        // Mover manual: Listo -> En desarrollo OK; version vieja rechazada
        Assert.False((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "en_desarrollo", version })).IsError);
        Assert.True((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "listo", version })).IsError);
        var det = await Call(ts, actor, "estudio_pieza", new { pieza = pieceId.ToString() });
        var v2 = LongProp(det, "version");
        Assert.False((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "listo", version = v2 })).IsError);
        // Destino que el sistema controla: rechazado por el parser
        Assert.True((await Call(ts, actor, "estudio_mover_pieza", new { pieza = pieceId.ToString(), destino = "publicado" })).IsError);

        // Programar sin confirmar: guard de accion hacia afuera
        var prog0 = await Call(ts, actor, "estudio_programar", new { pieza = pieceId.ToString(), canal = "whatsapp_estado", linea = evo.ToString() });
        Assert.True(prog0.IsError);
        Assert.Contains("confirmar", prog0.Json);

        // Programar con confirmar: entra a la cola y la pieza pasa a Programado
        var prog = await Call(ts, actor, "estudio_programar",
            new { pieza = pieceId.ToString(), canal = "whatsapp_estado", linea = evo.ToString(), confirmar = true });
        Assert.False(prog.IsError, prog.Json);
        var pubId = GuidProp(prog, "publicacion_id");
        Assert.Equal("Programado", StrProp(prog, "pieza", "estado_clave"));
        Assert.Equal(1, IntProp(await Call(ts, actor, "estudio_publicaciones", new { }), "total"));

        // Cancelar la unica publicacion devuelve la pieza a Listo
        Assert.False((await Call(ts, actor, "estudio_cancelar_publicacion", new { publicacion = pubId.ToString() })).IsError);
        Assert.Equal("Listo", StrProp(await Call(ts, actor, "estudio_pieza", new { pieza = pieceId.ToString() }), "estado_clave"));

        // Subir medio: solo https (sin red); http se rechaza con un error claro
        var up = await Call(ts, actor, "estudio_subir_medio", new { url = "http://example.com/x.png" });
        Assert.True(up.IsError);
        Assert.Contains("https", up.Json);
    }

    [Fact]
    public async Task Aislamiento_ViaMcp_DualTenant()
    {
        var a = await SeedTenantAsync("Estudio A");
        var ua = await SeedUserAsync(a, "ua");
        var b = await SeedTenantAsync("Estudio B");
        var ub = await SeedUserAsync(b, "ub");

        Guid paId;
        await using (var ctxA = _fixture.CreateContext(a))
        {
            var tsA = Toolset(ctxA, a, ua, new MemFiles(), roles: null);
            var pa = await Call(tsA, Actor(a, ua), "estudio_guardar_pieza", new { titulo = "Secreta", texto = "x", estado_inicial = "listo" });
            Assert.False(pa.IsError, pa.Json);
            paId = GuidProp(pa, "pieza", "id");
            Assert.False((await Call(tsA, Actor(a, ua), "estudio_guardar_campana", new { nombre = "CampA" })).IsError);
        }

        await using var ctxB = _fixture.CreateContext(b);
        var tsB = Toolset(ctxB, b, ub, new MemFiles(), roles: null);
        var actorB = Actor(b, ub);
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_tablero", new { }), "total"));
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_campanas", new { }), "total"));
        Assert.Equal(0, IntProp(await Call(tsB, actorB, "estudio_publicaciones", new { }), "total"));
        Assert.True((await Call(tsB, actorB, "estudio_pieza", new { pieza = paId.ToString() })).IsError);
    }

    [Fact]
    public async Task SinPermisoMarketing_Rechaza()
    {
        var t = await SeedTenantAsync("Estudio Perm");
        var user = await SeedUserAsync(t, "p");
        await using var ctx = _fixture.CreateContext(t);
        var ts = Toolset(ctx, t, user, new MemFiles(), roles: new DenyRoles());
        var actor = Actor(t, user);

        var r1 = await Call(ts, actor, "estudio_campanas", new { });
        Assert.True(r1.IsError);
        Assert.Contains("permiso", r1.Json);
        var r2 = await Call(ts, actor, "estudio_guardar_campana", new { nombre = "X" });
        Assert.True(r2.IsError);
        Assert.Contains("permiso", r2.Json);
    }

    // ---- Helpers ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private TableroMcpToolset Toolset(EcorexDbContext ctx, Guid tenantId, Usuario user, IFileStorageService files, IRolService? roles)
    {
        var marketing = new MarketingService(ctx, new TestTenantContext(tenantId, user.PlatformUserId), files, new FixedClock(Ahora));
        return new TableroMcpToolset(ctx, null!, null!, null!, roles: roles, marketing: marketing, audit: new AuditWriter(ctx));
    }

    private static McpActor Actor(Guid tenantId, Usuario user)
        => new(tenantId, user.TenantUserId, user.PlatformUserId, "test", false, Guid.NewGuid());

    private static async Task<McpToolResult> Call(TableroMcpToolset ts, McpActor actor, string tool, object args)
        => await ts.ExecuteAsync(tool, JsonSerializer.Serialize(args), actor);

    private static JsonElement Root(McpToolResult r) => JsonDocument.Parse(r.Json).RootElement;
    private static int IntProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetInt32();
    private static long LongProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetInt64();
    private static long LongProp(McpToolResult r, string a, string b) => Root(r).GetProperty(a).GetProperty(b).GetInt64();
    private static string StrProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetString()!;
    private static string StrProp(McpToolResult r, string a, string b) => Root(r).GetProperty(a).GetProperty(b).GetString()!;
    private static Guid GuidProp(McpToolResult r, string name) => Guid.Parse(Root(r).GetProperty(name).GetString()!);
    private static Guid GuidProp(McpToolResult r, string a, string b) => Guid.Parse(Root(r).GetProperty(a).GetProperty(b).GetString()!);

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@estudio.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private async Task<Guid> SeedLineAsync(Guid tenantId, WhatsAppProvider provider)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var l = new WhatsAppLine { TenantId = tenantId, InstanceName = $"linea-{provider}-{Guid.NewGuid():N}"[..30], Provider = provider, Status = WhatsAppLineStatus.Connected };
        ctx.WhatsAppLines.Add(l);
        await ctx.SaveChangesAsync();
        return l.Id;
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

    /// <summary>Gestor de archivos en memoria (igual que en MarketingModuleTests, suficiente para el MCP).</summary>
    private sealed class MemFiles : IFileStorageService
    {
        private readonly Dictionary<Guid, (StoredFileDto Dto, byte[] Bytes)> _files = new();

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default)
        {
            var dto = new StoredFileDto(Guid.CreateVersion7(), request.Module, request.Ref1, request.Ref2, request.FileName,
                request.ContentType, request.Content.LongLength, DateTimeOffset.UtcNow, "Mem");
            _files[dto.Id] = (dto, request.Content);
            return Task.FromResult(dto);
        }
        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(_files.Values.Select(f => f.Dto).ToList());
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? f.Dto : null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default)
            => Task.FromResult(_files.TryGetValue(fileId, out var f) ? new FileStorageContent(f.Bytes, f.Dto.ContentType ?? "", f.Dto.FileName) : null);
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => ReadAsync(fileId, ct);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(_files.Remove(fileId));
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default)
            => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
    }

    /// <summary>IRolService que niega todo (sin matriz de marketing): para el test de permiso.</summary>
    private sealed class DenyRoles : IRolService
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

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class McpTablerosEstudioTests_Postgres : McpTablerosEstudioTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public McpTablerosEstudioTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class McpTablerosEstudioTests_SqlServer : McpTablerosEstudioTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public McpTablerosEstudioTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
