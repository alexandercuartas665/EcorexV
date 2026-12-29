using System.Text;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Marketing;
using Ecorex.Application.Mcp;
using Ecorex.Application.Medios;
using Ecorex.Application.Roles;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Entrada de imagenes/videos por la IA (ADR-0228) en matriz dual PostgreSQL / SQL Server: enlace de subida (emitir,
/// subir con el token, estado, tope de archivos, vencimiento, otro tenant), copiar entre la galeria de plantillas y la
/// biblioteca del Estudio, gateo de permiso y exposicion de las herramientas. La galeria y la biblioteca son las reales.
/// </summary>
public abstract class McpTablerosMediosTestsBase
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);

    // PNG real de 1x1 (firma + IHDR): pasa la validacion de contenido de la galeria y de la biblioteca.
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private readonly TenantIsolationDbFixture _fixture;

    protected McpTablerosMediosTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Enlace_SubirEstadoTopeYVencimiento()
    {
        var t = await SeedTenantAsync("Medios A");
        var user = await SeedUserAsync(t, "ana");
        await using var ctx = _fixture.CreateContext(t);
        var clock = new MutableClock(Inicio);
        var files = new MemFiles();
        var (ts, intake) = Build(ctx, t, user, files, clock, roles: null);
        var actor = Actor(t, user);

        // Exposicion: las 3 herramientas, estado_subida de solo lectura.
        var names = ts.GetSpecs().Select(s => s.Name).ToHashSet();
        Assert.Contains("solicitar_subida", names);
        Assert.Contains("estado_subida", names);
        Assert.Contains("copiar_a_galeria", names);
        Assert.Contains("estado_subida", ts.ReadOnlyTools);
        Assert.DoesNotContain("solicitar_subida", ts.ReadOnlyTools);

        Assert.True((await Call(ts, actor, "solicitar_subida", new { destino = "otro" })).IsError);
        var r = await Call(ts, actor, "solicitar_subida", new { destino = "galeria_plantillas", max_archivos = 2, minutos = 30, descripcion = "Logo" });
        Assert.False(r.IsError, r.Json);
        var root = Root(r);
        var ticketId = Guid.Parse(root.GetProperty("enlace_id").GetString()!);
        var url = root.GetProperty("enlace").GetString()!;
        Assert.StartsWith("https://test.local/subir/", url);
        Assert.StartsWith("https://test.local/api/subir/", root.GetProperty("api_url").GetString()!);
        var token = url[(url.LastIndexOf('/') + 1)..];

        // Nada subido aun.
        Assert.Equal(0, IntProp(await Call(ts, actor, "estado_subida", new { enlace_id = ticketId.ToString() }), "total"));

        // Un archivo que no es imagen: rechazado por la galeria y NO cuenta para el tope.
        var bad = await intake.SubirConEnlaceAsync(token, new MemoryStream(Encoding.ASCII.GetBytes("hola")), "nota.txt", "text/plain");
        Assert.False(bad.Ok);

        var ok1 = await intake.SubirConEnlaceAsync(token, new MemoryStream(Png), "logo.png", "image/png");
        Assert.True(ok1.Ok, ok1.Error);
        Assert.StartsWith("https://test.local/i/", ok1.Item!.Url);
        Assert.Equal("Logo", ok1.Item.Descripcion);
        var ok2 = await intake.SubirConEnlaceAsync(token, new MemoryStream(Png), "sin-extension", "image/png");
        Assert.True(ok2.Ok, ok2.Error);

        // Tope de 2 archivos.
        var tope = await intake.SubirConEnlaceAsync(token, new MemoryStream(Png), "tercero.png", "image/png");
        Assert.False(tope.Ok);
        Assert.Contains("2 archivo", tope.Error);

        var estado = await Call(ts, actor, "estado_subida", new { enlace_id = ticketId.ToString() });
        Assert.Equal(2, IntProp(estado, "total"));
        var primero = Root(estado).GetProperty("archivos")[0];
        Assert.Equal("galeria_plantillas", primero.GetProperty("destino").GetString());
        Assert.Equal(1, primero.GetProperty("ancho").GetInt32());

        // Vencimiento: un enlace nuevo deja de servir a los 31 minutos.
        var r2 = Root(await Call(ts, actor, "solicitar_subida", new { destino = "biblioteca_estudio" }));
        var token2 = r2.GetProperty("enlace").GetString()!.Split('/')[^1];
        Assert.NotNull(intake.LeerEnlace(token2).Ticket);
        clock.Now = Inicio.AddMinutes(31);
        var (vencido, motivo) = intake.LeerEnlace(token2);
        Assert.Null(vencido);
        Assert.Contains("vencio", motivo);
        Assert.False((await intake.SubirConEnlaceAsync(token2, new MemoryStream(Png), "x.png", "image/png")).Ok);

        // Token alterado.
        Assert.Null(intake.LeerEnlace(token + "x").Ticket);
    }

    [Fact]
    public async Task Enlace_NoCruzaDeTenant()
    {
        var a = await SeedTenantAsync("Medios A2");
        var b = await SeedTenantAsync("Medios B2");
        var ua = await SeedUserAsync(a, "ana");
        var ub = await SeedUserAsync(b, "beto");
        var clock = new MutableClock(Inicio);
        var files = new MemFiles();

        await using var ctxA = _fixture.CreateContext(a);
        var (tsA, intakeA) = Build(ctxA, a, ua, files, clock, roles: null);
        var ra = Root(await Call(tsA, Actor(a, ua), "solicitar_subida", new { destino = "biblioteca_estudio" }));
        var ticketId = Guid.Parse(ra.GetProperty("enlace_id").GetString()!);
        var token = ra.GetProperty("enlace").GetString()!.Split('/')[^1];
        Assert.True((await intakeA.SubirConEnlaceAsync(token, new MemoryStream(Png), "foto.png", "image/png")).Ok);

        // Con el tenant B activo el enlace de A no se usa ni se ve, y el estado de A no aparece en B.
        await using var ctxB = _fixture.CreateContext(b);
        var (tsB, intakeB) = Build(ctxB, b, ub, files, clock, roles: null);
        var cruzado = await intakeB.SubirConEnlaceAsync(token, new MemoryStream(Png), "foto.png", "image/png");
        Assert.False(cruzado.Ok);
        Assert.False((await intakeB.VerEnlaceAsync(token)).Valido);
        Assert.Equal(0, IntProp(await Call(tsB, Actor(b, ub), "estado_subida", new { enlace_id = ticketId.ToString() }), "total"));
        Assert.Equal(1, IntProp(await Call(tsA, Actor(a, ua), "estado_subida", new { enlace_id = ticketId.ToString() }), "total"));
    }

    [Fact]
    public async Task Copiar_PuenteGaleriaBiblioteca_YPermisos()
    {
        var t = await SeedTenantAsync("Medios C");
        var user = await SeedUserAsync(t, "ana");
        await using var ctx = _fixture.CreateContext(t);
        var files = new MemFiles();
        var (ts, _) = Build(ctx, t, user, files, new MutableClock(Inicio), roles: null);
        var actor = Actor(t, user);

        // Un medio en la biblioteca del Estudio (subido por la pantalla).
        var marketing = new MarketingService(ctx, new TestTenantContext(t, user.PlatformUserId), files, new MutableClock(Inicio));
        var medio = await marketing.SubirMedioAsync(new MemoryStream(Png), "banner.png", "image/png", null);
        Assert.True(medio.Ok, medio.Error);

        // Biblioteca -> galeria de plantillas.
        var c1 = await Call(ts, actor, "copiar_a_galeria", new { destino = "galeria_plantillas", origen = "medio_estudio", id = medio.Id!.Value.ToString(), descripcion = "Banner" });
        Assert.False(c1.IsError, c1.Json);
        var archivo = Root(c1).GetProperty("archivo");
        Assert.StartsWith("https://test.local/i/", archivo.GetProperty("url").GetString()!);
        var galeriaId = archivo.GetProperty("id").GetString()!;

        // Galeria -> biblioteca (puente de vuelta).
        var c2 = await Call(ts, actor, "copiar_a_galeria", new { destino = "biblioteca_estudio", origen = "imagen_galeria", id = galeriaId });
        Assert.False(c2.IsError, c2.Json);
        Assert.Equal("biblioteca_estudio", Root(c2).GetProperty("archivo").GetProperty("destino").GetString());

        // La galeria se lista por URL: imagen_galeria tambien acepta la url publica (/i/...).
        var c3 = await Call(ts, actor, "copiar_a_galeria", new { destino = "biblioteca_estudio", origen = "imagen_galeria", url = archivo.GetProperty("url").GetString() });
        Assert.False(c3.IsError, c3.Json);
        Assert.True((await Call(ts, actor, "copiar_a_galeria", new { destino = "biblioteca_estudio", origen = "imagen_galeria", url = "https://test.local/i/" + Guid.NewGuid().ToString("N") + ".png" })).IsError);

        // Validaciones de origen.
        Assert.True((await Call(ts, actor, "copiar_a_galeria", new { destino = "galeria_plantillas", origen = "url", url = "http://inseguro.test/a.png" })).IsError);
        Assert.True((await Call(ts, actor, "copiar_a_galeria", new { destino = "galeria_plantillas", origen = "medio_estudio", id = Guid.NewGuid().ToString() })).IsError);
        Assert.True((await Call(ts, actor, "copiar_a_galeria", new { destino = "galeria_plantillas", origen = "telepatia" })).IsError);

        // Sin permisos de plantillas ni de marketing: todo negado.
        var (tsDeny, _) = Build(ctx, t, user, files, new MutableClock(Inicio), roles: new DenyRoles());
        Assert.True((await Call(tsDeny, actor, "solicitar_subida", new { destino = "galeria_plantillas" })).IsError);
        Assert.True((await Call(tsDeny, actor, "copiar_a_galeria", new { destino = "biblioteca_estudio", origen = "imagen_galeria", id = galeriaId })).IsError);
    }

    [Fact]
    public async Task Copiar_PorDireccion_SoloLeeLaGaleriaPropia()
    {
        var t = await SeedTenantAsync("Medios D");
        var otra = await SeedTenantAsync("Medios E");
        var user = await SeedUserAsync(t, "eva");
        var propia = $"/uploads/templates/{Guid.NewGuid():N}/vieja.png";
        var ajena = $"/uploads/templates/{Guid.NewGuid():N}/ajena.png";
        await SeedGaleriaAsync(t, propia);
        await SeedGaleriaAsync(otra, ajena);
        await using var ctx = _fixture.CreateContext(t);
        var (ts, _) = Build(ctx, t, user, new MemFiles(), new MutableClock(Inicio), roles: null);
        var actor = Actor(t, user);
        Task<McpToolResult> Copiar(string url) => Call(ts, actor, "copiar_a_galeria", new { destino = "biblioteca_estudio", origen = "imagen_galeria", url });

        var ok = await Copiar("https://test.local" + propia);
        Assert.False(ok.IsError, ok.Json);
        // El lector de disco de la prueba devuelve cualquier archivo: solo la busqueda en la galeria lo impide.
        foreach (var url in new[] { ajena, $"/uploads/tasks/{otra:N}/a.png", $"uploads/tasks/{otra:N}/a.png", $"https://test.local/uploads/tasks/{otra:N}/a.png?x=/uploads/otra.png" })
        {
            Assert.True((await Copiar(url)).IsError, url);
        }
        // La direccion de la galeria propia pegada al final no desvia la lectura al archivo ajeno: se lee la guardada.
        var desviada = await Copiar($"https://test.local/uploads/tasks/{otra:N}/a.png?x={propia}");
        Assert.False(desviada.IsError, desviada.Json);
        Assert.Equal("vieja.png", Root(desviada).GetProperty("archivo").GetProperty("nombre").GetString());
    }

    private async Task SeedGaleriaAsync(Guid tenantId, string url)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        ctx.TemplateAssets.Add(new TemplateAsset { TenantId = tenantId, FileName = Path.GetFileName(url), Url = url, MimeType = "image/png" });
        await ctx.SaveChangesAsync();
    }

    // ---- Armado ----

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private static (TableroMcpToolset Toolset, MediaIntakeService Intake) Build(EcorexDbContext ctx, Guid tenantId, Usuario user,
        IFileStorageService files, TimeProvider clock, IRolService? roles)
    {
        var tenant = new TestTenantContext(tenantId, user.PlatformUserId);
        var gallery = new TemplateGalleryService(ctx, tenant, files);
        var marketing = new MarketingService(ctx, tenant, files, clock);
        var links = new TestLinks();
        var intake = new MediaIntakeService(ctx, tenant, files, new TestProtector(), clock, gallery, marketing, links, new AnyUpload(), new AuditWriter(ctx));
        var ts = new TableroMcpToolset(ctx, null!, null!, null!, roles: roles, marketing: marketing, audit: new AuditWriter(ctx),
            links: links, medios: intake);
        return (ts, intake);
    }

    private static McpActor Actor(Guid tenantId, Usuario user)
        => new(tenantId, user.TenantUserId, user.PlatformUserId, "test", false, Guid.NewGuid());

    private static async Task<McpToolResult> Call(TableroMcpToolset ts, McpActor actor, string tool, object args)
        => await ts.ExecuteAsync(tool, JsonSerializer.Serialize(args), actor);

    private static JsonElement Root(McpToolResult r) => JsonDocument.Parse(r.Json).RootElement;
    private static int IntProp(McpToolResult r, string name) => Root(r).GetProperty(name).GetInt32();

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
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@medios.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    // ---- Dobles ----

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }

    private sealed class AnyUpload : IAgentAssetReader
    {
        public Task<string?> ReadBase64Async(string? localUrl, CancellationToken cancellationToken = default) => Task.FromResult<string?>(Convert.ToBase64String(Png));
    }

    private sealed class TestLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => "https://test.local/t/" + taskId;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl)
            => pathOrUrl is null ? null : pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? pathOrUrl : "https://test.local" + pathOrUrl;
    }

    /// <summary>Protector de prueba: JSON en base64url con una "firma" trivial (basta para probar alterado/valido).</summary>
    private sealed class TestProtector : IUploadTicketProtector
    {
        public string Protect(UploadTicket ticket)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ticket))).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public UploadTicket? Unprotect(string token)
        {
            try
            {
                var s = token.Replace('-', '+').Replace('_', '/');
                s = s.PadRight(s.Length + ((4 - s.Length % 4) % 4), '=');
                return JsonSerializer.Deserialize<UploadTicket>(Encoding.UTF8.GetString(Convert.FromBase64String(s)));
            }
            catch { return null; }
        }
    }

    /// <summary>Gestor de archivos en memoria que SI filtra por modulo / Ref1 / Ref2 (el estado del enlace lo usa).</summary>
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
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(_files.Values.Select(f => f.Dto)
                .Where(d => d.Module == module && (ref1 == null || d.Ref1 == ref1) && (ref2 == null || d.Ref2 == ref2)).ToList());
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

    /// <summary>IRolService que niega todo: para el gateo de permiso.</summary>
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
public sealed class McpTablerosMediosTests_Postgres : McpTablerosMediosTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public McpTablerosMediosTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class McpTablerosMediosTests_SqlServer : McpTablerosMediosTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public McpTablerosMediosTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
