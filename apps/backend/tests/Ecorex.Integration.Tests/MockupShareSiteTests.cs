extern alias superadmin;

using System.Net;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using superadmin::Ecorex.SuperAdmin.Maqueta;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Sitio publico /mq/{token} (ADR-0259), sin base de datos: pide la clave, da acceso solo a ESE enlace, y lo corta al
/// desactivarlo, vencerlo o cambiarle la clave.
/// </summary>
public sealed class MockupShareSiteTests : IAsyncLifetime
{
    private readonly string _cache = Path.Combine(Path.GetTempPath(), "mq-site-" + Guid.NewGuid().ToString("N"));
    private readonly FakeShares _shares = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var files = new MockupProjectsTestsBase.MemoryFileStorage();
        var zip = await files.SaveAsync(new FileStorageSaveRequest("maqueta-sitio", "p", "1", "v1.zip", "application/zip", MockupProjectsTestsBase.SiteZip("v1")));
        var version = new MockupServeTarget(Guid.NewGuid(), Guid.NewGuid(), zip.Id, "site/", MockupService.AnotadorEntry);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration["MaquetaNube:CacheDir"] = _cache;
        builder.Services.AddSingleton<IMockupShareService>(_shares);
        builder.Services.AddSingleton<IMockupService>(new MaquetaHubTests.FakeMockups(new Dictionary<int, MockupServeTarget> { [1] = version }, 1));
        builder.Services.AddSingleton<IFileStorageService>(files);
        builder.Services.AddSingleton<MockupSiteCache>();
        builder.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        _app = builder.Build();
        _app.UseMockupShareSite();
        _app.Run(ctx => ctx.Response.WriteAsync("fallthrough"));
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        try { Directory.Delete(_cache, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public async Task SinClave_NoSaleNingunArchivo()
    {
        var page = await _client.GetAsync("/mq/tokA/index.html");
        var html = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("name=\"clave\"", html);
        Assert.DoesNotContain("v1", html);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/mq/tokA/app.js")).StatusCode);

        var wrong = await PostAsync("/mq/tokA", "mala");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.False(wrong.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostAsync("/mq/tokA", "bloqueada")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _client.DeleteAsync("/mq/tokA")).StatusCode);

        // Una cookie inventada no abre.
        Assert.Contains("name=\"clave\"", await (await GetAsync("/mq/tokA/index.html", MockupShareSite.CookieName + "=inventada")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ConClave_AbreSoloEseEnlace_YCierraElRestoDelDominio()
    {
        var ok = await PostAsync("/mq/tokA", "buena");
        Assert.Equal(HttpStatusCode.SeeOther, ok.StatusCode);
        Assert.Equal("/mq/tokA", ok.Headers.Location!.OriginalString);
        var setCookie = Assert.Single(ok.Headers.GetValues("Set-Cookie"));
        Assert.Contains("path=/mq/tokA", setCookie);
        Assert.Contains("httponly", setCookie);
        var cookie = setCookie[..setCookie.IndexOf(';')];

        // La raiz lleva a la entrada (nunca al anotador heredado) y se sirve la version actual.
        var root = await GetAsync("/mq/tokA", cookie);
        Assert.Equal("/mq/tokA/index.html", root.Headers.Location!.OriginalString);
        var page = await GetAsync("/mq/tokA/index.html", cookie);
        Assert.Equal("<html>v1</html>", await page.Content.ReadAsStringAsync());
        var csp = Assert.Single(page.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("connect-src http://localhost/mq/tokA/ ", csp);
        Assert.Contains("frame-src http://localhost/mq/tokA/ ", csp);
        Assert.Equal("same-origin", Assert.Single(page.Headers.GetValues("Cross-Origin-Opener-Policy")));
        Assert.Contains("noindex", Assert.Single(page.Headers.GetValues("X-Robots-Tag")));
        Assert.True(page.Headers.CacheControl!.Private);

        // Ocultos y archivos que no existen: 404, sin caer al resto de la aplicacion.
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/mq/tokA/.env", cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/mq/tokA/nada.html", cookie)).StatusCode);

        // La misma cookie no abre OTRO enlace.
        Assert.Contains("name=\"clave\"", await (await GetAsync("/mq/tokB/index.html", cookie)).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CambiarClave_Vencer_YDesactivar_CortanAlQueYaEntro()
    {
        var setCookie = (await PostAsync("/mq/tokA", "buena")).Headers.GetValues("Set-Cookie").Single();
        var cookie = setCookie[..setCookie.IndexOf(';')];
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/mq/tokA/index.html", cookie)).StatusCode);

        _shares.Stamp = "otra-huella";
        Assert.Contains("name=\"clave\"", await (await GetAsync("/mq/tokA/index.html", cookie)).Content.ReadAsStringAsync());
        _shares.Lookup = MockupShareLookup.Expired;
        Assert.Equal(HttpStatusCode.Gone, (await GetAsync("/mq/tokA/index.html", cookie)).StatusCode);
        _shares.Lookup = MockupShareLookup.NotFound;
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/mq/tokA/index.html", cookie)).StatusCode);
    }

    [Theory]
    [InlineData("/mq/AbC-_9", true, "AbC-_9", null)]
    [InlineData("/mq/AbC/manuales/x.html", true, "AbC", "/manuales/x.html")]
    [InlineData("/mq", false, "", null)]
    [InlineData("/mq/", false, "", null)]
    [InlineData("/mq/a.b", false, "", null)]
    [InlineData("/mqx/abc", false, "", null)]
    public void Ruta_SeInterpreta(string path, bool ok, string token, string? sub)
    {
        Assert.Equal(ok, MockupShareSite.TryParsePath(new PathString(path), out var t, out var rest));
        if (!ok) { return; }
        Assert.Equal(token, t);
        Assert.Equal(sub ?? string.Empty, rest.Value ?? string.Empty);
    }

    private Task<HttpResponseMessage> PostAsync(string path, string password)
        => _client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string> { ["clave"] = password }));

    private Task<HttpResponseMessage> GetAsync(string path, string cookie)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        req.Headers.Add("Cookie", cookie);
        return _client.SendAsync(req);
    }

    private sealed class FakeShares : IMockupShareService
    {
        private readonly Dictionary<string, Guid> _ids = new() { ["tokA"] = Guid.NewGuid(), ["tokB"] = Guid.NewGuid() };
        public string Stamp { get; set; } = "huella";
        public MockupShareLookup Lookup { get; set; } = MockupShareLookup.Ok;

        public Task<(MockupShareLookup Result, MockupShareTarget? Target)> ResolveAsync(string token, CancellationToken ct = default)
            => Task.FromResult<(MockupShareLookup, MockupShareTarget?)>(Lookup == MockupShareLookup.Ok && _ids.TryGetValue(token, out var id)
                ? (MockupShareLookup.Ok, new MockupShareTarget(id, Guid.NewGuid(), "nube", Stamp, DateTimeOffset.UtcNow.AddDays(1)))
                : (Lookup == MockupShareLookup.Ok ? MockupShareLookup.NotFound : Lookup, null));

        public Task<MockupShareUnlock> UnlockAsync(string token, string? password, CancellationToken ct = default)
            => Task.FromResult(password switch
            {
                "buena" => MockupShareUnlock.Ok,
                "bloqueada" => MockupShareUnlock.Locked,
                _ => MockupShareUnlock.WrongPassword
            });

        public Task<IReadOnlyList<MockupShareLinkDto>> ListAsync(Guid projectId, bool isOwnerOrAdmin, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<MockupShareLinkDto>> CreateAsync(Guid projectId, string? label, string password, DateOnly lastDay, string? createdByName, bool isOwnerOrAdmin, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> UpdateAsync(Guid linkId, string? label, DateOnly lastDay, string? newPassword, bool isOwnerOrAdmin, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> RevokeAsync(Guid linkId, bool isOwnerOrAdmin, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<DateOnly> TodayAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }
}
