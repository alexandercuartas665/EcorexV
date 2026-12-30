using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Ecorex.Application.Auth;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Infrastructure.Persistence;
using Ecorex.SuperAdmin.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Archivos subidos y documentos (ADR-0272): los abre quien es de la empresa, o quien trae el pase.</summary>
public sealed class PrivateFilesTests
{
    private static readonly Guid Empresa = Guid.NewGuid();
    private static readonly Guid Otra = Guid.NewGuid();
    private static readonly Guid Documento = Guid.NewGuid();

    // La sesion de la prueba viaja en una cabecera: "{empresa}" o "{empresa}:externo".
    private sealed class HeaderSession(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var value = Request.Headers["X-Sesion"].ToString();
            if (value.Length == 0) { return Task.FromResult(AuthenticateResult.NoResult()); }
            var parts = value.Split(':');
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new("tenant_id", parts[0]) };
            if (parts.Length > 1) { claims.Add(new Claim(ExternalAccessRules.ClaimType, parts[1])); }
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, "prueba")), "prueba")));
        }
    }

    private sealed class Site(WebApplication app, string root) : IAsyncDisposable
    {
        private readonly HttpClient _http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First())
        };

        /// <summary>La direccion tal cual, sin que el cliente la simplifique antes de enviarla.</summary>
        public Uri Exact(string path) => new(_http.BaseAddress!.ToString().TrimEnd('/') + path, new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });

        public DocumentPasses Passes => app.Services.GetRequiredService<DocumentPasses>();

        public async Task<HttpStatusCode> GetAsync(string path, string? session = null, string? cookie = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Exact(path));
            if (session is not null) { request.Headers.Add("X-Sesion", session); }
            if (cookie is not null) { request.Headers.Add("Cookie", $"{DocumentPasses.CookieName}={cookie}"); }
            using var response = await _http.SendAsync(request);
            return response.StatusCode;
        }

        public async ValueTask DisposeAsync()
        {
            _http.Dispose();
            await app.DisposeAsync();
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<Site> StartAsync()
    {
        var root = Directory.CreateTempSubdirectory("ecorex-archivos-").FullName;
        var uploads = Path.Combine(root, "uploads");
        foreach (var file in new[]
        {
            $"tasks/{Empresa:N}/a.txt", "chat/mio.txt", "chat/ajeno.txt", "chat/suelto.txt", "avatars/yo.txt", "templates/x/hoja.txt",
            "branding/logo.txt", "tenant-1.txt", "otro.txt"
        })
        {
            var full = Path.Combine(uploads, file);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, "hola");
        }
        await File.WriteAllTextAsync(Path.Combine(root, "app.txt"), "hola");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = root });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddMemoryCache();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ITenantContext, AmbientTenantContext>();
        var dbName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<EcorexDbContext>(o => o.UseInMemoryDatabase(dbName));
        builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<EcorexDbContext>());
        builder.Services.AddSingleton<DocumentPasses>();
        builder.Services.AddScoped<PrivateFiles>();
        builder.Services.AddAuthentication("prueba").AddScheme<AuthenticationSchemeOptions, HeaderSession>("prueba", null);
        var app = builder.Build();
        app.UsePrivateUploads(app.Environment, new StaticFileOptions { FileProvider = new PhysicalFileProvider(uploads), RequestPath = "/uploads" });
        app.UseStaticFiles();
        app.UseAuthentication();
        // Lo que hace MapStaticAssets en desarrollo: servir cualquier archivo del sitio.
        app.MapGet("/{**path}", (string path, IWebHostEnvironment env) =>
            env.WebRootFileProvider.GetFileInfo(path) is { Exists: true } file ? Results.File(file.CreateReadStream()) : Results.NotFound());
        app.MapGet("/documento/{id:guid}", (Guid id, HttpContext http, PrivateFiles files) => files.Check(http, id, id == Documento ? Empresa : null).Denied ?? Results.Ok());

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
            db.TaskItemAttachments.Add(new TaskItemAttachment { TenantId = Empresa, Url = "/uploads/chat/mio.txt", FileName = "mio" });
            db.TaskItemAttachments.Add(new TaskItemAttachment { TenantId = Otra, Url = "/uploads/chat/ajeno.txt", FileName = "ajeno" });
            await db.SaveChangesAsync();
        }
        await app.StartAsync();
        return new Site(app, root);
    }

    [Fact]
    public async Task Archivo_SoloLoAbreSuEmpresa()
    {
        await using var site = await StartAsync();
        foreach (var path in new[] { $"/uploads/tasks/{Empresa:N}/a.txt", "/uploads/chat/mio.txt" })
        {
            Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync(path));
            Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync(path, Otra.ToString()));
            Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync(path, $"{Empresa}:portal"));
            Assert.Equal(HttpStatusCode.OK, await site.GetAsync(path, Empresa.ToString()));
        }
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/ajeno.txt", Empresa.ToString()));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/suelto.txt", Empresa.ToString()));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/otro.txt"));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/avatars/yo.txt"));
        Assert.Equal(HttpStatusCode.OK, await site.GetAsync("/uploads/avatars/yo.txt", Otra.ToString()));
    }

    [Theory]
    [InlineData("/uploads/templates/x/hoja.txt", HttpStatusCode.OK)]
    [InlineData("/uploads/branding/logo.txt", HttpStatusCode.OK)]
    [InlineData("/uploads/tenant-1.txt", HttpStatusCode.OK)]
    [InlineData("/app.txt", HttpStatusCode.OK)]
    [InlineData("/uploads", HttpStatusCode.NotFound)]
    [InlineData("/uploads/templates/../chat/mio.txt", HttpStatusCode.NotFound)]
    [InlineData("/uploads/templates/%2e%2e/chat/mio.txt", HttpStatusCode.NotFound)]
    [InlineData("/uploads/templates/..%5cchat/mio.txt", HttpStatusCode.NotFound)]
    public async Task SinSesion_SoloLoPublico(string path, HttpStatusCode expected)
    {
        await using var site = await StartAsync();
        Assert.Equal(expected, await site.GetAsync(path));
    }

    [Theory]
    [InlineData("//uploads/chat/mio.txt")]
    [InlineData("/x/..//uploads/chat/mio.txt")]
    [InlineData("/%5cuploads/chat/mio.txt")]
    [InlineData("/Uploads/chat/mio.txt")]
    public async Task OtraFormaDeEscribirLaDireccion_NoSaltaElControl(string path)
    {
        await using var site = await StartAsync();
        Assert.NotEqual(HttpStatusCode.OK, await site.GetAsync(path));
    }

    [Fact]
    public async Task PaseDeImpresion_AbreSoloLoDeSuEmpresa()
    {
        await using var site = await StartAsync();
        var mine = site.Passes.ForPrinting(Empresa).Value;
        Assert.Equal(HttpStatusCode.OK, await site.GetAsync("/uploads/chat/mio.txt", cookie: mine));
        Assert.Equal(HttpStatusCode.OK, await site.GetAsync($"/documento/{Documento}", cookie: mine));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/mio.txt", cookie: site.Passes.ForPrinting(Otra).Value));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/mio.txt", cookie: "inventado"));
        // Con sesion manda la sesion, aunque se presente el pase de otra empresa.
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/mio.txt", Otra.ToString(), mine));
    }

    [Fact]
    public async Task Documento_PideSesionDeSuEmpresaOSuEnlace()
    {
        await using var site = await StartAsync();
        var path = $"/documento/{Documento}";
        Assert.Equal(HttpStatusCode.Unauthorized, await site.GetAsync(path));
        Assert.Equal(HttpStatusCode.OK, await site.GetAsync(path, Empresa.ToString()));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync(path, Otra.ToString()));
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync(path, $"{Empresa}:portal"));
        Assert.Equal(HttpStatusCode.OK, await site.GetAsync($"{path}?{site.Passes.LinkQuery(Documento)}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await site.GetAsync($"{path}?{site.Passes.LinkQuery(Guid.NewGuid())}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await site.GetAsync($"{path}?pase=inventado"));
        // El pase de un enlace no sirve como pase de impresion.
        var link = Uri.UnescapeDataString(site.Passes.LinkQuery(Documento)[(DocumentPasses.QueryKey.Length + 1)..]);
        Assert.Equal(HttpStatusCode.NotFound, await site.GetAsync("/uploads/chat/mio.txt", cookie: link));
    }
}
