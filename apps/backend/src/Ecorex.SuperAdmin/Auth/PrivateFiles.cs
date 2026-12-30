using System.Security.Claims;
using System.Security.Cryptography;
using Ecorex.Application.Auth;
using Ecorex.Application.Common;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Ecorex.SuperAdmin.Auth;

/// <summary>
/// Pases para abrir un documento sin sesion (ADR-0272): el del navegador interno que imprime, por empresa y de minutos, y
/// el de un enlace que se entrega en una pagina publica (formulario u orden de compra), que abre un solo registro.
/// </summary>
public sealed class DocumentPasses(IDataProtectionProvider protection)
{
    public const string CookieName = "ecorex_impresion";
    public const string QueryKey = "pase";
    private static readonly TimeSpan PrintLife = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LinkLife = TimeSpan.FromHours(12);
    private readonly ITimeLimitedDataProtector _print = protection.CreateProtector("Ecorex.Documentos.Impresion").ToTimeLimitedDataProtector();
    private readonly ITimeLimitedDataProtector _link = protection.CreateProtector("Ecorex.Documentos.Enlace").ToTimeLimitedDataProtector();

    public RenderCookie ForPrinting(Guid tenantId) => new(CookieName, _print.Protect(tenantId.ToString("N"), PrintLife));

    /// <summary>Parametro <c>pase=...</c> que abre solo este documento.</summary>
    public string LinkQuery(Guid documentId) => $"{QueryKey}={Uri.EscapeDataString(_link.Protect(documentId.ToString("N"), LinkLife))}";

    /// <summary>Empresa con la que se atiende la peticion: la de la sesion (nunca la de un externo) o la del pase de impresion.</summary>
    public Guid? TenantOf(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            return !context.User.HasClaim(c => c.Type == ExternalAccessRules.ClaimType)
                && Guid.TryParse(context.User.FindFirstValue("tenant_id"), out var tenantId) ? tenantId : null;
        }
        return Read(_print, context.Request.Cookies[CookieName]);
    }

    /// <summary>Quien pide es de la empresa del documento, o trae el pase de ese documento.</summary>
    public bool CanOpen(HttpContext context, Guid documentId, Guid documentTenantId)
        => TenantOf(context) == documentTenantId || Read(_link, context.Request.Query[QueryKey]) == documentId;

    private static Guid? Read(ITimeLimitedDataProtector protector, string? value)
    {
        if (string.IsNullOrEmpty(value)) { return null; }
        try { return Guid.TryParseExact(protector.Unprotect(value), "N", out var id) ? id : null; }
        catch (CryptographicException) { return null; }
    }
}

/// <summary>
/// Decide quien puede abrir un documento impreso o un archivo de <c>/uploads</c> (ADR-0272).
/// </summary>
public sealed class PrivateFiles(IApplicationDbContext db, DocumentPasses passes, IMemoryCache cache)
{
    // Lo descargan WhatsApp y el correo, o se ve antes de ingresar.
    private static readonly string[] PublicFolders = ["templates", "branding"];
    // Sin datos de una empresa: basta con haber ingresado.
    private static readonly string[] SharedFolders = ["avatars", "products", "services"];
    private static readonly TimeSpan Remember = TimeSpan.FromMinutes(10);

    public static bool IsPublic(string relativePath)
    {
        var parts = relativePath.Split('/');
        // Un archivo suelto en la raiz es el logo de una empresa (tenant-{id}.png), que va en correos y cotizaciones.
        return parts.Length == 1 ? parts[0].StartsWith("tenant-", StringComparison.Ordinal) : PublicFolders.Contains(parts[0], StringComparer.Ordinal);
    }

    /// <summary>Empresa duena segun la ruta <c>{carpeta}/{empresa}/...</c>; null si la ruta no la dice.</summary>
    public static Guid? OwnerInPath(string relativePath)
    {
        var parts = relativePath.Split('/');
        return parts.Length > 2 && Guid.TryParse(parts[1], out var tenantId) ? tenantId : null;
    }

    public async Task<bool> CanReadUploadAsync(HttpContext context, string relativePath, CancellationToken cancellationToken)
    {
        if (IsPublic(relativePath)) { return true; }
        if (passes.TenantOf(context) is not { } tenantId) { return false; }
        if (OwnerInPath(relativePath) is { } owner) { return owner == tenantId; }
        if (SharedFolders.Contains(relativePath.Split('/')[0], StringComparer.Ordinal)) { return true; }

        var key = (typeof(PrivateFiles), tenantId, relativePath);
        if (cache.TryGetValue(key, out _)) { return true; }
        var url = "/uploads/" + relativePath;
        using (AmbientTenantContext.Begin(tenantId))
        {
            // El filtro global limita cada consulta a la empresa: un archivo de otra simplemente no aparece.
            var found = await db.Messages.AnyAsync(m => m.MediaUrl == url, cancellationToken)
                || await db.TaskItemAttachments.AnyAsync(a => a.Url == url, cancellationToken)
                || await db.AiAgentResources.AnyAsync(r => r.FileUrl == url, cancellationToken)
                || await db.LeadFiles.AnyAsync(f => f.Url == url, cancellationToken)
                || await db.MessageTemplates.AnyAsync(t => t.MediaUrl == url, cancellationToken);
            if (found) { cache.Set(key, true, Remember); }
            return found;
        }
    }

    /// <summary>
    /// Empresa del registro si quien pide puede abrirlo. Si no, <paramref name="denied"/> dice que responder: al que no ha
    /// ingresado se le pide ingresar; a los demas, que no existe.
    /// </summary>
    public (Guid? TenantId, IResult? Denied) Check(HttpContext context, Guid documentId, Guid? documentTenantId)
    {
        if (documentTenantId is { } tenantId && passes.CanOpen(context, documentId, tenantId)) { return (tenantId, null); }
        return (null, context.User.Identity?.IsAuthenticated == true ? Results.NotFound() : Results.Challenge());
    }

    public async Task<(Guid? TenantId, IResult? Denied)> ResponseAsync(HttpContext context, Guid id, CancellationToken ct)
        => Check(context, id, await db.FormResponses.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.TenantId).FirstOrDefaultAsync(ct));

    public async Task<(Guid? TenantId, IResult? Denied)> LeadAsync(HttpContext context, Guid id, CancellationToken ct)
        => Check(context, id, await db.Leads.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.TenantId).FirstOrDefaultAsync(ct));

    public async Task<(Guid? TenantId, IResult? Denied)> TaskDocumentAsync(HttpContext context, Guid id, CancellationToken ct)
        => Check(context, id, await db.Documentos.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.TenantId).FirstOrDefaultAsync(ct));
}

public static class PrivateUploadsExtensions
{
    /// <summary>
    /// Atiende todo <c>/uploads</c> y no deja pasar la peticion a los demas archivos estaticos. Va antes de ellos, por eso
    /// autentica aqui mismo. Ademas quita la carpeta de los archivos del sitio: tambien los leen UseStaticFiles y
    /// MapStaticAssets, y una direccion escrita de otra forma (<c>//uploads/...</c>) llegaria a ellos.
    /// </summary>
    public static IApplicationBuilder UsePrivateUploads(this IApplicationBuilder app, IWebHostEnvironment environment, StaticFileOptions files)
    {
        environment.WebRootFileProvider = new WebRootWithoutUploads(environment.WebRootFileProvider, Path.Combine(environment.WebRootPath ?? "wwwroot", "uploads"));
        return app.MapWhen(context => context.Request.Path.StartsWithSegments("/uploads"), branch =>
        {
            branch.UseAuthentication();
            branch.Use(async (context, next) =>
            {
                context.Request.Path.StartsWithSegments("/uploads", out var rest);
                var relative = (rest.Value ?? string.Empty).TrimStart('/');
                if (relative.Length == 0 || relative.Contains('\\') || relative.Split('/').Any(part => part is "" or "." or "..")
                    || !await context.RequestServices.GetRequiredService<PrivateFiles>().CanReadUploadAsync(context, relative, context.RequestAborted))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                if (!PrivateFiles.IsPublic(relative)) { context.Response.Headers.CacheControl = "private"; }
                // Un archivo que ya venia en la compilacion tiene su propia ruta; aqui responde siempre el mismo servidor de archivos.
                context.SetEndpoint(null);
                await next(context);
            });
            branch.UseStaticFiles(files);
            branch.Run(context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
        });
    }
}

/// <summary>Archivos de wwwroot sin la carpeta de subidas, la escriban como la escriban en la direccion.</summary>
public sealed class WebRootWithoutUploads(IFileProvider inner, string uploadsPath) : IFileProvider
{
    private readonly string _uploads = Path.TrimEndingDirectorySeparator(Path.GetFullPath(uploadsPath));

    public IFileInfo GetFileInfo(string subpath)
    {
        var file = inner.GetFileInfo(subpath);
        return file.PhysicalPath is { } path && IsUpload(path) ? new NotFoundFileInfo(file.Name) : file;
    }

    private bool IsUpload(string path)
    {
        var full = Path.GetFullPath(path);
        return full.StartsWith(_uploads + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || full.Equals(_uploads, StringComparison.OrdinalIgnoreCase);
    }

    public IDirectoryContents GetDirectoryContents(string subpath) => inner.GetDirectoryContents(subpath);

    public IChangeToken Watch(string filter) => inner.Watch(filter);
}
