using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Matriz dual del verbo CONVERTIR_A_FORMULARIO con siembra de grilla (seedGrid): Registro Lead (origen NO
/// transaccional, campos sueltos) -> Contacto Cliente (destino transaccional por Secuencia con grilla
/// 'personas'). (a) Lead dentro de una tarea: el contacto queda anclado a ESA tarea, numerado, con el mapeo,
/// el default '@usuario.nombre' y UNA fila de persona sembrada desde los campos del lead; repetir la conversion
/// reabre el mismo registro sin duplicar la fila. (b) Lead suelto: el contacto nace sin anclaje; un lead sin
/// los datos de la persona no siembra fila.
/// </summary>
public abstract class ConvertirAFormularioSeedGridTestsBase
{
    private const string Params = """
        {
          "targetCode": "__TARGET__",
          "mapping": { "empresa": "nombre_cliente", "telefono": "telefono", "email": "correo", "necesidad": "observaciones" },
          "defaults": { "asesor": "@usuario.nombre" },
          "seedGrid": { "personas": [ { "nombre_persona": "{nombre}", "area_cargo": "{area}", "medio_contacto": "telefono", "descripcion": "{necesidad}" } ] }
        }
        """;

    private readonly TenantIsolationDbFixture _fixture;

    protected ConvertirAFormularioSeedGridTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task LeadEnTarea_CreaContactoAnclado_ConPersonaSembrada_SinDuplicarAlRepetir()
    {
        var seed = await SeedTenantAsync("Lead a contacto A");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var responses = BuildResponseService(ctx, seed);
        var (leadDefId, contactoCode) = await SeedFormsAsync(ctx, seed);
        var taskId = await SeedTaskAsync(ctx, seed, "T00500");

        var lead = await responses.CreateTaskFormAsync(taskId, leadDefId);
        Assert.True(lead.IsOk, lead.Error);
        await FillLeadAsync(responses, lead.Value!.ResponseId, seed, nombre: "Laura Gomez");

        var verb = new ConvertirAFormularioVerb(ctx, responses);
        var first = await verb.ExecuteAsync(Context(seed, lead.Value.ResponseId, contactoCode), CancellationToken.None);
        Assert.True(first.Success, first.Message);
        var newId = Guid.Parse(Assert.Single(first.ActionList, a => a.Kind == RuleActionKind.OpenForm).Value!);

        var contacto = await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == newId);
        Assert.Equal("T00500-1", contacto.Reference); // misma tarea del lead (ordinal propio del destino)
        Assert.False(string.IsNullOrWhiteSpace(contacto.RecordNumber)); // transaccional por Secuencia: nace numerado
        Assert.Equal(lead.Value.ResponseId, contacto.DerivedFromResponseId);

        var data = (await responses.GetAsync(newId))!.Data;
        Assert.Equal("Aceros del Valle", data["nombre_cliente"].Value);
        Assert.Equal("3001234567", data["telefono"].Value);
        Assert.Equal("compras@aceros.test", data["correo"].Value);
        Assert.Equal("Cotizar 20 vigas", data["observaciones"].Value);
        Assert.Equal("Asesor Prueba", data["asesor"].Value);

        var persona = Assert.Single(FormFieldValidator.ParseGridRows(data["personas"].Value));
        Assert.Equal("Laura Gomez", persona["nombre_persona"]);
        Assert.Equal("Compras", persona["area_cargo"]);
        Assert.Equal("telefono", persona["medio_contacto"]);
        Assert.Equal("Cotizar 20 vigas", persona["descripcion"]);
        Assert.False(string.IsNullOrEmpty(persona.GetValueOrDefault(FormSignatureService.RowIdKey)));

        // Repetir el boton: reabre el MISMO contacto y no siembra otra persona.
        var again = await verb.ExecuteAsync(Context(seed, lead.Value.ResponseId, contactoCode), CancellationToken.None);
        Assert.True(again.Success, again.Message);
        Assert.Equal(newId.ToString(), Assert.Single(again.ActionList, a => a.Kind == RuleActionKind.OpenForm).Value);
        var dataAgain = (await responses.GetAsync(newId))!.Data;
        Assert.Single(FormFieldValidator.ParseGridRows(dataAgain["personas"].Value));
        Assert.Equal(1, await ctx.FormResponses.CountAsync(r => r.DerivedFromResponseId == lead.Value.ResponseId));
    }

    [Fact]
    public async Task LeadSuelto_SinDatosDePersona_CreaContactoSinAnclaje_YSinFila()
    {
        var seed = await SeedTenantAsync("Lead a contacto B");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var responses = BuildResponseService(ctx, seed);
        var (leadDefId, contactoCode) = await SeedFormsAsync(ctx, seed);

        var draft = await responses.GetOrCreateDraftAsync(leadDefId, reference: null);
        Assert.True(draft.IsOk, draft.Error);
        await FillLeadAsync(responses, draft.Value!.Id, seed, nombre: null, area: null, necesidad: null);

        var verb = new ConvertirAFormularioVerb(ctx, responses);
        var result = await verb.ExecuteAsync(Context(seed, draft.Value.Id, contactoCode), CancellationToken.None);
        Assert.True(result.Success, result.Message);
        var newId = Guid.Parse(Assert.Single(result.ActionList, a => a.Kind == RuleActionKind.OpenForm).Value!);

        var contacto = await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == newId);
        Assert.Null(contacto.Reference);
        var data = (await responses.GetAsync(newId))!.Data;
        Assert.Equal("Aceros del Valle", data["nombre_cliente"].Value);
        Assert.False(data.TryGetValue("personas", out var personas)
            && FormFieldValidator.ParseGridRows(personas.Value).Count > 0);
    }

    // ---- Helpers ----

    private static RuleContext Context(SeedData seed, Guid responseId, string targetCode)
    {
        using var doc = JsonDocument.Parse(Params.Replace("__TARGET__", targetCode));
        var p = doc.RootElement.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone(), StringComparer.Ordinal);
        return new RuleContext
        {
            TenantId = seed.TenantId,
            RuleId = Guid.NewGuid(),
            TriggerKind = RuleTriggerKind.FormField,
            Params = p,
            FormResponseId = responseId,
            ExecutedByTenantUserId = seed.TenantUserId
        };
    }

    private static async Task FillLeadAsync(FormResponseService responses, Guid responseId, SeedData seed,
        string? nombre, string? area = "Compras", string? necesidad = "Cotizar 20 vigas")
    {
        var data = new Dictionary<string, FormFieldValue>(StringComparer.Ordinal)
        {
            ["empresa"] = new FormFieldValue("Aceros del Valle", "Text"),
            ["telefono"] = new FormFieldValue("3001234567", "Text"),
            ["email"] = new FormFieldValue("compras@aceros.test", "Text"),
        };
        if (nombre is not null) { data["nombre"] = new FormFieldValue(nombre, "Text"); }
        if (area is not null) { data["area"] = new FormFieldValue(area, "Text"); }
        if (necesidad is not null) { data["necesidad"] = new FormFieldValue(necesidad, "Text"); }
        var saved = await responses.SaveAsync(responseId, data, submit: false, seed.TenantUserId);
        Assert.True(saved.IsOk, saved.Error);
    }

    private static WorkflowEngine BuildEngine(EcorexDbContext ctx, SeedData seed)
        => new(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId),
            new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());

    private FormResponseService BuildResponseService(EcorexDbContext ctx, SeedData seed)
    {
        var tenant = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        return new(ctx, BuildEngine(ctx, seed), new SequenceService(ctx, tenant), tenant, new NoOpFormRecordBroadcaster(),
            new Ecorex.Application.Forms.Lookups.FormLookupService(
                System.Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()),
            new NoOpRulesEngine(),
            dbFactory: _fixture.CreateFactory(seed.TenantId));
    }

    /// <summary>Registro Lead (campos sueltos) y Contacto Cliente (transaccional por Secuencia, grilla personas).</summary>
    private static async Task<(Guid LeadDefId, string ContactoCode)> SeedFormsAsync(EcorexDbContext ctx, SeedData seed)
    {
        var tenant = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var definitions = new FormDefinitionService(ctx, tenant,
            new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenant), new SequenceService(ctx, tenant));
        var suffix = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();

        var lead = (await definitions.CreateAsync(new CreateFormDefinitionRequest("LEAD" + suffix, "Registro Lead"))).Value!;
        var lc = (await definitions.AddContainerAsync(lead.Id, new SaveFormContainerRequest("Lead"))).Value!;
        foreach (var code in new[] { "nombre", "empresa", "telefono", "email", "area", "necesidad" })
        {
            Assert.True((await definitions.AddQuestionAsync(lead.Id, new SaveFormQuestionRequest(
                lc.Id, code, code, FormControlType.Text))).IsOk);
        }
        Assert.True((await definitions.ActivateAsync(lead.Id)).IsOk);

        var contactoCode = "CON" + suffix;
        var con = (await definitions.CreateAsync(new CreateFormDefinitionRequest(contactoCode, "Contacto Cliente"))).Value!;
        var cc = (await definitions.AddContainerAsync(con.Id, new SaveFormContainerRequest("Contacto"))).Value!;
        foreach (var code in new[] { "asesor", "nombre_cliente", "telefono", "correo", "observaciones" })
        {
            Assert.True((await definitions.AddQuestionAsync(con.Id, new SaveFormQuestionRequest(
                cc.Id, code, code, FormControlType.Text))).IsOk);
        }
        const string cols = """[{"id":"nombre_persona","label":"Nombre"},{"id":"area_cargo","label":"Area / cargo"},{"id":"medio_contacto","label":"Medio"},{"id":"descripcion","label":"Descripcion"}]""";
        var grid = await definitions.AddQuestionAsync(con.Id, new SaveFormQuestionRequest(
            cc.Id, "personas", "Personas", FormControlType.GridDetail, OptionsJson: cols));
        Assert.True(grid.IsOk, grid.Error);
        Assert.True((await definitions.ActivateAsync(con.Id)).IsOk);

        var conEntity = await ctx.FormDefinitions.SingleAsync(d => d.Id == con.Id);
        conEntity.IsTransactional = true;
        conEntity.IdentityMode = FormIdentityMode.Sequence;
        await ctx.SaveChangesAsync();
        return (lead.Id, contactoCode);
    }

    private static async Task<Guid> SeedTaskAsync(EcorexDbContext ctx, SeedData seed, string number)
    {
        var task = new TaskItem
        {
            TenantId = seed.TenantId,
            Number = number,
            Title = "Lead " + number,
            Status = TaskItemStatus.Active
        };
        ctx.TaskItems.Add(task);
        await ctx.SaveChangesAsync();
        return task.Id;
    }

    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }

        Guid tenantUserId, platformUserId;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var platformUser = new PlatformUser
            {
                Email = $"asesor-{tenantId:N}@lead.test",
                DisplayName = "Asesor Prueba",
                EmailVerified = true,
                Status = PlatformUserStatus.Active
            };
            ctx.PlatformUsers.Add(platformUser);
            var tenantUser = new TenantUser
            {
                TenantId = tenantId,
                PlatformUserId = platformUser.Id,
                Email = platformUser.Email
            };
            ctx.TenantUsers.Add(tenantUser);
            await ctx.SaveChangesAsync();
            tenantUserId = tenantUser.Id;
            platformUserId = platformUser.Id;
        }
        return new SeedData(tenantId, tenantUserId, platformUserId);
    }

    private sealed record SeedData(Guid TenantId, Guid TenantUserId, Guid PlatformUserId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class ConvertirAFormularioSeedGridTests_Postgres
    : ConvertirAFormularioSeedGridTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ConvertirAFormularioSeedGridTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class ConvertirAFormularioSeedGridTests_SqlServer
    : ConvertirAFormularioSeedGridTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ConvertirAFormularioSeedGridTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
