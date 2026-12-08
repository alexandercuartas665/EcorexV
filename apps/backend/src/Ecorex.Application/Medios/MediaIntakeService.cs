using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Medios;

/// <summary>
/// Implementacion de <see cref="IMediaIntakeService"/> (ADR-0228). Capa delgada: las validaciones de contenido,
/// tamano y dimensiones son las de <see cref="ITemplateGalleryService"/> y <see cref="IMarketingService"/>; aqui solo
/// se emite / valida el enlace, se cuenta lo subido con el y se resuelven los origenes internos. Se registra en la
/// consola (la galeria y el gestor de archivos solo existen ahi).
/// </summary>
public sealed class MediaIntakeService : IMediaIntakeService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _files;
    private readonly IUploadTicketProtector _protector;
    private readonly TimeProvider _clock;
    private readonly ITemplateGalleryService? _gallery;
    private readonly IMarketingService? _marketing;
    private readonly INotifyLinkBuilder? _links;
    private readonly IAgentAssetReader? _assets;
    private readonly IAuditWriter? _audit;

    public MediaIntakeService(IApplicationDbContext db, ITenantContext tenant, IFileStorageService files,
        IUploadTicketProtector protector, TimeProvider clock, ITemplateGalleryService? gallery = null,
        IMarketingService? marketing = null, INotifyLinkBuilder? links = null, IAgentAssetReader? assets = null,
        IAuditWriter? audit = null)
    {
        _audit = audit;
        _db = db;
        _tenant = tenant;
        _files = files;
        _protector = protector;
        _clock = clock;
        _gallery = gallery;
        _marketing = marketing;
        _links = links;
        _assets = assets;
    }

    // ============================== Enlace de subida ==============================

    public Task<UploadTicketIssued?> EmitirEnlaceAsync(MediaDestino destino, Guid platformUserId, Guid? campaignId,
        string? descripcion, int maxArchivos, int minutos, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return Task.FromResult<UploadTicketIssued?>(null); }
        var max = Math.Clamp(maxArchivos <= 0 ? 5 : maxArchivos, 1, IMediaIntakeService.MaxArchivosPorEnlace);
        var vida = Math.Clamp(minutos <= 0 ? 30 : minutos, 5, IMediaIntakeService.MaxMinutosEnlace);
        var desc = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        if (desc is { Length: > 200 }) { desc = desc[..200]; }
        var ticket = new UploadTicket(Guid.CreateVersion7(), tenantId, platformUserId, destino,
            destino == MediaDestino.BibliotecaEstudio ? campaignId : null, desc, max, _clock.GetUtcNow().AddMinutes(vida));
        var token = _protector.Protect(ticket);
        var url = Absolute("/subir/" + token);
        var api = Absolute("/api/subir/" + token);
        return Task.FromResult<UploadTicketIssued?>(new UploadTicketIssued(ticket.Id, destino, token, url, api, ticket.ExpiresAt, max));
    }

    public (UploadTicket? Ticket, string? Motivo) LeerEnlace(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048) { return (null, "El enlace no es valido."); }
        var t = _protector.Unprotect(token.Trim());
        if (t is null) { return (null, "El enlace no es valido."); }
        if (t.ExpiresAt <= _clock.GetUtcNow()) { return (null, "El enlace vencio. Pide uno nuevo."); }
        return (t, null);
    }

    public async Task<UploadTicketView> VerEnlaceAsync(string? token, CancellationToken ct = default)
    {
        var (t, motivo) = LeerEnlace(token);
        if (t is null) { return new UploadTicketView(false, motivo, null, MediaDestino.GaleriaPlantillas, 0, 0, default); }
        if (_tenant.TenantId != t.TenantId) { return new UploadTicketView(false, "El enlace no es valido.", null, t.Destino, 0, 0, t.ExpiresAt); }
        var empresa = await _db.Tenants.AsNoTracking().Where(x => x.Id == t.TenantId).Select(x => x.Name).FirstOrDefaultAsync(ct);
        var subidos = await ContarAsync(t, ct);
        var restantes = Math.Max(0, t.MaxArchivos - subidos);
        return new UploadTicketView(restantes > 0, restantes > 0 ? null : "Ya se subieron todos los archivos de este enlace.",
            empresa, t.Destino, subidos, restantes, t.ExpiresAt);
    }

    public async Task<MediaIntakeResult> SubirConEnlaceAsync(string? token, Stream content, string? fileName, string? contentType,
        CancellationToken ct = default)
    {
        var (t, motivo) = LeerEnlace(token);
        if (t is null) { return MediaIntakeResult.Mal(motivo!); }
        // El llamador fija el tenant del enlace; si no coincide, el enlace no se usa (nunca cruza de empresa).
        if (_tenant.TenantId != t.TenantId) { return MediaIntakeResult.Mal("El enlace no es valido."); }
        if (await ContarAsync(t, ct) >= t.MaxArchivos)
        {
            return MediaIntakeResult.Mal($"Este enlace ya recibio sus {t.MaxArchivos} archivo(s). Pide uno nuevo.");
        }
        var res = await GuardarAsync(t.Destino, content, fileName, contentType, t.Descripcion, t.CampaignId, t.FileTag, ct);
        if (res.Ok && res.Item is not null && _audit is not null)
        {
            // Subida anonima por enlace: queda a nombre del usuario que pidio el enlace (dueno del token MCP).
            _audit.Write(t.PlatformUserId, "medios.enlace.subir",
                t.Destino == MediaDestino.GaleriaPlantillas ? nameof(TemplateAsset) : nameof(MarketingAsset), res.Item.Id,
                previousValue: null, newValue: new { enlace = t.Id, archivo = res.Item.Nombre, bytes = res.Item.Bytes },
                tenantId: t.TenantId, reason: "enlace-subida");
            await _db.SaveChangesAsync(ct);
        }
        return res;
    }

    public async Task<IReadOnlyList<MediaItem>> EstadoAsync(Guid ticketId, CancellationToken ct = default)
    {
        var tag = UploadTicket.FileTagOf(ticketId);
        var items = new List<MediaItem>();
        var galeria = (await _files.ListAsync(TemplateGalleryService.Module, null, tag, ct)).Select(f => f.Id).ToList();
        if (galeria.Count > 0) { items.AddRange(await GaleriaPorArchivoAsync(galeria, ct)); }
        var biblio = (await _files.ListAsync(MarketingRules.FileModule, null, tag, ct)).Select(f => f.Id).ToList();
        if (biblio.Count > 0) { items.AddRange(await BibliotecaPorArchivoAsync(biblio, ct)); }
        return items;
    }

    private async Task<int> ContarAsync(UploadTicket t, CancellationToken ct)
        => (await _files.ListAsync(ModuleOf(t.Destino), null, t.FileTag, ct)).Count;

    private static string ModuleOf(MediaDestino d)
        => d == MediaDestino.GaleriaPlantillas ? TemplateGalleryService.Module : MarketingRules.FileModule;

    // ============================== Guardar en el destino ==============================

    public async Task<MediaIntakeResult> GuardarAsync(MediaDestino destino, Stream content, string? fileName, string? contentType,
        string? descripcion, Guid? campaignId, string? fileRef2 = null, CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return MediaIntakeResult.Mal("No hay empresa activa."); }
        var nombre = NombreSeguro(fileName, contentType);
        if (destino == MediaDestino.GaleriaPlantillas)
        {
            if (_gallery is null) { return MediaIntakeResult.Mal("La galeria de plantillas no esta disponible."); }
            var bytes = await LeerConTopeAsync(content, TemplateGalleryService.MaxBytes, ct);
            if (bytes is null)
            {
                return MediaIntakeResult.Mal($"La imagen supera {TemplateGalleryService.MaxBytes / (1024 * 1024)} MB (tope de la galeria de plantillas).");
            }
            var (asset, error) = await _gallery.UploadAsync(nombre, bytes, descripcion, ct, fileRef2);
            if (asset is null) { return MediaIntakeResult.Mal(error ?? "No se pudo guardar la imagen."); }
            return new MediaIntakeResult(true, null, new MediaItem(asset.Id, destino, asset.FileName, "imagen", Absolute(asset.Url),
                asset.MimeType, asset.SizeBytes, asset.Width, asset.Height, asset.Alt));
        }

        if (_marketing is null) { return MediaIntakeResult.Mal("El Estudio de contenido no esta disponible."); }
        var res = await _marketing.SubirMedioAsync(content, nombre, contentType, campaignId, ct, fileRef2);
        if (!res.Ok || res.Id is not Guid id) { return MediaIntakeResult.Mal(res.Error ?? "No se pudo guardar el medio."); }
        if (!string.IsNullOrWhiteSpace(descripcion))
        {
            await _marketing.ActualizarMedioAsync(id, descripcion.Trim(), null, campaignId, ct);
        }
        var item = (await BibliotecaAsync(_db.MarketingAssets.AsNoTracking().Where(a => a.Id == id), ct)).FirstOrDefault();
        return item is null ? MediaIntakeResult.Mal("El medio no quedo guardado.") : new MediaIntakeResult(true, null, item);
    }

    // ============================== Origenes internos ==============================

    public async Task<MediaSource?> LeerRutaAsync(string? ruta, CancellationToken ct = default)
    {
        var path = (ruta ?? string.Empty).Trim();
        if (path.Length == 0) { return null; }
        // Rutas absolutas del propio servidor -> relativas (los adjuntos guardan a veces la URL completa).
        if (Uri.TryCreate(path, UriKind.Absolute, out var abs) && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
        {
            var own = _links?.ToAbsoluteUrl("/");
            if (own is null || !path.StartsWith(own.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase)) { return null; }
            path = abs.AbsolutePath;
        }
        if (path.Contains("..", StringComparison.Ordinal) || path.Contains('\\')) { return null; }

        var seg = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (seg.Length == 2 && seg[0] == "archivo" && Guid.TryParse(seg[1], out var fileId))
        {
            var c = await _files.ReadAsync(fileId, ct);
            return c is null ? null : new MediaSource(c.Content, c.FileName, c.ContentType);
        }
        if (seg.Length == 2 && seg[0] == "i" && Guid.TryParseExact(Path.GetFileNameWithoutExtension(seg[1]), "N", out var galId))
        {
            var c = await _files.ReadAsync(galId, ct);
            return c is null ? null : new MediaSource(c.Content, c.FileName, c.ContentType);
        }
        if (seg.Length >= 2 && seg[0] == "uploads" && _assets is not null)
        {
            var b64 = await _assets.ReadBase64Async("/" + string.Join('/', seg), ct);
            return b64 is null ? null : new MediaSource(Convert.FromBase64String(b64), seg[^1], null);
        }
        return null;
    }

    public async Task<(MediaSource? Source, string? Error)> LeerMedioAsync(MediaDestino origen, Guid id, CancellationToken ct = default)
    {
        Guid? storedId;
        string nombre;
        if (origen == MediaDestino.GaleriaPlantillas)
        {
            var a = await _db.TemplateAssets.AsNoTracking().Where(x => x.Id == id && !x.IsDeleted)
                .Select(x => new { x.StoredFileId, x.FileName, x.Url }).FirstOrDefaultAsync(ct);
            if (a is null) { return (null, "La imagen no existe en la galeria de plantillas."); }
            if (a.StoredFileId is null)
            {
                var legado = await LeerRutaAsync(a.Url, ct);
                return legado is null ? (null, "No se pudo leer la imagen de la galeria.") : (legado, null);
            }
            storedId = a.StoredFileId;
            nombre = a.FileName;
        }
        else
        {
            var a = await _db.MarketingAssets.AsNoTracking().Where(x => x.Id == id && !x.IsDeleted)
                .Select(x => new { x.StoredFileId, x.FileName }).FirstOrDefaultAsync(ct);
            if (a is null) { return (null, "El medio no existe en la biblioteca del Estudio."); }
            storedId = a.StoredFileId;
            nombre = a.FileName;
        }
        var c = await _files.ReadAsync(storedId.Value, ct);
        return c is null ? (null, "No se pudo leer el archivo.") : (new MediaSource(c.Content, nombre, c.ContentType), null);
    }

    // ============================== Apoyo ==============================

    private async Task<IReadOnlyList<MediaItem>> GaleriaPorArchivoAsync(List<Guid> storedIds, CancellationToken ct)
    {
        var rows = await _db.TemplateAssets.AsNoTracking()
            .Where(a => a.StoredFileId != null && storedIds.Contains(a.StoredFileId.Value) && !a.IsDeleted)
            .OrderBy(a => a.CreatedAt)
            .Select(a => new { a.Id, a.FileName, a.Url, a.MimeType, a.SizeBytes, a.Width, a.Height, a.Alt })
            .ToListAsync(ct);
        return rows.Select(a => new MediaItem(a.Id, MediaDestino.GaleriaPlantillas, a.FileName, "imagen", Absolute(a.Url),
            a.MimeType, a.SizeBytes, a.Width, a.Height, a.Alt)).ToList();
    }

    private Task<IReadOnlyList<MediaItem>> BibliotecaPorArchivoAsync(List<Guid> storedIds, CancellationToken ct)
        => BibliotecaAsync(_db.MarketingAssets.AsNoTracking().Where(a => storedIds.Contains(a.StoredFileId)), ct);

    private static async Task<IReadOnlyList<MediaItem>> BibliotecaAsync(IQueryable<MarketingAsset> q, CancellationToken ct)
    {
        var rows = await q.Where(a => !a.IsDeleted).OrderBy(a => a.CreatedAt)
            .Select(a => new { a.Id, a.FileName, a.Kind, a.MimeType, a.SizeBytes, a.Width, a.Height, a.Descripcion })
            .ToListAsync(ct);
        return rows.Select(a => new MediaItem(a.Id, MediaDestino.BibliotecaEstudio, a.FileName,
            a.Kind == MarketingAssetKind.Video ? "video" : "imagen", null, a.MimeType, a.SizeBytes, a.Width, a.Height,
            a.Descripcion)).ToList();
    }

    private string Absolute(string path) => _links?.ToAbsoluteUrl(path) ?? path;

    /// <summary>Nombre sin rutas y con extension (la biblioteca decide el tipo por la extension).</summary>
    internal static string NombreSeguro(string? fileName, string? contentType)
    {
        var name = Path.GetFileName((fileName ?? string.Empty).Trim().Replace('\\', '/'));
        var invalid = Path.GetInvalidFileNameChars();
        name = new string(name.Select(c => Array.IndexOf(invalid, c) >= 0 || char.IsControl(c) ? '_' : c).ToArray()).Trim();
        var stem = string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)) ? "archivo" : Path.GetFileNameWithoutExtension(name);
        var ext = Path.GetExtension(name);
        if (string.IsNullOrEmpty(ext)) { ext = ExtDe(contentType); }
        if (stem.Length > 120) { stem = stem[..120]; }
        return stem + ext.ToLowerInvariant();
    }

    private static string ExtDe(string? contentType) => (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant() switch
    {
        "image/png" => ".png",
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "video/mp4" => ".mp4",
        "video/quicktime" => ".mov",
        "video/webm" => ".webm",
        "video/x-m4v" => ".m4v",
        _ => string.Empty,
    };

    /// <summary>Lee el stream completo hasta el tope; null si lo supera.</summary>
    private static async Task<byte[]?> LeerConTopeAsync(Stream s, long max, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = await s.ReadAsync(buffer, ct)) > 0)
        {
            if (ms.Length + n > max) { return null; }
            ms.Write(buffer, 0, n);
        }
        return ms.ToArray();
    }
}
