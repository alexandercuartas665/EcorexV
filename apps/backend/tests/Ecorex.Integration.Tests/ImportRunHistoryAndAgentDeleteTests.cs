using Ecorex.Application.Agents;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Historial de una programacion filtrado por fechas del calendario del tenant, y eliminacion de agentes Colmena:
/// solo revocados, sin programaciones/flujos/busquedas que los usen, y desvinculando los pasos de flujo.
/// </summary>
public abstract class ImportRunHistoryAndAgentDeleteTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ImportRunHistoryAndAgentDeleteTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Historial_FiltraPorDiaDelTenant_Pagina_YNoSeVeDesdeOtro()
    {
        var t = await SeedTenantAsync();
        var proc = await SeedProcessAsync(t, clientId: null);
        await using (var ctx = _fixture.CreateContext(t))
        {
            // Bogota = UTC-5: el 10 va de 05:00Z del 10 a 05:00Z del 11.
            foreach (var utc in new[] { "2026-11-10T04:59:00Z", "2026-11-10T05:00:00Z", "2026-11-11T04:59:00Z", "2026-11-11T05:00:00Z" })
            {
                ctx.ImportRuns.Add(new ImportRun { TenantId = t, ProcessId = proc, FiredAt = DateTimeOffset.Parse(utc), Result = ImportRunResult.Ok });
            }
            await ctx.SaveChangesAsync();
        }

        await using var db = _fixture.CreateContext(t);
        var svc = Config(db, t);
        var dia = new DateOnly(2026, 11, 10);

        var solo10 = await svc.ListRunHistoryAsync(proc, dia, dia);
        Assert.Equal(2, solo10.Total);
        Assert.Equal(new[] { "10 23:59", "10 00:00" }, solo10.Runs.Select(r => r.FiredAt.ToString("dd HH:mm")));
        Assert.Equal(3, (await svc.ListRunHistoryAsync(proc, dia, null)).Total);
        Assert.Equal(3, (await svc.ListRunHistoryAsync(proc, null, dia)).Total);

        var pagina = await svc.ListRunHistoryAsync(proc, null, null, take: 1);
        Assert.Equal((1, 4), (pagina.Runs.Count, pagina.Total));

        var otro = await SeedTenantAsync();
        await using var dbOtro = _fixture.CreateContext(otro);
        Assert.Equal(0, (await Config(dbOtro, otro).ListRunHistoryAsync(proc, null, null)).Total);
    }

    [Fact]
    public async Task Eliminar_ExigeRevocar_YQueNadaLoUse()
    {
        var t = await SeedTenantAsync();
        var (id, publicId) = await SeedClientAsync(t);
        var proc = await SeedProcessAsync(t, id);
        Guid busqueda;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var b = new ContactSearchDefinition { TenantId = t, Name = "Ferreterias", ExtractionPrompt = "nombre", ClientId = publicId };
            ctx.ContactSearchDefinitions.Add(b);
            await ctx.SaveChangesAsync();
            busqueda = b.Id;
        }

        Assert.Contains("Revoca", await DeleteErrorAsync(t, id));
        await using (var ctx = _fixture.CreateContext(t)) { Assert.True(await Agents(ctx, t).RevokeAsync(id, Guid.Empty)); }

        var error = await DeleteErrorAsync(t, id);
        Assert.Contains("Cargue diario", error);
        Assert.Contains("Ferreterias", error);

        await using (var ctx = _fixture.CreateContext(t))
        {
            (await ctx.ImportProcesses.SingleAsync(p => p.Id == proc)).ClientId = null;
            (await ctx.ContactSearchDefinitions.SingleAsync(s => s.Id == busqueda)).ClientId = null;
            await ctx.SaveChangesAsync();
        }

        // Otra empresa no lo puede eliminar.
        var otro = await SeedTenantAsync();
        await using (var ctx = _fixture.CreateContext(otro)) { Assert.False(await Agents(ctx, otro).DeleteAsync(id, Guid.Empty)); }

        await using (var ctx = _fixture.CreateContext(t)) { Assert.True(await Agents(ctx, t).DeleteAsync(id, Guid.Empty)); }
        await using var check = _fixture.CreateContext(t);
        Assert.False(await check.DataClients.AnyAsync(c => c.Id == id));
    }

    [Fact]
    public async Task Eliminar_DesvinculaLosPasosDeFlujo()
    {
        var t = await SeedTenantAsync();
        var (id, _) = await SeedClientAsync(t, activo: false);
        Guid nodeAgentId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var ai = new AiAgent { TenantId = t, Name = "Investigador" };
            var def = new WorkflowDefinition { TenantId = t, ProcessCode = "FLW-WEB", Name = "Web", BpmnXml = "<xml/>", Version = 1 };
            var node = new WorkflowNode { TenantId = t, DefinitionId = def.Id, BpmnElementId = "T1", Name = "Buscar", NodeType = WorkflowNodeType.Task };
            var link = new WorkflowNodeAgent { TenantId = t, NodeId = node.Id, AiAgentId = ai.Id, ColmenaClientId = id, ColmenaSessionKey = "perfil" };
            ctx.AddRange(ai, def, node, link);
            await ctx.SaveChangesAsync();
            nodeAgentId = link.Id;
        }

        await using (var ctx = _fixture.CreateContext(t))
        {
            var usage = await Agents(ctx, t).GetUsageAsync(id);
            Assert.Empty(usage.EnUso);
            Assert.Equal(1, usage.PasosDeFlujo);
            Assert.True(await Agents(ctx, t).DeleteAsync(id, Guid.Empty));
        }
        await using var check = _fixture.CreateContext(t);
        var after = await check.WorkflowNodeAgents.AsNoTracking().SingleAsync(a => a.Id == nodeAgentId);
        Assert.Null(after.ColmenaClientId);
        Assert.Null(after.ColmenaSessionKey);
    }

    // ---- Apoyo ----

    private async Task<string> DeleteErrorAsync(Guid tenantId, Guid clientId)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        return (await Assert.ThrowsAsync<InvalidOperationException>(() => Agents(ctx, tenantId).DeleteAsync(clientId, Guid.Empty))).Message;
    }

    private static AgentClientService Agents(EcorexDbContext ctx, Guid tenantId) => new(ctx, new TestTenant(tenantId), new PlainProtector());

    private DataImportConfigService Config(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenant(tenantId), new PlainProtector(), Agents(ctx, tenantId), _fixture.CreateFactory(tenantId));

    private async Task<Guid> SeedTenantAsync()
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = "Historial", TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task<(Guid Id, string ClientId)> SeedClientAsync(Guid tenantId, bool activo = true)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var (client, _) = await Agents(ctx, tenantId).SaveAsync(new SaveAgentClientRequest(null, "Bodega", null, activo), Guid.Empty);
        return (client.Id, client.ClientId);
    }

    private async Task<Guid> SeedProcessAsync(Guid tenantId, Guid? clientId)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var model = new DataModel { TenantId = tenantId, Name = "Ventas" };
        var process = new ImportProcess { TenantId = tenantId, ModelId = model.Id, Name = "Cargue diario", ClientId = clientId };
        ctx.AddRange(model, process);
        await ctx.SaveChangesAsync();
        return process.Id;
    }

    private sealed class PlainProtector : ISecretProtector
    {
        public string Protect(string plaintext) => plaintext;
        public string Unprotect(string ciphertext) => ciphertext;
    }

    private sealed class TestTenant(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class ImportRunHistoryAndAgentDeleteTests_Postgres(PostgresTenantIsolationFixture fixture)
    : ImportRunHistoryAndAgentDeleteTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class ImportRunHistoryAndAgentDeleteTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : ImportRunHistoryAndAgentDeleteTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
