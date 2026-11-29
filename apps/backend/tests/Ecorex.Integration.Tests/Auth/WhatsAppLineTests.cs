using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Ecorex.Application.Auth;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;

namespace Ecorex.Integration.Tests.Auth;

public sealed class WhatsAppLineTests : IClassFixture<EcorexApiFactory>
{
    private readonly EcorexApiFactory _factory;

    public WhatsAppLineTests(EcorexApiFactory factory) => _factory = factory;

    [Fact]
    public async Task TenantAdmin_CanCreateConnectAndAssignLine()
    {
        var client = await TenantAdminClientForBAsync();

        // Crear linea
        var create = await client.PostAsJsonAsync("/tenant/whatsapp-lines",
            new CreateWhatsAppLineRequest($"linea-{Guid.NewGuid():N}", "+573001112233"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var line = (await create.Content.ReadFromJsonAsync<WhatsAppLineDto>())!;
        Assert.Equal(WhatsAppLineStatus.Created, line.Status);

        // Conectar (simula callback Evolution)
        var connect = await client.PostAsJsonAsync($"/tenant/whatsapp-lines/{line.Id}/status",
            new ChangeLineStatusRequest(WhatsAppLineStatus.Connected));
        connect.EnsureSuccessStatusCode();
        var connected = (await connect.Content.ReadFromJsonAsync<WhatsAppLineDto>())!;
        Assert.Equal(WhatsAppLineStatus.Connected, connected.Status);
        Assert.NotNull(connected.LastConnectedAt);

        // Asignar a un usuario del tenant B (multi@ es TenantUser en B)
        var users = await client.GetFromJsonAsync<List<Ecorex.Application.Tenancy.TenantUserDto>>("/tenant/users");
        var someUser = users!.First();
        var assign = await client.PostAsJsonAsync($"/tenant/whatsapp-lines/{line.Id}/assignment",
            new AssignLineRequest(someUser.Id));
        assign.EnsureSuccessStatusCode();
        var assigned = (await assign.Content.ReadFromJsonAsync<WhatsAppLineDto>())!;
        Assert.Equal(someUser.Id, assigned.AssignedToTenantUserId);
    }

    [Fact]
    public async Task TenantAdmin_CreaLineaGupshup_SinExponerSecretos()
    {
        var client = await TenantAdminClientForBAsync();

        var create = await client.PostAsJsonAsync("/tenant/whatsapp-lines",
            new CreateWhatsAppLineRequest($"gupshup-{Guid.NewGuid():N}", null, WhatsAppProvider.Gupshup,
                GupshupMode: "partner", GupshupAppId: " app-77 ", GupshupAppName: "no-aplica-en-partner",
                GupshupSourcePhone: "+57 300 111 2233", GupshupApiKey: "sk_test_valor"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var json = await create.Content.ReadAsStringAsync();
        // El secreto nunca sale en la respuesta.
        Assert.DoesNotContain("sk_test_valor", json);

        var line = System.Text.Json.JsonSerializer.Deserialize<WhatsAppLineDto>(json,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
            { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } })!;
        Assert.Equal(WhatsAppProvider.Gupshup, line.Provider);
        Assert.Equal("partner", line.GupshupMode);
        Assert.Equal("app-77", line.GupshupAppId);
        Assert.Null(line.GupshupAppName);              // el nombre de la app solo aplica a self-serve
        Assert.Equal("573001112233", line.GupshupSourcePhone);
        Assert.True(line.HasGupshupApiKey);
    }

    [Fact]
    public async Task Advisor_CannotManageLines_Returns403()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/connect/token",
            new LoginRequest(EcorexApiFactory.SingleEmail, EcorexApiFactory.Password));
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var response = await client.GetAsync("/tenant/whatsapp-lines");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<HttpClient> TenantAdminClientForBAsync()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/connect/token",
            new LoginRequest(EcorexApiFactory.MultiEmail, EcorexApiFactory.Password));
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        var switchResponse = await client.PostAsJsonAsync("/connect/switch-tenant", new SwitchTenantRequest(_factory.TenantBId));
        var switched = (await switchResponse.Content.ReadFromJsonAsync<TokenResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", switched.AccessToken);
        return client;
    }
}
