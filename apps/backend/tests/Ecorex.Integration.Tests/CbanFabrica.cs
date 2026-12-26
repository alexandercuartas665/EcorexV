using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>ADR-0263: arma los servicios de la conciliacion bancaria con el tablero de verdad y una IA de mentira.</summary>
internal static class CbanFabrica
{
    public static (TaskItemService Tareas, CbanTareasService Cban) Tareas(PostgresTenantIsolationFixture fx, EcorexDbContext ctx, ITenantContext t, TimeProvider reloj)
    {
        var engine = new WorkflowEngine(ctx, t, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        var tareas = new TaskItemService(ctx, t, new SequenceService(ctx, t), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
        var tableros = new ActivityBoardService(ctx, t, new SequenceService(ctx, t), tareas, new AuditWriter(ctx), new NodeAssigneeResolver(ctx), fx.CreateFactory(t.TenantId));
        return (tareas, new CbanTareasService(ctx, t, reloj, tareas, tableros, NullLogger<CbanTareasService>.Instance));
    }

    /// <summary>Tablero con columna final, su concepto y el agente que lee los PDF, ya elegidos en la configuracion.</summary>
    public static async Task ConfigurarAsync(PostgresTenantIsolationFixture fx, Guid t, ITenantContext quien, TimeProvider reloj)
    {
        await using var ctx = fx.CreateContext(t);
        var b = new TaskBoard { TenantId = t, Name = "Contabilidad", Kind = TaskBoardKind.Activities, CloseReasonsJson = "[\"No aplica\",\"Resuelto\"]" };
        var k = new ActividadCategoria { TenantId = t, Codigo = "CTB", Nombre = "Contabilidad" };
        var s = new ActividadSubcategoria { TenantId = t, CategoriaId = k.Id, Codigo = "CTB-1", Nombre = "Conciliacion", TaskBoardId = b.Id };
        var a = new AiAgent { TenantId = t, Name = "Lector", Provider = AiProvider.Claude, IsActive = true };
        ctx.AddRange(b, k, s, a, new TaskBoardColumn { TenantId = t, BoardId = b.Id, Name = "Por hacer", SortOrder = 0 }, new TaskBoardColumn { TenantId = t, BoardId = b.Id, Name = "Hecho", SortOrder = 1, IsDone = true });
        await ctx.SaveChangesAsync();
        var cfg = new CbanConfigService(ctx, quien, reloj);
        var hoy = await cfg.CargarAsync();
        Assert.Equal(s.Id, Assert.Single(hoy.Conceptos).Id);
        var r = await cfg.GuardarAjustesAsync(hoy.Ajustes with { ConceptoTareasId = s.Id, AgentePdfId = a.Id });
        Assert.True(r.Ok, r.Error);
    }

    /// <summary>El proveedor es de la plataforma, no del tenant: uno por base de pruebas.</summary>
    public static async Task ProveedorAsync(PostgresTenantIsolationFixture fx)
    {
        await using var ctx = fx.CreateContext(null);
        if (await ctx.AiProviderConfigs.AnyAsync(p => p.Provider == AiProvider.Claude)) { return; }
        ctx.AiProviderConfigs.Add(new() { Provider = AiProvider.Claude, ApiKeyEncrypted = "x", Model = "modelo-de-prueba", IsEnabled = true });
        await ctx.SaveChangesAsync();
    }

    public static AiToolCall Movimientos(params object[] ms) => new(Guid.NewGuid().ToString("N"), "agregar_movimientos", JsonSerializer.Serialize(new { movimientos = ms }));
    public static AiToolCall Terminar(string? cuenta, decimal? ini, decimal? fin) => new(Guid.NewGuid().ToString("N"), "terminar", JsonSerializer.Serialize(new { numero_cuenta = cuenta, saldo_inicial = ini, saldo_final = fin }));

    public sealed class Secreto : ISecretProtector { public string Protect(string plaintext) => plaintext; public string Unprotect(string ciphertext) => ciphertext; }

    public sealed class Uso : IAiUsageService
    {
        public List<(string Origen, bool Ok)> Registros { get; } = [];
        public Task RecordAsync(Guid? agentId, AiProvider provider, string model, int inputTokens, int outputTokens, string source, bool success, CancellationToken cancellationToken = default) { Registros.Add((source, success)); return Task.CompletedTask; }
        public Task<AiUsageSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<AiQuotaDto> GetQuotaAsync(CancellationToken cancellationToken = default) => Task.FromResult(new AiQuotaDto(0, 0, false));
    }

    /// <summary>Contesta cada vuelta con las llamadas dadas. Sin vueltas, esta caida.</summary>
    public sealed class Ia(params AiToolCall[][] vueltas) : IAiProviderClient
    {
        private int _n;
        public List<string?> Recibidos { get; } = [];

        public Task<AiCompletion> CompleteWithToolsAsync(AiProvider provider, string apiKey, string? baseUrl, string model, string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken cancellationToken = default)
        {
            Recibidos.Add(messages[^1].Text);
            if (vueltas.Length == 0) { return Task.FromResult(new AiCompletion(false, null, "503", 0, 0, [])); }
            return Task.FromResult(new AiCompletion(true, null, null, 10, 10, _n < vueltas.Length ? vueltas[_n++] : []));
        }

        public Task<AiChatResult> CompleteAsync(AiProvider provider, string apiKey, string? baseUrl, string model, string systemPrompt, IReadOnlyList<AiChatTurn> turns, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<AiChatResult> CompleteVisionAsync(AiProvider provider, string apiKey, string? baseUrl, string model, string systemPrompt, IReadOnlyList<AiVisionPart> content, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
