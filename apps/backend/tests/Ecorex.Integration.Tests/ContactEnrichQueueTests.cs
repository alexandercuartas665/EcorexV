extern alias superadmin;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Scraping;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using superadmin::Ecorex.SuperAdmin.Agents;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Paso "Completar datos" (ADR-0230) en matriz dual PostgreSQL / SQL Server: la cola toma el run Pending, la Colmena
/// (simulada) devuelve la ficha de Maps, el servidor lee el sitio (simulado) y el tercero queda con SOLO los campos
/// vacios completados + nota en bitacora + run Sent con el resumen. Tambien: ficha de OTRA empresa no escribe nada y
/// una busqueda colgada pasa a Failed.
/// </summary>
public abstract class ContactEnrichQueueTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ContactEnrichQueueTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Completa_solo_lo_vacio_deja_nota_y_cierra_el_run()
    {
        var seed = await SeedAsync("Clinica Dental Sonrisa SAS", telefono: null, email: null,
            fichas: @"{""base"":{""sitio_web"":""https://sonrisadental.com.co/""}}");
        var orchestrator = new FakeOrchestrator(new Dictionary<string, string?>
        {
            ["nombre"] = "Clinica Dental Sonrisa",
            ["telefono"] = "+57 601 744 2020",
            ["sitio_web"] = "https://otraweb.com.co/",
            ["correo"] = ""
        });
        var fetcher = new FakeFetcher(new Dictionary<string, string>
        {
            ["https://sonrisadental.com.co/"] = "<html><body>Escribenos a citas@sonrisadental.com.co o soporte@gmail.com</body></html>"
        });

        var done = await ProcessAsync(seed.TenantId, orchestrator, fetcher, DateTimeOffset.UtcNow);

        Assert.Equal(1, done);
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var t = await ctx.Terceros.SingleAsync(x => x.Id == seed.TerceroId);
        Assert.Equal("6017442020", t.Telefono);
        Assert.Equal("citas@sonrisadental.com.co", t.Email);           // el del dominio propio primero
        Assert.Contains("sonrisadental.com.co", t.FichasJson);          // el sitio guardado no se pisa
        Assert.DoesNotContain("otraweb.com.co", t.FichasJson);

        var nota = await ctx.TerceroNotas.SingleAsync(n => n.TerceroId == seed.TerceroId);
        Assert.Equal(TerceroContactEnricher.Autor, nota.Autor);
        Assert.Contains("6017442020", nota.Texto);

        var run = await ctx.ContactWorkflowRuns.SingleAsync(r => r.Id == seed.RunId);
        Assert.Equal(ContactWorkflowRunStatus.Sent, run.Status);
        Assert.Contains("Telefono 6017442020 (Google Maps)", run.ExternalRef);
        Assert.Contains("Correo citas@sonrisadental.com.co (sitio web)", run.ExternalRef);
        Assert.Null(run.Error);
        Assert.Equal(seed.ClientId, orchestrator.Last!.ClientId);
    }

    [Fact]
    public async Task Ficha_de_otra_empresa_no_escribe_y_no_pisa_datos_existentes()
    {
        var seed = await SeedAsync("Ferreteria El Tornillo", telefono: "3001112233", email: null, fichas: null);
        var orchestrator = new FakeOrchestrator(new Dictionary<string, string?>
        {
            ["nombre"] = "Tuercas y Pernos del Norte",
            ["telefono"] = "6015550000",
            ["correo"] = "ventas@tuercas.com.co"
        });

        await ProcessAsync(seed.TenantId, orchestrator, new FakeFetcher(new()), DateTimeOffset.UtcNow);

        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var t = await ctx.Terceros.SingleAsync(x => x.Id == seed.TerceroId);
        Assert.Equal("3001112233", t.Telefono);
        Assert.Null(t.Email);
        Assert.False(await ctx.TerceroNotas.AnyAsync(n => n.TerceroId == seed.TerceroId));
        var run = await ctx.ContactWorkflowRuns.SingleAsync(r => r.Id == seed.RunId);
        Assert.Equal(ContactWorkflowRunStatus.NoData, run.Status);
        Assert.Contains("no coincide", run.ExternalRef);
    }

    [Fact]
    public async Task Empresa_sin_ficha_queda_Sin_datos_y_no_Fallo()
    {
        // El agente leyo Maps bien pero no habia ficha: termina sin filas (Ok=false) y CONCLUYENTE.
        var seed = await SeedAsync("Taller Los Pinos", telefono: null, email: null, fichas: null);
        var sinFicha = new FakeOrchestrator(row: null, ok: false, error: "termino sin guardar filas", conclusive: true);

        await ProcessAsync(seed.TenantId, sinFicha, new FakeFetcher(new()), DateTimeOffset.UtcNow);

        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var run = await ctx.ContactWorkflowRuns.SingleAsync(r => r.Id == seed.RunId);
        Assert.Equal(ContactWorkflowRunStatus.NoData, run.Status);
        Assert.Contains("No se encontro la ficha", run.ExternalRef);
        Assert.Null(run.Error);
    }

    [Fact]
    public async Task Colmena_caida_sin_datos_deja_Failed_y_busqueda_colgada_pasa_a_Failed()
    {
        var seed = await SeedAsync("Optica Vision Clara", telefono: null, email: null, fichas: null);
        var caida = new FakeOrchestrator(row: null, ok: false, error: "Colmena no conectada");

        await ProcessAsync(seed.TenantId, caida, new FakeFetcher(new()), DateTimeOffset.UtcNow);

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var run = await ctx.ContactWorkflowRuns.SingleAsync(r => r.Id == seed.RunId);
            Assert.Equal(ContactWorkflowRunStatus.Failed, run.Status);
            Assert.Contains("Colmena no conectada", run.Error);

            // Simula una busqueda que quedo en curso hace 20 min (reinicio del proceso a mitad).
            run.Status = ContactWorkflowRunStatus.Processing;
            run.DispatchedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-20);
            run.Error = null;
            await ctx.SaveChangesAsync();
        }

        var done = await ProcessAsync(seed.TenantId, caida, new FakeFetcher(new()), DateTimeOffset.UtcNow);
        Assert.Equal(0, done);
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var run = await ctx.ContactWorkflowRuns.SingleAsync(r => r.Id == seed.RunId);
            Assert.Equal(ContactWorkflowRunStatus.Failed, run.Status);
            Assert.Contains("interrump", run.Error);
        }
    }

    private async Task<int> ProcessAsync(Guid tenantId, IAiStepOrchestrator orchestrator, IScrapeFetcher fetcher, DateTimeOffset now)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var tenant = new TestTenantContext(tenantId);
        var enricher = new TerceroContactEnricher(ctx, tenant, orchestrator, fetcher, NullLogger<TerceroContactEnricher>.Instance);
        var processor = new ContactEnrichQueueProcessor(ctx, enricher, NullLogger<ContactEnrichQueueProcessor>.Instance);
        return await processor.ProcessTenantAsync(now, maxItems: 5);
    }

    private async Task<Seed> SeedAsync(string nombre, string? telefono, string? email, string? fichas)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Completar " + nombre });
            // AiProviderConfig es GLOBAL con Provider unico: se reutiliza si otra prueba ya lo creo.
            if (!await ctx.AiProviderConfigs.AnyAsync(c => c.Provider == AiProvider.DeepSeek))
            {
                ctx.AiProviderConfigs.Add(new AiProviderConfig { Provider = AiProvider.DeepSeek, IsEnabled = true, Model = "deepseek-v4-flash" });
            }
            else
            {
                foreach (var c in await ctx.AiProviderConfigs.Where(c => c.Provider == AiProvider.DeepSeek).ToListAsync())
                {
                    c.IsEnabled = true;
                }
            }
            await ctx.SaveChangesAsync();
        }

        var clientId = "cli_" + Guid.NewGuid().ToString("N")[..12];
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var agent = new AiAgent { TenantId = tenantId, Name = "Clasificador DeepSeek", Provider = AiProvider.DeepSeek, IsActive = true };
            ctx.AiAgents.Add(agent);
            var tercero = new Tercero
            {
                TenantId = tenantId,
                Nombre = nombre,
                Tipo = TerceroTipo.Empresa,
                Estado = TerceroEstado.Activo,
                Ciudad = "Bogota",
                Telefono = telefono,
                Email = email,
                FichasJson = fichas
            };
            ctx.Terceros.Add(tercero);
            var filtro = new TerceroFiltro { TenantId = tenantId, Nombre = "Empresas sin datos", CriteriosJson = "[]" };
            ctx.TerceroFiltros.Add(filtro);
            var wf = new ContactWorkflow { TenantId = tenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
            ctx.ContactWorkflows.Add(wf);
            var step = new ContactWorkflowStep
            {
                TenantId = tenantId,
                ContactWorkflowId = wf.Id,
                StepType = ContactWorkflowStepType.CompletarDatos,
                Label = "Completar datos",
                Orden = 0,
                ParamsJson = JsonSerializer.Serialize(new ContactWorkflowEnrichParams(clientId, agent.Id),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
            };
            ctx.ContactWorkflowSteps.Add(step);
            var schedule = new ContactWorkflowSchedule { TenantId = tenantId, ContactWorkflowStepId = step.Id, ActiveDays = "1,2,3,4,5,6,7" };
            ctx.ContactWorkflowSchedules.Add(schedule);
            var run = new ContactWorkflowRun
            {
                TenantId = tenantId,
                ContactWorkflowStepId = step.Id,
                ContactWorkflowScheduleId = schedule.Id,
                TerceroId = tercero.Id,
                WindowDate = DateOnly.FromDateTime(DateTime.UtcNow),
                DispatchedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1),
                Status = ContactWorkflowRunStatus.Pending,
                Channel = ContactEnrichChannel.Name
            };
            ctx.ContactWorkflowRuns.Add(run);
            await ctx.SaveChangesAsync();
            return new Seed(tenantId, tercero.Id, run.Id, clientId);
        }
    }

    private sealed record Seed(Guid TenantId, Guid TerceroId, Guid RunId, string ClientId);

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }

    /// <summary>Colmena + IA simuladas: entregan la fila al sumidero como lo haria 'guardar_filas'.</summary>
    private sealed class FakeOrchestrator(Dictionary<string, string?>? row, bool ok = true, string? error = null, bool conclusive = false) : IAiStepOrchestrator
    {
        public AiStepContext? Last { get; private set; }

        public async Task<AiStepOutcome> RunAsync(AiStepContext ctx, CancellationToken ct = default)
        {
            Last = ctx;
            if (row is not null && ctx.SinkOverride is not null)
            {
                await ctx.SinkOverride.IngestAsync(Guid.Empty, ctx.TenantId, null, new[] { (IReadOnlyDictionary<string, string?>)row }, ct);
            }
            return new AiStepOutcome(ok, 0, row is null ? 0 : 1, 0, error, 1, conclusive);
        }
    }

    private sealed class FakeFetcher(Dictionary<string, string> pages) : IScrapeFetcher
    {
        public Task<ScrapeFetchResult> FetchAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(pages.TryGetValue(url, out var body) ? ScrapeFetchResult.Success(body) : ScrapeFetchResult.Fail("404"));
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class ContactEnrichQueueTests_Postgres
    : ContactEnrichQueueTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ContactEnrichQueueTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class ContactEnrichQueueTests_SqlServer
    : ContactEnrichQueueTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ContactEnrichQueueTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
