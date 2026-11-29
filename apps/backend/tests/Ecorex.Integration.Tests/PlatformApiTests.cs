using System.IO.Compression;
using Ecorex.Application.Common;
using Ecorex.Application.Integraciones.Cerebro;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Platform;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// API de PLATAFORMA (ADR-0213) en matriz dual PostgreSQL / SQL Server:
/// - Token de plataforma: se emite solo para un operador activo, resuelve por hash al operador, exige el alcance,
///   deja de resolver al revocarlo o si el usuario pierde el rol / se inactiva; nunca se guarda el valor; tope de activos.
/// - Flujo de la API: con el actor del token se importa y publica un cerebro plantilla (la version sube) y se sube una
///   maqueta a la empresa A dentro de SU contexto: queda en A y no en B, auditada a nombre del operador.
/// </summary>
public abstract class PlatformApiTestsBase
{
    private const string Scope = PlatformApiToken.ScopePlatformPublish;

    private readonly TenantIsolationDbFixture _fixture;

    protected PlatformApiTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Token_EmitirResolverRevocar_YAlcance()
    {
        var op = await SeedPlatformUserAsync(PlatformRole.SuperAdmin);
        IssuedPlatformToken issued;
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            var svc = Build(ctx);
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.IssueAsync(op, "x", "mcp:tableros"));
            issued = await svc.IssueAsync(op, "  IA cerebros  ");
            Assert.StartsWith(ApiTokenHasher.TokenPrefix, issued.PlainToken);
            Assert.Equal("IA cerebros", issued.Token.Name);
            Assert.Equal(Scope, issued.Token.Scope);

            // Solo el hash queda guardado.
            var row = await ctx.PlatformApiTokens.AsNoTracking().SingleAsync(t => t.Id == issued.Token.Id);
            Assert.Equal(ApiTokenHasher.Hash(issued.PlainToken), row.TokenHash);
            Assert.NotEqual(issued.PlainToken, row.TokenHash);
            Assert.True(await ctx.SuperAdminAuditLogs.AnyAsync(a => a.EntityId == issued.Token.Id && a.ActionName == "platform.token.issue"));
        }

        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            var svc = Build(ctx);
            var actor = await svc.ResolveAsync("  " + issued.PlainToken + " ", Scope);
            Assert.NotNull(actor);
            Assert.Equal(op, actor!.PlatformUserId);
            Assert.Equal(issued.Token.Id, actor.TokenId);
            Assert.NotNull((await ctx.PlatformApiTokens.AsNoTracking().SingleAsync(t => t.Id == issued.Token.Id)).LastUsedAt);

            Assert.Null(await svc.ResolveAsync(issued.PlainToken, "mcp:tableros"));
            Assert.Null(await svc.ResolveAsync("ecx_basura", Scope));
            Assert.Null(await svc.ResolveAsync("", Scope));

            var listed = (await svc.ListAsync()).Single(t => t.Id == issued.Token.Id);
            Assert.True(listed.IsActive);
            Assert.Equal("Operador " + op.ToString("N")[..6], listed.OwnerName);

            Assert.True(await svc.RevokeAsync(issued.Token.Id, op));
            Assert.True(await svc.RevokeAsync(issued.Token.Id, op)); // idempotente
            Assert.False(await svc.RevokeAsync(Guid.CreateVersion7(), op));
            Assert.Null(await svc.ResolveAsync(issued.PlainToken, Scope));
            Assert.False((await svc.ListAsync()).Single(t => t.Id == issued.Token.Id).IsActive);
        }
    }

    [Fact]
    public async Task Token_SoloOperadoresActivos_YTope()
    {
        var sinRol = await SeedPlatformUserAsync(role: null);
        var op = await SeedPlatformUserAsync(PlatformRole.TechnicalOperator);
        await using var ctx = _fixture.CreateContext(tenantId: null);
        var svc = Build(ctx);

        // Un usuario sin rol de plataforma no emite.
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.IssueAsync(sinRol, "x"));

        var issued = await svc.IssueAsync(op, "temporal");
        Assert.NotNull(await svc.ResolveAsync(issued.PlainToken, Scope));

        // Si pierde el rol de plataforma, su token deja de resolver; al recuperarlo vuelve (no se revoco).
        var user = await ctx.PlatformUsers.SingleAsync(u => u.Id == op);
        user.PlatformRole = null;
        await ctx.SaveChangesAsync();
        Assert.Null(await svc.ResolveAsync(issued.PlainToken, Scope));
        user.PlatformRole = PlatformRole.TechnicalOperator;
        user.Status = PlatformUserStatus.Suspended;
        await ctx.SaveChangesAsync();
        Assert.Null(await svc.ResolveAsync(issued.PlainToken, Scope));
        user.Status = PlatformUserStatus.Active;
        await ctx.SaveChangesAsync();
        Assert.NotNull(await svc.ResolveAsync(issued.PlainToken, Scope));

        // Tope de activos por operador.
        for (var i = 1; i < PlatformApiTokenService.MaxActivePerUser; i++) { await svc.IssueAsync(op, "t" + i); }
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.IssueAsync(op, "uno mas"));
        await svc.RevokeAsync(issued.Token.Id, op);
        Assert.NotNull(await svc.IssueAsync(op, "cabe de nuevo"));
    }

    [Fact]
    public async Task FlujoApi_CerebroYMaqueta_ConElActorDelToken()
    {
        var a = await SeedTenantAsync("Plataforma API A");
        var b = await SeedTenantAsync("Plataforma API B");
        var op = await SeedPlatformUserAsync(PlatformRole.SuperAdmin);

        PlatformActor actor;
        Guid templateId;
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            var tokens = Build(ctx);
            var issued = await tokens.IssueAsync(op, "IA");
            actor = (await tokens.ResolveAsync(issued.PlainToken, Scope))!;

            // Cerebro plantilla: lo que hacen /importar y /publicar.
            var brains = new BrainTemplateService(ctx, new AuditWriter(ctx));
            templateId = (await brains.SaveAsync(null, new BrainTemplateInput("Guia API " + Guid.NewGuid().ToString("N")[..6], null, null, null,
                IsLocked: true, BrainTemplateTargets.Tenants, new[] { a }), actor.PlatformUserId)).Value;
            var imported = await brains.ImportVaultAsync(templateId, VaultZip(("00 - LEEME PRIMERO", "Hola [[R01]]"), ("R01", "Receta")),
                actor.PlatformUserId);
            Assert.True(imported.IsOk, imported.Error);
            Assert.Equal(2, imported.Value);
            var plan = await brains.PreparePublishAsync(templateId, actor.PlatformUserId);
            Assert.True(plan.IsOk, plan.Error);
            Assert.Equal(1, plan.Value!.Snapshot.Version);
            Assert.Equal(a, Assert.Single(plan.Value.Tenants).Id);
            Assert.True(await ctx.SuperAdminAuditLogs.AnyAsync(l => l.EntityId == templateId && l.ActionName == "cerebro.plantilla.importar"
                && l.ActorUserId == op));
        }

        // Maqueta: subida dentro del contexto de la empresa A con el operador como usuario (lo que hace el endpoint).
        var files = new MemoryFiles();
        await using (var ctxA = _fixture.CreateContext(a))
        {
            var mockups = new MockupService(ctxA, new TestTenantContext(a, actor.PlatformUserId), files, new AuditWriter(ctxA));
            Assert.True((await mockups.CreateProjectAsync("Portal cliente", "portal-cliente", null, isOwnerOrAdmin: true)).IsOk);
            var v = await mockups.UploadVersionAsync("portal-cliente", SiteZip("A"), "desde la API", $"{actor.DisplayName} (via API de plataforma)",
                isOwnerOrAdmin: true);
            Assert.True(v.IsOk, v.Error);
            Assert.Equal(1, v.Value!.Number);
            Assert.Equal("portal-cliente", Assert.Single(await mockups.ListProjectsAsync()).Slug);
            Assert.True(await ctxA.SuperAdminAuditLogs.AnyAsync(l => l.ActionName == "maqueta.version.upload" && l.ActorUserId == op && l.TenantId == a));
        }
        await using (var ctxB = _fixture.CreateContext(b))
        {
            var mockups = new MockupService(ctxB, new TestTenantContext(b, actor.PlatformUserId), files, new AuditWriter(ctxB));
            Assert.Empty(await mockups.ListProjectsAsync());
            Assert.Null(await mockups.GetProjectAsync("portal-cliente"));
        }

        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            Assert.True((await new BrainTemplateService(ctx, new AuditWriter(ctx)).ArchiveAsync(templateId, op)).IsOk);
        }
    }

    [Fact]
    public async Task Cerebro_CrearComoGuiaDeTema_YUnaPorTema()
    {
        var op = await SeedPlatformUserAsync(PlatformRole.SuperAdmin);
        var tema = "mk" + Guid.NewGuid().ToString("N")[..6];

        Guid id1, id2;
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            var brains = new BrainTemplateService(ctx, new AuditWriter(ctx));

            // Crear desde cero + marcar como guia del tema (lo que hace POST /cerebros-plantilla con guia_mcp+tema).
            id1 = (await brains.SaveAsync(null, new BrainTemplateInput("Cerebro X " + Guid.NewGuid().ToString("N")[..6], null, null, null,
                IsLocked: true, BrainTemplateTargets.All, null), op)).Value;
            Assert.True((await brains.SetMcpGuideAsync(id1, true, tema, op)).IsOk);
            var sum1 = (await brains.ListAsync()).Single(t => t.Id == id1);
            Assert.True(sum1.IsMcpGuide);
            Assert.Equal(tema, sum1.McpGuideTopic);

            // Segunda plantilla como guia del MISMO tema: desmarca la primera (una sola guia por tema).
            id2 = (await brains.SaveAsync(null, new BrainTemplateInput("Cerebro Y " + Guid.NewGuid().ToString("N")[..6], null, null, null,
                IsLocked: true, BrainTemplateTargets.All, null), op)).Value;
            Assert.True((await brains.SetMcpGuideAsync(id2, true, tema, op)).IsOk);
            Assert.False((await brains.ListAsync()).Single(t => t.Id == id1).IsMcpGuide);
            Assert.True((await brains.ListAsync()).Single(t => t.Id == id2).IsMcpGuide);

            // Una guia de OTRO tema no toca la del tema anterior.
            Assert.True((await brains.SetMcpGuideAsync(id1, true, "ot" + Guid.NewGuid().ToString("N")[..6], op)).IsOk);
            Assert.True((await brains.ListAsync()).Single(t => t.Id == id2).IsMcpGuide);
            Assert.True(await ctx.SuperAdminAuditLogs.AnyAsync(l => l.EntityId == id1 && l.ActionName == "cerebro.plantilla.crear" && l.ActorUserId == op));
        }

        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            var brains = new BrainTemplateService(ctx, new AuditWriter(ctx));
            Assert.True((await brains.ArchiveAsync(id1, op)).IsOk);
            Assert.True((await brains.ArchiveAsync(id2, op)).IsOk);
        }
    }

    // ---- Helpers ----

    private static PlatformApiTokenService Build(EcorexDbContext ctx) => new(ctx, new AuditWriter(ctx));

    private async Task<Guid> SeedPlatformUserAsync(PlatformRole? role)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.PlatformUsers.Add(new PlatformUser
        {
            Id = id,
            Email = $"op-{id:N}@plataforma.test",
            DisplayName = "Operador " + id.ToString("N")[..6],
            Status = PlatformUserStatus.Active,
            PlatformRole = role
        });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, Status = TenantStatus.Active });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    /// <summary>Vault de Obsidian minimo: un .md por nota.</summary>
    private static byte[] VaultZip(params (string Title, string Body)[] notes)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (title, body) in notes)
            {
                using var w = new StreamWriter(archive.CreateEntry($"vault/{title}.md").Open());
                w.Write(body);
            }
        }
        return ms.ToArray();
    }

    private static byte[] SiteZip(string marker)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var w = new StreamWriter(archive.CreateEntry("site/index.html").Open());
            w.Write($"<html>{marker}</html>");
        }
        return ms.ToArray();
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }

    private sealed class MemoryFiles : IFileStorageService
    {
        private readonly Dictionary<Guid, FileStorageSaveRequest> _byId = new();

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest request, CancellationToken ct = default)
        {
            var id = Guid.NewGuid();
            _byId[id] = request;
            return Task.FromResult(new StoredFileDto(id, request.Module, request.Ref1, request.Ref2, request.FileName,
                request.ContentType, request.Content.Length, DateTimeOffset.UtcNow, "memory"));
        }

        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StoredFileDto>>(Array.Empty<StoredFileDto>());
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult<StoredFileDto?>(null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult<FileStorageContent?>(null);
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default)
            => Task.FromResult(_byId.TryGetValue(fileId, out var r) ? new FileStorageContent(r.Content, r.ContentType, r.FileName) : null);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(_byId.Remove(fileId));
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default)
            => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyCollection<string>>(Array.Empty<string>());
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class PlatformApiTests_Postgres : PlatformApiTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public PlatformApiTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class PlatformApiTests_SqlServer : PlatformApiTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public PlatformApiTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
