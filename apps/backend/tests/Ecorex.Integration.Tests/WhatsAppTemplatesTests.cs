using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Tests de integracion del modulo de plantillas HSM de WhatsApp (ADR-0029) en matriz dual
/// PostgreSQL / SQL Server: round-trip de plantilla, unicidad de (Name, Language) por tenant,
/// aislamiento cross-tenant y transicion de estado por Submit (stub, sin integracion real con
/// Meta). Reusa las fixtures de aislamiento dual (Testcontainers).
/// </summary>
public abstract class WhatsAppTemplatesTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected WhatsAppTemplatesTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Template_RoundTrips_WithVariablesAndLine()
    {
        var seed = await SeedTenantAsync("WA Round-Trip");

        var created = await RunAsync(seed, s => s.CreateAsync(new SaveWhatsAppTemplateRequest(
            Name: "Bienvenida Cliente",
            Language: "es",
            Category: WhatsAppTemplateCategory.Utility,
            BodyText: "Hola {{cliente}}, gracias por contactar a {{empresa}}.",
            WhatsAppLineId: seed.LineId,
            FooterText: "Equipo demo",
            Variables: new[]
            {
                new WhatsAppTemplateVariable("cliente", "Juan"),
                new WhatsAppTemplateVariable("empresa", "SKY")
            })));
        Assert.True(created.IsOk, created.Error);

        var dto = created.Value!;
        // El nombre se normaliza al formato tecnico de Meta.
        Assert.Equal("bienvenida_cliente", dto.Name);
        Assert.Equal(WhatsAppTemplateStatus.Draft, dto.Status);
        Assert.Equal(2, dto.Variables.Count);
        Assert.Equal(seed.LineId, dto.WhatsAppLineId);
        Assert.Equal("Linea Test", dto.WhatsAppLineName);

        // Se relee coherente desde la BD.
        var reloaded = await RunAsync(seed, s => s.GetAsync(dto.Id));
        Assert.NotNull(reloaded);
        Assert.Equal("bienvenida_cliente", reloaded!.Name);

        // Update en borrador cambia la categoria.
        var updated = await RunAsync(seed, s => s.UpdateAsync(dto.Id, new SaveWhatsAppTemplateRequest(
            Name: "Bienvenida Cliente",
            Language: "es",
            Category: WhatsAppTemplateCategory.Marketing,
            BodyText: "Hola {{cliente}}.",
            WhatsAppLineId: seed.LineId)));
        Assert.True(updated.IsOk, updated.Error);
        Assert.Equal(WhatsAppTemplateCategory.Marketing, updated.Value!.Category);
    }

    [Fact]
    public async Task NameLanguage_MustBeUniquePerTenant()
    {
        var seed = await SeedTenantAsync("WA Unico");

        var first = await RunAsync(seed, s => s.CreateAsync(Req("promo", "es", seed.LineId)));
        Assert.True(first.IsOk, first.Error);

        // Mismo nombre + idioma -> Conflict.
        var dup = await RunAsync(seed, s => s.CreateAsync(Req("promo", "es", seed.LineId)));
        Assert.Equal(WhatsAppTemplateServiceStatus.Conflict, dup.Status);

        // Mismo nombre pero OTRO idioma coexiste.
        var otherLang = await RunAsync(seed, s => s.CreateAsync(Req("promo", "en_US", seed.LineId)));
        Assert.True(otherLang.IsOk, otherLang.Error);
    }

    [Fact]
    public async Task Submit_TransitionsToSubmitted_AndSetsSubmittedAt()
    {
        var seed = await SeedTenantAsync("WA Submit");

        var created = await RunAsync(seed, s => s.CreateAsync(Req("aviso", "es", seed.LineId)));
        Assert.True(created.IsOk, created.Error);

        var submitted = await RunAsync(seed, s => s.SubmitAsync(created.Value!.Id));
        Assert.True(submitted.IsOk, submitted.Error);
        Assert.Equal(WhatsAppTemplateStatus.Submitted, submitted.Value!.Status);
        Assert.NotNull(submitted.Value.SubmittedAt);

        // Ya sometida no se puede editar ni re-someter.
        var reSubmit = await RunAsync(seed, s => s.SubmitAsync(created.Value.Id));
        Assert.Equal(WhatsAppTemplateServiceStatus.Invalid, reSubmit.Status);

        // SyncStatus consulta YCloud (ADR-0184): una plantilla de linea que no es YCloud no tiene estado en Meta.
        var sync = await RunAsync(seed, s => s.SyncStatusAsync(created.Value.Id));
        Assert.Equal(WhatsAppTemplateServiceStatus.Invalid, sync.Status);
    }

    [Fact]
    public async Task CrossTenant_Templates_AreIsolated()
    {
        var a = await SeedTenantAsync("WA Tenant A");
        var b = await SeedTenantAsync("WA Tenant B");

        var tplA = await RunAsync(a, s => s.CreateAsync(Req("solo_de_a", "es", a.LineId)));
        Assert.True(tplA.IsOk, tplA.Error);

        // El tenant B no ve la plantilla de A (filtro global).
        var bList = await RunAsync(b, s => s.ListAsync(includeInactive: true));
        Assert.DoesNotContain(bList, t => t.Id == tplA.Value!.Id);
        Assert.Null(await RunAsync(b, s => s.GetAsync(tplA.Value!.Id)));

        // Mismo (Name, Language) en dos tenants NO colisiona (unico por tenant).
        var tplB = await RunAsync(b, s => s.CreateAsync(Req("solo_de_a", "es", b.LineId)));
        Assert.True(tplB.IsOk, tplB.Error);
    }

    [Fact]
    public async Task ImportFromYCloud_ConservaLasVariablesConNombre_YActualizaElEstado()
    {
        var seed = await SeedTenantAsync("WA Import nombres");
        var ycLineId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            ctx.WhatsAppLines.Add(new WhatsAppLine
            {
                Id = ycLineId,
                TenantId = seed.TenantId,
                InstanceName = "Linea YCloud",
                Provider = WhatsAppProvider.YCloud,
                YCloudApiKeyEncrypted = "api-key",
                YCloudWabaId = "waba-1",
            });
            await ctx.SaveChangesAsync();
        }

        const string body = "Llego el pedido {{pedido}}.\n\nTarea creada: {{tarea}}. Revisalo pronto.";
        var created = await RunAsync(seed, s => s.CreateAsync(new SaveWhatsAppTemplateRequest(
            "aviso_pedido", "es", WhatsAppTemplateCategory.Utility, body, ycLineId,
            Variables: new[] { new WhatsAppTemplateVariable("pedido", "1501"), new WhatsAppTemplateVariable("tarea", "T1") })));
        Assert.True(created.IsOk, created.Error);

        // Meta devuelve el MISMO cuerpo en posicionales (aprobada) y ademas otra plantilla con cuerpo distinto.
        var fake = new ListingYCloudClient(
            new WhatsAppRemoteTemplate("aviso_pedido", "es", "APPROVED", "tpl-1", null, "UTILITY",
                BodyText: "Llego el pedido {{1}}.\r\n\r\nTarea creada: {{2}}. Revisalo pronto.", VariableExamples: ["1501", "T1"]));
        var report = await RunAsync(seed, s => s.ImportFromProviderAsync(ycLineId), fake);
        Assert.True(report.IsOk, report.Error);

        var dto = await RunAsync(seed, s => s.GetAsync(created.Value!.Id));
        Assert.Equal(WhatsAppTemplateStatus.Approved, dto!.Status);
        Assert.Equal("tpl-1", dto.ProviderTemplateId);
        Assert.Equal(body, dto.BodyText);
        Assert.Equal(["pedido", "tarea"], dto.Variables.Select(v => v.Token).ToArray());

        // Si en Meta el cuerpo cambio de verdad, se toma el de Meta (posicional).
        var changed = new ListingYCloudClient(
            new WhatsAppRemoteTemplate("aviso_pedido", "es", "APPROVED", "tpl-1", null, "UTILITY",
                BodyText: "Otro texto {{1}}.", VariableExamples: ["x"]));
        await RunAsync(seed, s => s.ImportFromProviderAsync(ycLineId), changed);
        var dto2 = await RunAsync(seed, s => s.GetAsync(created.Value!.Id));
        Assert.Equal("Otro texto {{1}}.", dto2!.BodyText);
        Assert.Equal(["1"], dto2.Variables.Select(v => v.Token).ToArray());
    }

    [Fact]
    public async Task ImportFromProvider_Gupshup_GuardaElIdDeGupshup_YSyncPendingActualizaElEstado()
    {
        var seed = await SeedTenantAsync("WA Import Gupshup");
        var gsLineId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            ctx.WhatsAppLines.Add(new WhatsAppLine
            {
                Id = gsLineId,
                TenantId = seed.TenantId,
                InstanceName = "Linea Gupshup",
                Provider = WhatsAppProvider.Gupshup,
                GupshupMode = GupshupModes.SelfServe,
                GupshupAppId = "app-123",
                GupshupAppName = "MiApp",
                GupshupSourcePhone = "573001112233",
                GupshupApiKeyEncrypted = "api-key",
            });
            await ctx.SaveChangesAsync();
        }

        var first = new ListingGupshupClient(
            new WhatsAppRemoteTemplate("aviso_cita", "es", "APPROVED", "gs-uuid-1", null, "UTILITY",
                BodyText: "Hola {{1}}, tu cita es el {{2}}.", VariableExamples: ["Ana", "lunes"]),
            new WhatsAppRemoteTemplate("promo_mes", "es", "PENDING", "gs-uuid-2", null, "MARKETING", BodyText: "Oferta del mes"));
        var report = await RunAsync(seed, s => s.ImportFromProviderAsync(gsLineId), gupshup: first);
        Assert.True(report.IsOk, report.Error);
        Assert.Equal(2, report.Value!.Imported);
        // El cliente recibio las credenciales de la linea (modo self-serve, App ID y emisor).
        Assert.Equal("app-123", first.LastCreds!.AppId);
        Assert.Equal(GupshupModes.SelfServe, first.LastCreds.Mode);
        Assert.Equal("573001112233", first.LastCreds.SourcePhone);

        var list = await RunAsync(seed, s => s.ListAsync());
        var cita = Assert.Single(list, t => t.Name == "aviso_cita");
        Assert.Equal(WhatsAppProvider.Gupshup, cita.Provider);
        Assert.Equal("gs-uuid-1", cita.ProviderTemplateId);
        Assert.Equal(WhatsAppTemplateStatus.Approved, cita.Status);
        var promo = Assert.Single(list, t => t.Name == "promo_mes");
        Assert.Equal(WhatsAppTemplateStatus.Submitted, promo.Status);

        // Meta aprueba la pendiente: el barrido de pendientes (worker) la toma tambien en Gupshup.
        var later = new ListingGupshupClient(
            new WhatsAppRemoteTemplate("promo_mes", "es", "APPROVED", "gs-uuid-2", null, "MARKETING", BodyText: "Oferta del mes"));
        var tenants = await RunAsync(seed, s => s.FindTenantsWithPendingTemplatesAsync());
        Assert.Contains(seed.TenantId, tenants);
        var sync = await RunAsync(seed, s => s.SyncPendingAsync(), gupshup: later);
        Assert.True(sync.IsOk, sync.Error);
        Assert.Single(sync.Value!.Changes);
        var promo2 = await RunAsync(seed, s => s.GetAsync(promo.Id));
        Assert.Equal(WhatsAppTemplateStatus.Approved, promo2!.Status);
    }

    [Fact]
    public async Task Submit_GupshupSelfServe_PideCrearlaEnElPanel_SinCambiarElEstado()
    {
        var seed = await SeedTenantAsync("WA Submit Gupshup");
        var gsLineId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            ctx.WhatsAppLines.Add(new WhatsAppLine
            {
                Id = gsLineId,
                TenantId = seed.TenantId,
                InstanceName = "Gupshup SS",
                Provider = WhatsAppProvider.Gupshup,
                GupshupMode = GupshupModes.SelfServe,
                GupshupAppId = "app-9",
                GupshupAppName = "App9",
                GupshupSourcePhone = "57300",
                GupshupApiKeyEncrypted = "k",
            });
            await ctx.SaveChangesAsync();
        }
        var created = await RunAsync(seed, s => s.CreateAsync(Req("aviso_ss", "es", gsLineId)));
        Assert.True(created.IsOk, created.Error);

        var submitted = await RunAsync(seed, s => s.SubmitAsync(created.Value!.Id));
        Assert.Equal(WhatsAppTemplateServiceStatus.Invalid, submitted.Status);
        Assert.Contains("panel de Gupshup", submitted.Error);
        Assert.Equal(WhatsAppTemplateStatus.Draft, (await RunAsync(seed, s => s.GetAsync(created.Value.Id)))!.Status);
    }

    // ---- Helpers ----

    private static SaveWhatsAppTemplateRequest Req(string name, string lang, Guid lineId)
        => new(name, lang, WhatsAppTemplateCategory.Utility, $"Hola {{{{cliente}}}} ({name}).", lineId);

    private async Task<T> RunAsync<T>(SeedData seed, Func<IWhatsAppTemplateService, Task<T>> action, IYCloudApiClient? ycloud = null,
        IGupshupApiClient? gupshup = null)
    {
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.UserId);
        var service = new WhatsAppTemplateService(ctx, tenantContext, new AuditWriter(ctx), TimeProvider.System,
            ycloud ?? new UnusedYCloudClient(), new PassthroughProtector(), new UnusedWhatsAppConnector(),
            gupshup ?? new ListingGupshupClient());
        return await action(service);
    }

    // Dobles para satisfacer las nuevas dependencias del servicio (import desde YCloud). Estos tests NO
    // ejercitan el import, asi que el cliente de YCloud nunca se invoca y el protector es passthrough.
    private sealed class PassthroughProtector : ISecretProtector
    {
        public string Protect(string plaintext) => plaintext;
        public string Unprotect(string ciphertext) => ciphertext;
    }

    // Conector no usado: estos tests no ejercitan el envio/prueba de plantillas; el ctor solo necesita una instancia.
    private sealed class UnusedWhatsAppConnector : IWhatsAppConnectorService
    {
        private static NotSupportedException Nope() => new("El conector no se usa en estos tests.");
        public Task<EvolutionServerSettingDto> GetServerAsync(CancellationToken ct = default) => throw Nope();
        public Task<EvolutionServerSettingDto?> SetServerAsync(SetEvolutionServerRequest request, Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<LineConnectResult> ConnectLineAsync(Guid lineId, Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<WhatsAppLineDto?> RefreshAsync(Guid lineId, Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<bool> DisconnectAsync(Guid lineId, Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<bool> DeleteLineAsync(Guid lineId, Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<int> ApplyWebhookToConnectedLinesAsync(Guid actor, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> SendTestAsync(Guid lineId, string phone, string text, Guid actor, string? remoteJid = null, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> SendTemplateAsync(Guid lineId, string phone, string templateName, string language, IReadOnlyList<string> bodyParams, Guid actor, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> SendMediaAsync(Guid lineId, string phone, MessageMediaType mediaType, string base64, string? mimeType, string? fileName, string? caption, Guid actor, string? remoteJid = null, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> SendLocationAsync(Guid lineId, string phone, double latitude, double longitude, string? name, Guid actor, string? remoteJid = null, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> DeleteMessageForEveryoneAsync(Guid lineId, string phone, string messageId, string? remoteJid = null, CancellationToken ct = default) => throw Nope();
        public Task<LineSendResult> SendReactionAsync(Guid lineId, string phone, string externalMessageId, string emoji, string? remoteJid = null, CancellationToken ct = default) => throw Nope();
        public Task<Ecorex.Application.Admin.EvolutionMediaResult> FetchInboundMediaAsync(Guid lineId, string messageKeyId, CancellationToken ct = default) => throw Nope();
        public Task<Ecorex.Application.Tenancy.WhatsAppDeliveryProbeResult> ProbeDeliveryStatusAsync(Guid lineId, string externalId, CancellationToken ct = default) => throw Nope();
    }

    /// <summary>Doble de YCloud que solo LISTA plantillas (para el import); lo demas no se usa.</summary>
    private sealed class ListingYCloudClient(params WhatsAppRemoteTemplate[] items) : IYCloudApiClient
    {
        private static Task<T> Fail<T>() => throw new InvalidOperationException("No debe llamarse en este test.");
        public Task<YCloudTemplateListResult> ListTemplatesAsync(string apiKey, string wabaId, CancellationToken cancellationToken = default)
            => Task.FromResult(new YCloudTemplateListResult(true, items, null));
        public Task<YCloudCheckResult> CheckAsync(string apiKey, string? phoneNumber, CancellationToken cancellationToken = default) => Fail<YCloudCheckResult>();
        public Task<YCloudSendResult> SendTextAsync(string apiKey, string fromPhone, string toPhone, string text, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendMediaAsync(string apiKey, string fromPhone, string toPhone, YCloudMediaKind kind, string mediaUrl, string? caption, string? fileName, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendTemplateAsync(string apiKey, string fromPhone, string toPhone, string templateName, string language, IReadOnlyList<string> bodyParams, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendReactionAsync(string apiKey, string fromPhone, string toPhone, string messageId, string emoji, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudTemplateResult> CreateTemplateAsync(string apiKey, string wabaId, string name, string language, string category, object components, int? ttlSeconds, CancellationToken cancellationToken = default) => Fail<YCloudTemplateResult>();
        public Task<YCloudMessageStatusResult> GetMessageAsync(string apiKey, string messageId, CancellationToken cancellationToken = default) => Fail<YCloudMessageStatusResult>();
    }

    /// <summary>Doble de Gupshup (ADR-0215) que solo LISTA plantillas; el resto falla si se invoca.</summary>
    private sealed class ListingGupshupClient(params WhatsAppRemoteTemplate[] items) : IGupshupApiClient
    {
        private static Task<T> Fail<T>() => throw new InvalidOperationException("No debe llamarse a Gupshup en este test.");
        public GupshupCreds? LastCreds { get; private set; }
        public Task<GupshupTemplateListResult> ListTemplatesAsync(GupshupCreds creds, CancellationToken cancellationToken = default)
        {
            LastCreds = creds;
            return Task.FromResult(new GupshupTemplateListResult(true, items, null));
        }
        public Task<GupshupCheckResult> CheckAsync(GupshupCreds creds, CancellationToken cancellationToken = default) => Fail<GupshupCheckResult>();
        public Task<GupshupSendResult> SendTextAsync(GupshupCreds creds, string toPhone, string text, CancellationToken cancellationToken = default) => Fail<GupshupSendResult>();
        public Task<GupshupSendResult> SendMediaAsync(GupshupCreds creds, string toPhone, MessageMediaType kind, string mediaUrl, string? caption, string? fileName, CancellationToken cancellationToken = default) => Fail<GupshupSendResult>();
        public Task<GupshupSendResult> SendTemplateAsync(GupshupCreds creds, string toPhone, string templateName, string? templateId, string language, IReadOnlyList<string> bodyParams, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default) => Fail<GupshupSendResult>();
        public Task<GupshupSendResult> SendReactionAsync(GupshupCreds creds, string toPhone, string messageId, string emoji, CancellationToken cancellationToken = default) => Fail<GupshupSendResult>();
        public Task<GupshupTemplateResult> CreateTemplateAsync(GupshupCreds creds, GupshupTemplateDraft draft, CancellationToken cancellationToken = default) => Fail<GupshupTemplateResult>();
        public Task<GupshupResult> SetWebhookAsync(GupshupCreds creds, string callbackUrl, CancellationToken cancellationToken = default) => Fail<GupshupResult>();
    }

    private sealed class UnusedYCloudClient : IYCloudApiClient
    {
        private static Task<T> Fail<T>() => throw new InvalidOperationException("No debe llamarse a YCloud en este test.");
        public Task<YCloudCheckResult> CheckAsync(string apiKey, string? phoneNumber, CancellationToken cancellationToken = default) => Fail<YCloudCheckResult>();
        public Task<YCloudSendResult> SendTextAsync(string apiKey, string fromPhone, string toPhone, string text, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendMediaAsync(string apiKey, string fromPhone, string toPhone, YCloudMediaKind kind, string mediaUrl, string? caption, string? fileName, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendTemplateAsync(string apiKey, string fromPhone, string toPhone, string templateName, string language, IReadOnlyList<string> bodyParams, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudSendResult> SendReactionAsync(string apiKey, string fromPhone, string toPhone, string messageId, string emoji, CancellationToken cancellationToken = default) => Fail<YCloudSendResult>();
        public Task<YCloudTemplateResult> CreateTemplateAsync(string apiKey, string wabaId, string name, string language, string category, object components, int? ttlSeconds, CancellationToken cancellationToken = default) => Fail<YCloudTemplateResult>();
        public Task<YCloudTemplateListResult> ListTemplatesAsync(string apiKey, string wabaId, CancellationToken cancellationToken = default) => Fail<YCloudTemplateListResult>();
        public Task<YCloudMessageStatusResult> GetMessageAsync(string apiKey, string messageId, CancellationToken cancellationToken = default) => Fail<YCloudMessageStatusResult>();
    }

    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }

        var lineId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            ctx.WhatsAppLines.Add(new WhatsAppLine
            {
                Id = lineId,
                TenantId = tenantId,
                InstanceName = "Linea Test",
                Provider = WhatsAppProvider.Cloud,
                CloudBusinessAccountId = "111111111111111"
            });
            await ctx.SaveChangesAsync();
        }

        return new SeedData(tenantId, Guid.CreateVersion7(), lineId);
    }

    private sealed record SeedData(Guid TenantId, Guid UserId, Guid LineId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL (contenedor efimero postgres:16-alpine).</summary>
public sealed class WhatsAppTemplatesTests_Postgres
    : WhatsAppTemplatesTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public WhatsAppTemplatesTests_Postgres(PostgresTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server (contenedor efimero mssql/server:2022-latest).</summary>
public sealed class WhatsAppTemplatesTests_SqlServer
    : WhatsAppTemplatesTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public WhatsAppTemplatesTests_SqlServer(SqlServerTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}
