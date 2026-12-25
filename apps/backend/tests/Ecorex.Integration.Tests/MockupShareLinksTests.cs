using Ecorex.Application.Common;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Infrastructure.Auth;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Enlaces publicos de maquetas (ADR-0259) sobre PostgreSQL: permisos, clave, vencimiento en la zona de la empresa,
/// bloqueo por intentos, desactivar y aislamiento entre empresas. (Desde 2026-12-10 no se prueba en SQL Server.)
/// </summary>
public sealed class MockupShareLinksTests_Postgres : IClassFixture<PostgresTenantIsolationFixture>
{
    private const string Password = "clave-buena";

    /// <summary>24/12/2026 02:00 UTC = 23/12/2026 21:00 en Bogota.</summary>
    private static readonly DateTimeOffset Start = new(2026, 12, 24, 2, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly BogotaToday = new(2026, 12, 23);

    private readonly TenantIsolationDbFixture _fixture;
    private readonly FakeClock _clock = new() { Now = Start };

    public MockupShareLinksTests_Postgres(PostgresTenantIsolationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Crear_ExigeAdmin_Version_Clave_YFechaValida()
    {
        var tenant = await SeedTenantAsync();
        await using var ctx = _fixture.CreateContext(tenant);
        var project = await SeedProjectAsync(ctx, tenant, withVersion: false);
        var svc = Build(ctx, tenant);

        Assert.Equal(TaskCoreStatus.Invalid, (await svc.CreateAsync(project, null, Password, BogotaToday, "Ana", true)).Status);
        await AddVersionAsync(ctx, tenant, project);

        Assert.Equal(TaskCoreStatus.Forbidden, (await svc.CreateAsync(project, null, Password, BogotaToday, "Ana", false)).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.CreateAsync(project, null, "corta", BogotaToday, "Ana", true)).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.CreateAsync(project, null, Password, BogotaToday.AddDays(-1), "Ana", true)).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.CreateAsync(project, null, Password, BogotaToday.AddDays(366), "Ana", true)).Status);

        var created = await svc.CreateAsync(project, " Cliente ", Password, BogotaToday, "Ana", true);
        Assert.True(created.IsOk, created.Error);
        // "Hoy" es el dia de Bogota y abre hasta su medianoche (05:00 UTC).
        Assert.Equal(new DateTimeOffset(2026, 12, 24, 5, 0, 0, TimeSpan.Zero), created.Value!.ExpiresAt);
        Assert.Equal(BogotaToday, DateOnly.FromDateTime(created.Value.ExpiresAtLocal));
        Assert.Equal("Cliente", created.Value.Label);

        // En la BD no queda ni el token ni la clave en claro.
        var row = await ctx.MockupShareLinks.AsNoTracking().SingleAsync();
        Assert.DoesNotContain(created.Value.Token!, row.TokenHash + row.TokenProtected);
        Assert.DoesNotContain(Password, row.PasswordHash);
        Assert.Empty(await svc.ListAsync(project, false));
        Assert.Equal(created.Value.Token, Assert.Single(await svc.ListAsync(project, true)).Token);
    }

    [Fact]
    public async Task Abrir_CuentaEntradas_Vence_SeRenueva_YSeDesactiva()
    {
        var tenant = await SeedTenantAsync();
        await using var ctx = _fixture.CreateContext(tenant);
        var project = await SeedProjectAsync(ctx, tenant);
        var svc = Build(ctx, tenant);
        var link = (await svc.CreateAsync(project, "C", Password, BogotaToday, "Ana", true)).Value!;

        // El visitante es anonimo: sin empresa en el contexto.
        await using var anonCtx = _fixture.CreateContext(tenantId: null);
        var anon = Build(anonCtx, null);
        var (result, target) = await anon.ResolveAsync(link.Token!);
        Assert.Equal(MockupShareLookup.Ok, result);
        Assert.Equal((tenant, "demo"), (target!.TenantId, target.Slug));
        Assert.Equal(MockupShareLookup.NotFound, (await anon.ResolveAsync(link.Token + "x")).Result);

        Assert.Equal(MockupShareUnlock.WrongPassword, await anon.UnlockAsync(link.Token!, "otra-clave"));
        Assert.Equal(MockupShareUnlock.WrongPassword, await anon.UnlockAsync(link.Token!, null));
        Assert.Equal(MockupShareUnlock.Ok, await anon.UnlockAsync(link.Token!, " " + Password + " "));
        var listed = Assert.Single(await svc.ListAsync(project, true));
        Assert.Equal((1, Start), (listed.VisitCount, listed.LastVisitAt!.Value));

        // Vence a la medianoche de Bogota, aun con la clave buena.
        _clock.Now = new DateTimeOffset(2026, 12, 24, 5, 0, 0, TimeSpan.Zero);
        Assert.Equal(MockupShareLookup.Expired, (await anon.ResolveAsync(link.Token!)).Result);
        Assert.Equal(MockupShareUnlock.Unavailable, await anon.UnlockAsync(link.Token!, Password));
        Assert.Equal(MockupShareStatus.Expired, Assert.Single(await svc.ListAsync(project, true)).Status);

        // Renovar sin tocar la clave conserva el acceso; cambiarla da otra huella (saca a los que ya habian entrado).
        Assert.True((await svc.UpdateAsync(link.Id, "C", BogotaToday.AddDays(5), null, true)).IsOk);
        Assert.Equal(target.AccessStamp, (await anon.ResolveAsync(link.Token!)).Target!.AccessStamp);
        Assert.True((await svc.UpdateAsync(link.Id, "C", BogotaToday.AddDays(5), "clave-nueva", true)).IsOk);
        Assert.NotEqual(target.AccessStamp, (await anon.ResolveAsync(link.Token!)).Target!.AccessStamp);
        Assert.Equal(MockupShareUnlock.WrongPassword, await anon.UnlockAsync(link.Token!, Password));
        Assert.Equal(MockupShareUnlock.Ok, await anon.UnlockAsync(link.Token!, "clave-nueva"));

        Assert.Equal(TaskCoreStatus.Forbidden, (await svc.RevokeAsync(link.Id, false)).Status);
        Assert.True((await svc.RevokeAsync(link.Id, true)).IsOk);
        Assert.Equal(MockupShareLookup.NotFound, (await anon.ResolveAsync(link.Token!)).Result);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.UpdateAsync(link.Id, "C", BogotaToday.AddDays(5), null, true)).Status);
    }

    [Fact]
    public async Task Sugerencias_SeActivanYSeApagan_SinTocarLoDemas()
    {
        var tenant = await SeedTenantAsync();
        await using var ctx = _fixture.CreateContext(tenant);
        var project = await SeedProjectAsync(ctx, tenant);
        var svc = Build(ctx, tenant);
        var link = (await svc.CreateAsync(project, "C", Password, BogotaToday, "Ana", true)).Value!;
        Assert.False(link.AllowSuggestions);

        Assert.True((await svc.UpdateAsync(link.Id, "C", BogotaToday, null, true, allowSuggestions: true)).IsOk);
        var target = (await svc.ResolveAsync(link.Token!)).Target!;
        Assert.Equal((true, "Demo"), (target.AllowSuggestions, target.ProjectName));
        Assert.NotNull((await ctx.MockupShareLinks.AsNoTracking().SingleAsync()).SuggestionsNotifyUserId);

        // Sin decir nada queda como estaba.
        Assert.True((await svc.UpdateAsync(link.Id, "C", BogotaToday.AddDays(1), null, true)).IsOk);
        Assert.True((await svc.ResolveAsync(link.Token!)).Target!.AllowSuggestions);
        Assert.True((await svc.UpdateAsync(link.Id, "C", BogotaToday, null, true, allowSuggestions: false)).IsOk);
        Assert.False((await svc.ResolveAsync(link.Token!)).Target!.AllowSuggestions);
    }

    [Fact]
    public async Task ArchivarLaMaqueta_ApagaSusEnlaces()
    {
        var tenant = await SeedTenantAsync();
        await using var ctx = _fixture.CreateContext(tenant);
        var project = await SeedProjectAsync(ctx, tenant);
        var svc = Build(ctx, tenant);
        var link = (await svc.CreateAsync(project, null, Password, BogotaToday, null, true)).Value!;

        await ctx.MockupProjects.Where(p => p.Id == project).ExecuteUpdateAsync(s => s.SetProperty(p => p.DeletedAt, (DateTimeOffset?)Start));
        Assert.Equal(MockupShareLookup.NotFound, (await svc.ResolveAsync(link.Token!)).Result);
    }

    [Fact]
    public async Task MuchosIntentos_AlTiempo_NoPasanDelTope_YSeDesbloqueaSolo()
    {
        var tenant = await SeedTenantAsync();
        await using var ctx = _fixture.CreateContext(tenant);
        var project = await SeedProjectAsync(ctx, tenant);
        var svc = Build(ctx, tenant);
        var link = (await svc.CreateAsync(project, null, Password, BogotaToday, null, true)).Value!;

        var results = await Task.WhenAll(Enumerable.Range(0, 25).Select(async i =>
        {
            await using var c = _fixture.CreateContext(tenantId: null);
            return await Build(c, null).UnlockAsync(link.Token!, "mala-" + i);
        }));
        Assert.Equal(MockupShareService.MaxFailedAttempts, results.Count(r => r == MockupShareUnlock.WrongPassword));
        Assert.Equal(15, results.Count(r => r == MockupShareUnlock.Locked));

        // Bloqueado: ni la clave buena entra hasta que pasa el tiempo.
        Assert.Equal(MockupShareUnlock.Locked, await svc.UnlockAsync(link.Token!, Password));
        Assert.True(Assert.Single(await svc.ListAsync(project, true)).IsLocked);
        _clock.Now = Start + MockupShareService.LockDuration;
        Assert.Equal(MockupShareUnlock.Ok, await svc.UnlockAsync(link.Token!, Password));
        Assert.False(Assert.Single(await svc.ListAsync(project, true)).IsLocked);
    }

    [Fact]
    public async Task OtraEmpresa_NoVeNiCambiaElEnlace()
    {
        var a = await SeedTenantAsync();
        var b = await SeedTenantAsync();
        await using var ctxA = _fixture.CreateContext(a);
        var project = await SeedProjectAsync(ctxA, a);
        var svcA = Build(ctxA, a);
        var link = (await svcA.CreateAsync(project, null, Password, BogotaToday, null, true)).Value!;

        await using var ctxB = _fixture.CreateContext(b);
        var svcB = Build(ctxB, b);
        Assert.Empty(await svcB.ListAsync(project, true));
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.CreateAsync(project, null, Password, BogotaToday, null, true)).Status);
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.UpdateAsync(link.Id, null, BogotaToday, "otra-clave", true)).Status);
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.RevokeAsync(link.Id, true)).Status);
        Assert.Equal(MockupShareUnlock.Ok, await svcA.UnlockAsync(link.Token!, Password));
    }

    // ---- Helpers ----

    private MockupShareService Build(EcorexDbContext ctx, Guid? tenantId)
        => new(ctx, new TestTenantContext(tenantId), new Pbkdf2PasswordHasher(), new ReverseProtector(), new AuditWriter(ctx), _clock);

    private async Task<Guid> SeedTenantAsync()
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = "Enlaces " + id, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return id;
    }

    private static async Task<Guid> SeedProjectAsync(EcorexDbContext ctx, Guid tenantId, bool withVersion = true)
    {
        var project = new MockupProject { TenantId = tenantId, Slug = "demo", Name = "Demo" };
        ctx.MockupProjects.Add(project);
        await ctx.SaveChangesAsync();
        if (withVersion) { await AddVersionAsync(ctx, tenantId, project.Id); }
        return project.Id;
    }

    private static async Task AddVersionAsync(EcorexDbContext ctx, Guid tenantId, Guid projectId)
    {
        var version = new MockupVersion { TenantId = tenantId, MockupProjectId = projectId, Number = 1, ZipFileId = Guid.NewGuid() };
        ctx.MockupVersions.Add(version);
        (await ctx.MockupProjects.SingleAsync(p => p.Id == projectId)).CurrentVersionId = version.Id;
        await ctx.SaveChangesAsync();
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = Guid.NewGuid();
    }

    private sealed class ReverseProtector : ISecretProtector
    {
        public string Protect(string plaintext) => new(plaintext.Reverse().ToArray());
        public string Unprotect(string ciphertext) => Protect(ciphertext);
    }
}
