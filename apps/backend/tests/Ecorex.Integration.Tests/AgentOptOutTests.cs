using System.Reflection;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Retiro por WhatsApp (BAJA) contra BD real: la ingesta bloquea el numero sin tenant ambiente (como el webhook), solo
/// si al contacto se le ofrecio la baja, y el agente la confirma una sola vez sin llamar al modelo.
/// </summary>
public abstract class AgentOptOutTestsBase
{
    private const string Phone = "573001234567";
    private readonly TenantIsolationDbFixture _fixture;

    protected AgentOptOutTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Baja_bloquea_el_numero_y_se_confirma_una_sola_vez()
    {
        var s = await SeedAsync(reactivacion: true, outbound: null);
        await IngestAsync(s, "BAJA");

        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var row = await ctx.TenantBlockedNumbers.SingleAsync();
            Assert.Equal(Phone, row.Phone);
            Assert.Equal(AgentOptOut.BlockNote, row.Note);
        }

        var chat = NewChat(out var sent);
        await RunAgentAsync(s, chat);
        await RunAgentAsync(s, chat);   // el barrido de respaldo no la repite
        Assert.Equal(new[] { AgentOptOut.ConfirmationText }, sent);

        // Lo que escriba despues ya no recibe respuesta automatica, y otra BAJA no duplica la fila.
        await IngestAsync(s, "hola, sigo aqui");
        await RunAgentAsync(s, chat);
        Assert.Single(sent);
        await IngestAsync(s, "baja");
        await using var check = _fixture.CreateContext(s.TenantId);
        Assert.Equal(1, await check.TenantBlockedNumbers.CountAsync());
    }

    [Fact]
    public async Task Sin_reactivacion_solo_cuenta_si_el_agente_ofrecio_la_baja()
    {
        var ofrecida = await SeedAsync(reactivacion: false, outbound: "Si no deseas mas mensajes, responde BAJA.");
        await IngestAsync(ofrecida, "Baja, gracias");
        var prioridad = await SeedAsync(reactivacion: false, outbound: "Elige la prioridad: alta, media o baja");
        await IngestAsync(prioridad, "Baja");

        await using (var a = _fixture.CreateContext(ofrecida.TenantId)) { Assert.Equal(1, await a.TenantBlockedNumbers.CountAsync()); }
        await using (var b = _fixture.CreateContext(prioridad.TenantId)) { Assert.Equal(0, await b.TenantBlockedNumbers.CountAsync()); }
    }

    /// <summary>
    /// Responder BAJA a una campana cuenta aunque la linea no tenga agente: bloquea, confirma una vez y no deja
    /// bitacora de agente. El telefono del directorio viene con formato.
    /// </summary>
    [Fact]
    public async Task Baja_a_una_campana_en_una_linea_sin_agente_bloquea_y_confirma()
    {
        var s = await SeedAsync(reactivacion: false, outbound: null, conAgente: false);
        await SeedCampaignAsync(s.TenantId, "+57 300 123 4567", ContactWorkflowRunStatus.Sent, diasAtras: 2);
        await IngestAsync(s, "BAJA");

        var chat = NewChat(out var sent);
        await RunAgentAsync(s, chat);
        await RunAgentAsync(s, chat);
        Assert.Equal(new[] { AgentOptOut.ConfirmationText }, sent);

        await IngestAsync(s, "hola");
        await RunAgentAsync(s, chat);
        Assert.Single(sent);

        await using var ctx = _fixture.CreateContext(s.TenantId);
        Assert.Equal(AgentOptOut.BlockNote, (await ctx.TenantBlockedNumbers.SingleAsync()).Note);
        Assert.Equal(0, await ctx.AiAgentRunLogs.CountAsync());
    }

    /// <summary>No cuenta si la campana no salio, es vieja, fue a otro numero o es de otro tenant.</summary>
    [Fact]
    public async Task Baja_sin_campana_recibida_no_bloquea()
    {
        var s = await SeedAsync(reactivacion: false, outbound: null, conAgente: false);
        await SeedCampaignAsync(s.TenantId, "3001234567", ContactWorkflowRunStatus.Skipped, diasAtras: 1);
        await SeedCampaignAsync(s.TenantId, "3001234567", ContactWorkflowRunStatus.Sent, AgentOptOut.CampaignDays + 1);
        await SeedCampaignAsync(s.TenantId, "3007654321", ContactWorkflowRunStatus.Sent, diasAtras: 1);
        var otro = await SeedAsync(reactivacion: false, outbound: null, conAgente: false);
        await SeedCampaignAsync(otro.TenantId, "3001234567", ContactWorkflowRunStatus.Sent, diasAtras: 1);

        await IngestAsync(s, "BAJA");
        var chat = NewChat(out var sent);
        await RunAgentAsync(s, chat);

        Assert.Empty(sent);
        await using var ctx = _fixture.CreateContext(s.TenantId);
        Assert.Equal(0, await ctx.TenantBlockedNumbers.CountAsync());
    }

    [Fact]
    public async Task Un_mensaje_normal_no_bloquea()
    {
        var s = await SeedAsync(reactivacion: true, outbound: null);
        await IngestAsync(s, "Necesito un equipo de baja tension");
        await using var ctx = _fixture.CreateContext(s.TenantId);
        Assert.Equal(0, await ctx.TenantBlockedNumbers.CountAsync());
    }

    /// <summary>
    /// La reactivacion solo rescata a quien no llego a tarea ni lead. El lead guarda el telefono con formato y sin
    /// conversacion: recorre todas las consultas de la regla. Conector en null: si intentara enviar, la prueba revienta.
    /// </summary>
    [Fact]
    public async Task Reactivacion_no_escribe_a_quien_ya_tiene_lead()
    {
        var s = await SeedAsync(reactivacion: true, outbound: "Hola");
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var conv = await ctx.Conversations.SingleAsync();
        ctx.Messages.Add(new Message
        {
            TenantId = s.TenantId,
            ConversationId = conv.Id,
            Direction = MessageDirection.Inbound,
            Body = "Quiero cotizar",
            MessageType = "text",
            SentAt = DateTimeOffset.UtcNow.AddHours(-5)
        });
        var stage = new PipelineStage { TenantId = s.TenantId, Name = "LEAD" };
        ctx.PipelineStages.Add(stage);
        ctx.Leads.Add(new Lead { TenantId = s.TenantId, ContactName = "Cliente", ContactPhone = "+57 300 123 4567", StageId = stage.Id });
        await ctx.SaveChangesAsync();

        var svc = new AgentReactivacionService(ctx, null!, null!, null!, TimeProvider.System);
        Assert.Equal(0, await svc.RunTenantAsync());
        Assert.Equal(0, conv.ReactivacionUltimoPaso);
    }

    private sealed record Seed(Guid TenantId, Guid LineId);

    private async Task SeedCampaignAsync(Guid tenantId, string telefono, ContactWorkflowRunStatus status, int diasAtras)
    {
        await using var c = _fixture.CreateContext(tenantId);
        var filtro = new TerceroFiltro { TenantId = tenantId, Nombre = "F" + Guid.NewGuid().ToString("N"), CriteriosJson = "[]" };
        var tercero = new Tercero { TenantId = tenantId, Nombre = "Cliente", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = telefono };
        var wf = new ContactWorkflow { TenantId = tenantId, TerceroFiltroId = filtro.Id, Nombre = "Campana" };
        var step = new ContactWorkflowStep { TenantId = tenantId, ContactWorkflowId = wf.Id, StepType = ContactWorkflowStepType.WhatsApp, Label = "WhatsApp" };
        var at = DateTimeOffset.UtcNow.AddDays(-diasAtras);
        c.TerceroFiltros.Add(filtro);
        c.Terceros.Add(tercero);
        c.ContactWorkflows.Add(wf);
        c.ContactWorkflowSteps.Add(step);
        c.ContactWorkflowRuns.Add(new ContactWorkflowRun
        {
            TenantId = tenantId,
            ContactWorkflowStepId = step.Id,
            ContactWorkflowScheduleId = Guid.CreateVersion7(),
            TerceroId = tercero.Id,
            WindowDate = DateOnly.FromDateTime(at.UtcDateTime),
            DispatchedAtUtc = at,
            Status = status,
            Channel = "whatsapp"
        });
        await c.SaveChangesAsync();
    }

    private async Task<Seed> SeedAsync(bool reactivacion, string? outbound, bool conAgente = true)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Baja " + tenantId.ToString("N")[..8] });
            await ctx.SaveChangesAsync();
        }
        await using var c = _fixture.CreateContext(tenantId);
        var line = new WhatsAppLine { TenantId = tenantId, InstanceName = "baja-" + tenantId.ToString("N"), Status = WhatsAppLineStatus.Connected };
        var agent = new AiAgent
        {
            TenantId = tenantId,
            Name = "Ana",
            IsActive = true,
            ReactivacionJson = reactivacion
                ? new AgentReactivacionConfig(true, new[] { new AgentReactivacionPaso(4, "Seguimos?") }).Serialize()
                : null
        };
        c.WhatsAppLines.Add(line);
        if (conAgente)
        {
            c.AiAgents.Add(agent);
            c.AiAgentLineBindings.Add(new AiAgentLineBinding { TenantId = tenantId, AgentId = agent.Id, WhatsAppLineId = line.Id, IsConnected = true });
        }
        if (outbound is not null)
        {
            var conv = new Conversation { TenantId = tenantId, ContactPhone = Phone, WhatsAppLineId = line.Id, LastMessageAt = DateTimeOffset.UtcNow };
            c.Conversations.Add(conv);
            c.Messages.Add(new Message
            {
                TenantId = tenantId,
                ConversationId = conv.Id,
                Direction = MessageDirection.Outbound,
                Body = outbound,
                MessageType = "text",
                SentAt = DateTimeOffset.UtcNow.AddMinutes(-5)
            });
        }
        await c.SaveChangesAsync();
        return new Seed(tenantId, line.Id);
    }

    private async Task IngestAsync(Seed s, string body)
    {
        await using var ctx = _fixture.CreateContext(tenantId: null);   // el webhook no tiene tenant ambiente
        var svc = new ChatIngestService(ctx, null!, new NoOpChatBroadcaster(), new NoOpAgentReplyQueue(), TimeProvider.System);
        var result = await svc.IngestTrustedAsync(s.TenantId, new IngestMessageRequest(
            Phone, "Cliente", "in-" + Guid.NewGuid().ToString("N"), body, "text", DateTimeOffset.UtcNow, s.LineId));
        Assert.Equal(ChatIngestResult.Accepted, result);
    }

    // Inferencia, medios y conector en null: si el agente intentara llamar al modelo, la prueba revienta.
    private async Task RunAgentAsync(Seed s, IChatService chat)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var conv = await ctx.Conversations.AsNoTracking().SingleAsync();
        await new AgentConversationService(ctx, null!, chat, null!, null!).RunAsync(conv.Id);
    }

    private static IChatService NewChat(out List<string> sent)
    {
        var chat = DispatchProxy.Create<IChatService, RecordingChat>();
        sent = ((RecordingChat)(object)chat).Sent;
        return chat;
    }

    /// <summary>Doble de IChatService que solo admite el envio de texto por la linea.</summary>
    public class RecordingChat : DispatchProxy
    {
        public List<string> Sent { get; } = new();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IChatService.SendViaLineAsync)) { throw new NotSupportedException(targetMethod?.Name); }
            Sent.Add((string)args![2]!);
            return Task.FromResult(new ChatSendResult(true, null, null));
        }
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class AgentOptOutTests_Postgres(PostgresTenantIsolationFixture fixture)
    : AgentOptOutTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class AgentOptOutTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : AgentOptOutTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
