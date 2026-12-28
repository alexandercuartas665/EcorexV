using Ecorex.Application.Common;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Estudio de contenido (ADR-0217): biblioteca de medios, piezas con estado, campanas y cola de publicacion.
/// Todo tenant-scoped por el filtro global; borrados logicos; cada cambio de una pieza deja rastro en su
/// bitacora dentro del mismo SaveChanges (atomico). La publicacion la hace <see cref="MarketingPublishService"/>.
/// </summary>
public sealed class MarketingService : IMarketingService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _files;
    private readonly TimeProvider _clock;

    public MarketingService(IApplicationDbContext db, ITenantContext tenant, IFileStorageService files, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _files = files;
        _clock = clock;
    }

    /// <summary>URL con sesion para ver un medio en la app (streaming con rangos; ver MarketingEndpoints).</summary>
    public static string MediaUrl(Guid fileId) => $"/marketing/medio/{fileId:N}";

    /// <summary>Ruta PUBLICA (anonima, no adivinable) que descargan los canales al publicar.</summary>
    public static string PublicMediaPath(Guid fileId, string fileName)
        => $"/mk/{fileId:N}{Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant()}";

    // ============================================ Campanas ============================================

    public async Task<IReadOnlyList<MarketingCampaignDto>> ListarCampanasAsync(CancellationToken ct = default)
    {
        var campanas = await _db.MarketingCampaigns.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);
        var conteos = await _db.MarketingPosts.AsNoTracking().Where(p => p.CampaignId != null)
            .GroupBy(p => p.CampaignId!.Value).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var porCampana = conteos.ToDictionary(x => x.Key, x => x.N);
        return campanas.Select(c => new MarketingCampaignDto(c.Id, c.Nombre, c.Objetivo, c.Color, c.FechaInicio, c.FechaFin,
            porCampana.TryGetValue(c.Id, out var n) ? n : 0)).ToList();
    }

    public async Task<MarketingResult> GuardarCampanaAsync(GuardarCampanaRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var nombre = Clip(req.Nombre, 150);
        if (nombre is null) { return MarketingResult.Mal("La campana necesita un nombre."); }
        if (req.FechaInicio is DateOnly ini && req.FechaFin is DateOnly fin && fin < ini)
        {
            return MarketingResult.Mal("La fecha final no puede ser anterior a la inicial.");
        }
        MarketingCampaign c;
        if (req.Id is Guid id)
        {
            var existente = await _db.MarketingCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (existente is null) { return MarketingResult.Mal("La campana no existe."); }
            c = existente;
        }
        else
        {
            c = new MarketingCampaign { TenantId = tenantId };
            _db.MarketingCampaigns.Add(c);
        }
        c.Nombre = nombre;
        c.Objetivo = Clip(req.Objetivo, 1000);
        c.Color = ColorValido(req.Color) ?? "#7C3AED";
        c.FechaInicio = req.FechaInicio;
        c.FechaFin = req.FechaFin;
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(c.Id);
    }

    public async Task<MarketingResult> EliminarCampanaAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La campana no existe."); }
        // Las piezas y medios quedan sin campana (no se borran).
        var piezas = await _db.MarketingPosts.Where(p => p.CampaignId == id).ToListAsync(ct);
        foreach (var p in piezas) { p.CampaignId = null; }
        var medios = await _db.MarketingAssets.Where(a => a.CampaignId == id).ToListAsync(ct);
        foreach (var a in medios) { a.CampaignId = null; }
        c.IsDeleted = true;
        c.DeletedAt = _clock.GetUtcNow();
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(id);
    }

    // ============================================ Biblioteca ============================================

    public async Task<IReadOnlyList<MarketingAssetDto>> ListarMediosAsync(string? buscar = null, MarketingAssetKind? kind = null,
        Guid? campaignId = null, CancellationToken ct = default)
    {
        var q = _db.MarketingAssets.AsNoTracking().AsQueryable();
        if (kind is MarketingAssetKind k) { q = q.Where(a => a.Kind == k); }
        if (campaignId is Guid cid) { q = q.Where(a => a.CampaignId == cid); }
        var medios = await q.OrderByDescending(a => a.CreatedAt).ToListAsync(ct);
        var usos = await _db.MarketingPostAssets.AsNoTracking()
            .GroupBy(x => x.AssetId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var porMedio = usos.ToDictionary(x => x.Key, x => x.N);
        var lista = medios.Select(a => Map(a, porMedio.TryGetValue(a.Id, out var n) ? n : 0));
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var t = buscar.Trim();
            lista = lista.Where(a => Contiene(a.FileName, t) || Contiene(a.Descripcion, t) || Contiene(a.Etiquetas, t));
        }
        return lista.ToList();
    }

    public async Task<MarketingResult> SubirMedioAsync(Stream content, string fileName, string? contentType, Guid? campaignId,
        CancellationToken ct = default, string? fileRef2 = null)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var kind = MarketingRules.TipoPorExtension(fileName);
        if (kind is null)
        {
            return MarketingResult.Mal("Formato no admitido. Imagenes: jpg, png, gif o webp. Videos: mp4, m4v, mov o webm.");
        }
        if (campaignId is Guid cid && !await _db.MarketingCampaigns.AnyAsync(c => c.Id == cid, ct)) { campaignId = null; }

        var assetId = Guid.CreateVersion7();
        var nombre = Clip(Path.GetFileName(fileName), 255) ?? "medio";
        StoredFileDto stored;
        int? width = null, height = null;
        try
        {
            if (kind == MarketingAssetKind.Imagen)
            {
                var bytes = await LeerTodoAsync(content, MarketingRules.MaxImagenBytes, ct);
                if (bytes is null) { return MarketingResult.Mal($"La imagen supera {MarketingRules.MaxImagenBytes / (1024 * 1024)} MB."); }
                var mime = MarketingRules.MimeImagen(bytes);
                if (mime is null) { return MarketingResult.Mal("El archivo no es una imagen valida (jpg, png, gif o webp)."); }
                var dims = ImageDimensions.TryRead(bytes);
                width = dims?.Width;
                height = dims?.Height;
                stored = await _files.SaveAsync(new FileStorageSaveRequest(MarketingRules.FileModule, assetId.ToString("N"), fileRef2,
                    nombre, mime, bytes), ct);
            }
            else
            {
                stored = await _files.SaveStreamAsync(new FileStorageStreamSaveRequest(MarketingRules.FileModule, assetId.ToString("N"), fileRef2,
                    nombre, MarketingRules.MimeVideo(nombre), new LimitedReadStream(content, MarketingRules.MaxVideoBytes)), ct);
            }
        }
        catch (FileTooLargeException ex)
        {
            return MarketingResult.Mal($"El archivo supera el limite de {ex.Limit / (1024 * 1024)} MB.");
        }

        var asset = new MarketingAsset
        {
            Id = assetId,
            TenantId = tenantId,
            StoredFileId = stored.Id,
            Kind = kind.Value,
            FileName = nombre,
            MimeType = Clip(stored.ContentType, 120),
            SizeBytes = stored.SizeBytes,
            Width = width,
            Height = height,
            CampaignId = campaignId,
            Descripcion = Clip(Path.GetFileNameWithoutExtension(nombre).Replace('_', ' ').Replace('-', ' '), 500),
            CreatedByName = await NombreActualAsync(ct)
        };
        _db.MarketingAssets.Add(asset);
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(asset.Id);
    }

    public async Task<MarketingResult> ActualizarMedioAsync(Guid id, string? descripcion, string? etiquetas, Guid? campaignId,
        CancellationToken ct = default)
    {
        var a = await _db.MarketingAssets.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) { return MarketingResult.Mal("El medio no existe."); }
        if (campaignId is Guid cid && !await _db.MarketingCampaigns.AnyAsync(c => c.Id == cid, ct)) { campaignId = null; }
        a.Descripcion = Clip(descripcion, 500);
        a.Etiquetas = Clip(etiquetas, 300);
        a.CampaignId = campaignId;
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(id);
    }

    public async Task<MarketingResult> EliminarMedioAsync(Guid id, CancellationToken ct = default)
    {
        var a = await _db.MarketingAssets.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) { return MarketingResult.Mal("El medio no existe."); }
        var vinculos = await _db.MarketingPostAssets.Where(x => x.AssetId == id).ToListAsync(ct);
        var postIds = vinculos.Select(v => v.PostId).Distinct().ToList();
        var posts = await _db.MarketingPosts.AsNoTracking().Where(p => postIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Titulo, p.Status }).ToListAsync(ct);
        var programada = posts.FirstOrDefault(p => p.Status == MarketingPostStatus.Programado);
        if (programada is not null)
        {
            return MarketingResult.Mal($"El medio esta en la pieza programada \"{programada.Titulo}\". Cancela su publicacion o quita el medio primero.");
        }
        // Se suelta de las piezas no publicadas; las publicadas conservan su historia. El binario se conserva.
        var publicadas = posts.Where(p => p.Status == MarketingPostStatus.Publicado).Select(p => p.Id).ToHashSet();
        foreach (var v in vinculos.Where(v => !publicadas.Contains(v.PostId))) { _db.MarketingPostAssets.Remove(v); }
        a.IsDeleted = true;
        a.DeletedAt = _clock.GetUtcNow();
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(id);
    }

    // ============================================ Piezas ============================================

    public async Task<IReadOnlyList<MarketingPostCardDto>> TableroAsync(Guid? campaignId = null, string? buscar = null,
        bool incluirArchivadas = false, CancellationToken ct = default)
    {
        var q = _db.MarketingPosts.AsNoTracking().AsQueryable();
        if (!incluirArchivadas) { q = q.Where(p => p.Status != MarketingPostStatus.Archivado); }
        if (campaignId is Guid cid) { q = q.Where(p => p.CampaignId == cid); }
        var posts = await q.OrderBy(p => p.Orden).ThenByDescending(p => p.CreatedAt).ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var t = buscar.Trim();
            posts = posts.Where(p => Contiene(p.Titulo, t) || Contiene(p.Texto, t) || Contiene(p.Hashtags, t)).ToList();
        }
        if (posts.Count == 0) { return Array.Empty<MarketingPostCardDto>(); }

        var ids = posts.Select(p => p.Id).ToList();
        var medios = await (from pa in _db.MarketingPostAssets.AsNoTracking()
                            join a in _db.MarketingAssets.AsNoTracking() on pa.AssetId equals a.Id
                            where ids.Contains(pa.PostId)
                            orderby pa.Orden
                            select new { pa.PostId, a.StoredFileId, a.Kind }).ToListAsync(ct);
        var pubs = await _db.MarketingPublications.AsNoTracking().Where(x => ids.Contains(x.PostId))
            .Select(x => new { x.PostId, x.Status, x.ScheduledAtUtc, x.Channel }).ToListAsync(ct);
        var campanas = await _db.MarketingCampaigns.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);

        return posts.Select(p =>
        {
            var mis = medios.Where(m => m.PostId == p.Id).ToList();
            var portada = mis.FirstOrDefault();
            var misPubs = pubs.Where(x => x.PostId == p.Id).ToList();
            var proxima = misPubs.Where(x => x.Status == MarketingPublicationStatus.Programada)
                .Select(x => (DateTimeOffset?)x.ScheduledAtUtc).OrderBy(x => x).FirstOrDefault();
            MarketingCampaign? camp = p.CampaignId is Guid c && campanas.TryGetValue(c, out var cc) ? cc : null;
            return new MarketingPostCardDto(p.Id, p.Titulo, p.Texto, p.Status, p.CampaignId, camp?.Nombre, camp?.Color,
                p.ResponsableNombre, p.FechaObjetivo, p.Orden, portada?.StoredFileId, portada?.Kind, mis.Count, proxima,
                misPubs.Count(x => x.Status == MarketingPublicationStatus.Fallida),
                misPubs.Where(x => x.Status != MarketingPublicationStatus.Cancelada).Select(x => x.Channel).Distinct().ToList(),
                p.Version);
        }).ToList();
    }

    public async Task<MarketingPostDetailDto?> DetalleAsync(Guid id, CancellationToken ct = default)
    {
        var p = await _db.MarketingPosts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) { return null; }
        var medios = await (from pa in _db.MarketingPostAssets.AsNoTracking()
                            join a in _db.MarketingAssets.AsNoTracking() on pa.AssetId equals a.Id
                            where pa.PostId == id
                            orderby pa.Orden
                            select a).ToListAsync(ct);
        var pubs = await ListarPublicacionesCoreAsync(_db.MarketingPublications.AsNoTracking().Where(x => x.PostId == id), ct);
        var eventos = await _db.MarketingPostEvents.AsNoTracking().Where(e => e.PostId == id)
            .OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id).Take(100)
            .Select(e => new MarketingEventDto(e.CreatedAt, e.Tipo, e.Detalle, e.ActorNombre)).ToListAsync(ct);
        return new MarketingPostDetailDto(p.Id, p.Titulo, p.Texto, p.Hashtags, p.Enlace, p.Status, p.CampaignId,
            p.ResponsableUserId, p.ResponsableNombre, p.FechaObjetivo, p.ColorFondo, p.PublicadoAt, p.CreatedByName,
            p.CreatedAt, p.Version, medios.Select(a => Map(a, 0)).ToList(), pubs, eventos);
    }

    public async Task<MarketingResult> GuardarPiezaAsync(GuardarPiezaRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var titulo = Clip(req.Titulo, 200);
        if (titulo is null) { return MarketingResult.Mal("La pieza necesita un titulo."); }
        var actor = await NombreActualAsync(ct);

        MarketingPost p;
        var nueva = req.Id is null;
        if (req.Id is Guid id)
        {
            var existente = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (existente is null) { return MarketingResult.Mal("La pieza no existe."); }
            if (req.Version is long v && existente.Version != v)
            {
                return MarketingResult.Mal("Otra persona cambio esta pieza mientras la editabas. Recarga para ver la version actual.");
            }
            p = existente;
        }
        else
        {
            var inicial = req.StatusInicial is MarketingPostStatus s && MarketingRules.Manuales.Contains(s) ? s : MarketingPostStatus.Idea;
            var maxOrden = await _db.MarketingPosts.Where(x => x.Status == inicial).Select(x => (int?)x.Orden).MaxAsync(ct) ?? 0;
            p = new MarketingPost { TenantId = tenantId, Status = inicial, Orden = maxOrden + 1, CreatedByName = actor };
            _db.MarketingPosts.Add(p);
        }

        p.Titulo = titulo;
        p.Texto = Clip(req.Texto, 4000);
        p.Hashtags = Clip(req.Hashtags, 500);
        p.Enlace = Clip(req.Enlace, 500);
        p.FechaObjetivo = req.FechaObjetivo;
        p.ColorFondo = ColorValido(req.ColorFondo);
        p.CampaignId = req.CampaignId is Guid cid && await _db.MarketingCampaigns.AnyAsync(c => c.Id == cid, ct) ? cid : null;
        if (req.ResponsableUserId is Guid uid)
        {
            var u = (await UsuariosAsync(ct)).FirstOrDefault(x => x.Id == uid);
            p.ResponsableUserId = u?.Id;
            p.ResponsableNombre = Clip(u?.Nombre, 150);
        }
        else
        {
            p.ResponsableUserId = null;
            p.ResponsableNombre = null;
        }

        // Medios: se reemplaza la lista por la dada (solo medios vivos del tenant), en ese orden.
        var pedidos = (req.AssetIds ?? Array.Empty<Guid>()).Distinct().Take(10).ToList();
        var validos = await _db.MarketingAssets.AsNoTracking().Where(a => pedidos.Contains(a.Id)).Select(a => a.Id).ToListAsync(ct);
        var actuales = nueva ? new List<MarketingPostAsset>() : await _db.MarketingPostAssets.Where(x => x.PostId == p.Id).ToListAsync(ct);
        foreach (var v in actuales) { _db.MarketingPostAssets.Remove(v); }
        var orden = 0;
        foreach (var assetId in pedidos.Where(validos.Contains))
        {
            _db.MarketingPostAssets.Add(new MarketingPostAsset { TenantId = tenantId, PostId = p.Id, AssetId = assetId, Orden = orden++ });
        }

        AddEvento(tenantId, p.Id, nueva ? "creada" : "editada",
            nueva ? $"Pieza creada en {MarketingRules.Etiqueta(p.Status)}." : "Contenido actualizado.", actor);
        return await GuardarConConcurrenciaAsync(p.Id, ct);
    }

    public async Task<MarketingResult> MoverAsync(Guid id, MarketingPostStatus destino, long version, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var p = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) { return MarketingResult.Mal("La pieza no existe."); }
        if (p.Version != version)
        {
            return MarketingResult.Mal("Otra persona cambio esta pieza. Recarga el tablero.");
        }
        var error = MarketingRules.ValidarMovimiento(p.Status, destino);
        if (error is not null) { return MarketingResult.Mal(error); }
        if (p.Status == destino) { return MarketingResult.Bien(id); }
        var desde = p.Status;
        p.Status = destino;
        p.Orden = (await _db.MarketingPosts.Where(x => x.Status == destino).Select(x => (int?)x.Orden).MaxAsync(ct) ?? 0) + 1;
        AddEvento(tenantId, id, "estado", $"{MarketingRules.Etiqueta(desde)} -> {MarketingRules.Etiqueta(destino)}", await NombreActualAsync(ct));
        return await GuardarConConcurrenciaAsync(id, ct);
    }

    public async Task<MarketingResult> MarcarPublicadaAsync(Guid id, string? nota, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var p = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) { return MarketingResult.Mal("La pieza no existe."); }
        if (p.Status is not (MarketingPostStatus.Listo or MarketingPostStatus.Programado))
        {
            return MarketingResult.Mal("Solo una pieza en Listo (o Programado) se puede marcar como publicada.");
        }
        if (p.Status == MarketingPostStatus.Programado)
        {
            var pendientes = await _db.MarketingPublications
                .Where(x => x.PostId == id && (x.Status == MarketingPublicationStatus.Programada || x.Status == MarketingPublicationStatus.Fallida))
                .ToListAsync(ct);
            if (await _db.MarketingPublications.AnyAsync(x => x.PostId == id && x.Status == MarketingPublicationStatus.Publicando, ct))
            {
                return MarketingResult.Mal("La pieza se esta publicando en este momento. Espera a que termine.");
            }
            foreach (var x in pendientes)
            {
                x.Status = MarketingPublicationStatus.Cancelada;
                x.Error = "Cancelada al marcar la pieza como publicada a mano.";
            }
        }
        p.Status = MarketingPostStatus.Publicado;
        p.PublicadoAt = _clock.GetUtcNow();
        AddEvento(tenantId, id, "publicada_manual", Clip(string.IsNullOrWhiteSpace(nota) ? "Marcada como publicada a mano." : nota, 1000),
            await NombreActualAsync(ct));
        return await GuardarConConcurrenciaAsync(id, ct);
    }

    public async Task<MarketingResult> EliminarPiezaAsync(Guid id, CancellationToken ct = default)
    {
        var p = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) { return MarketingResult.Mal("La pieza no existe."); }
        if (await _db.MarketingPublications.AnyAsync(x => x.PostId == id && x.Status == MarketingPublicationStatus.Publicando, ct))
        {
            return MarketingResult.Mal("La pieza se esta publicando en este momento. Espera a que termine.");
        }
        var pendientes = await _db.MarketingPublications
            .Where(x => x.PostId == id && (x.Status == MarketingPublicationStatus.Programada || x.Status == MarketingPublicationStatus.Fallida))
            .ToListAsync(ct);
        foreach (var x in pendientes)
        {
            x.Status = MarketingPublicationStatus.Cancelada;
            x.Error = "Cancelada al eliminar la pieza.";
        }
        p.IsDeleted = true;
        p.DeletedAt = _clock.GetUtcNow();
        if (_tenant.TenantId is Guid tenantId) { AddEvento(tenantId, id, "eliminada", "Pieza eliminada.", await NombreActualAsync(ct)); }
        return await GuardarConConcurrenciaAsync(id, ct);
    }

    // ============================================ Publicaciones ============================================

    public async Task<MarketingResult> ProgramarAsync(ProgramarPublicacionRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var p = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == req.PostId, ct);
        if (p is null) { return MarketingResult.Mal("La pieza no existe."); }
        if (!MarketingRules.Programable(p.Status))
        {
            return MarketingResult.Mal("Solo se programan piezas en Listo (o ya publicadas, para otra red). Termina la pieza y muevela a Listo.");
        }

        // Validacion del contenido contra el canal (texto compuesto + medios en orden).
        var medios = await (from pa in _db.MarketingPostAssets.AsNoTracking()
                            join a in _db.MarketingAssets.AsNoTracking() on pa.AssetId equals a.Id
                            where pa.PostId == p.Id
                            orderby pa.Orden
                            select new MarketingPublishItem(a.Kind, a.StoredFileId, a.FileName, a.MimeType, a.SizeBytes)).ToListAsync(ct);
        var textoCanal = Clip(req.TextoCanal, 4000);
        var texto = MarketingRules.ComponerTexto(textoCanal ?? p.Texto, p.Hashtags, p.Enlace);
        var formato = MarketingRules.EsMeta(req.Channel) ? req.Formato ?? MarketingPublicationFormat.Feed : (MarketingPublicationFormat?)null;
        var error = MarketingRules.ValidarParaCanal(req.Channel, formato, texto, medios);
        if (error is not null) { return MarketingResult.Mal(error); }

        // ADR-0227: Facebook/Instagram publican por una pagina conectada de la empresa.
        Guid? metaConnId = null;
        IReadOnlyList<string> promesas = Array.Empty<string>();
        if (MarketingRules.EsMeta(req.Channel))
        {
            if (req.MetaConnectionId is not Guid cid) { return MarketingResult.Mal("Elige la pagina conectada que publica."); }
            var conn = await _db.MarketingMetaConnections.AsNoTracking().Where(c => c.Id == cid)
                .Select(c => new { c.IgUserId, c.RevisarPromesasSalud }).FirstOrDefaultAsync(ct);
            if (conn is null) { return MarketingResult.Mal("La pagina no esta conectada. Conectala en la pestana Conexiones."); }
            if (req.Channel == MarketingChannel.Instagram && conn.IgUserId is null)
            {
                return MarketingResult.Mal("Esa pagina no tiene una cuenta profesional de Instagram vinculada.");
            }
            metaConnId = cid;
            if (conn.RevisarPromesasSalud) { promesas = MarketingRules.DetectarPromesasSalud(texto); }
        }

        // ADR-0229: TikTok publica por una cuenta conectada, con las opciones que eligio el usuario.
        Guid? tikTokConnId = null;
        string? opcionesCanal = null;
        if (MarketingRules.EsTikTok(req.Channel))
        {
            if (req.TikTokConnectionId is not Guid tid) { return MarketingResult.Mal("Elige la cuenta de TikTok que publica."); }
            var tt = await _db.MarketingTikTokConnections.AsNoTracking().Where(c => c.Id == tid)
                .Select(c => new { c.RevisarPromesasSalud }).FirstOrDefaultAsync(ct);
            if (tt is null) { return MarketingResult.Mal("La cuenta de TikTok no esta conectada. Conectala en la pestana Conexiones."); }
            if (req.TikTok is null) { return MarketingResult.Mal("Elige las opciones de TikTok (quien puede verla y demas)."); }
            var errTt = req.TikTok.Validar(null);
            if (errTt is not null) { return MarketingResult.Mal(errTt); }
            tikTokConnId = tid;
            opcionesCanal = req.TikTok.ToJson();
            if (tt.RevisarPromesasSalud) { promesas = MarketingRules.DetectarPromesasSalud(texto); }
        }

        Guid? lineId = null;
        if (req.Channel == MarketingChannel.WhatsAppEstado)
        {
            if (req.WhatsAppLineId is not Guid lid) { return MarketingResult.Mal("Elige la linea de WhatsApp (Evolution) que publica el estado."); }
            var linea = await _db.WhatsAppLines.AsNoTracking().Where(l => l.Id == lid).Select(l => new { l.Provider }).FirstOrDefaultAsync(ct);
            if (linea is null) { return MarketingResult.Mal("La linea de WhatsApp no existe."); }
            if (linea.Provider != WhatsAppProvider.Evolution)
            {
                return MarketingResult.Mal("Los estados solo se publican desde lineas Evolution (Meta, YCloud y Gupshup no permiten estados).");
            }
            lineId = lid;
        }

        var ahora = _clock.GetUtcNow();
        DateTimeOffset cuando;
        if (req.FechaHoraLocal is DateTime local)
        {
            var tz = await ZonaAsync(ct);
            var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz);
            cuando = new DateTimeOffset(utc, TimeSpan.Zero);
            if (cuando < ahora.AddMinutes(-1)) { return MarketingResult.Mal("Esa fecha y hora ya pasaron. Elige una futura o usa \"Publicar ahora\"."); }
        }
        else
        {
            cuando = ahora;
        }

        var actor = await NombreActualAsync(ct);
        var pub = new MarketingPublication
        {
            TenantId = tenantId,
            PostId = p.Id,
            Channel = req.Channel,
            WhatsAppLineId = lineId,
            MetaConnectionId = metaConnId,
            TikTokConnectionId = tikTokConnId,
            OpcionesCanal = opcionesCanal,
            Formato = formato,
            ScheduledAtUtc = cuando,
            TextoCanal = textoCanal,
            CreatedByName = actor,
            // Promesas de salud con revision activa: espera la aprobacion humana antes de entrar a la cola.
            Status = promesas.Count > 0 ? MarketingPublicationStatus.RequiereRevision : MarketingPublicationStatus.Programada
        };
        _db.MarketingPublications.Add(pub);
        var desde = p.Status;
        p.Status = MarketingPostStatus.Programado;
        var tzEvt = await ZonaAsync(ct);
        var canalTxt = MarketingRules.Etiqueta(req.Channel) + (formato is { } f && f != MarketingPublicationFormat.Feed ? $" ({MarketingRules.Etiqueta(f)})" : string.Empty);
        AddEvento(tenantId, p.Id, "programada",
            $"{canalTxt} para {TimeZoneInfo.ConvertTime(cuando, tzEvt):yyyy-MM-dd HH:mm}"
            + (desde != p.Status ? $" ({MarketingRules.Etiqueta(desde)} -> Programado)" : string.Empty), actor);
        if (promesas.Count > 0)
        {
            AddEvento(tenantId, p.Id, "revision",
                $"{canalTxt}: requiere revision humana. El texto menciona: {string.Join(", ", promesas)}.", actor);
        }
        var r = await GuardarConConcurrenciaAsync(p.Id, ct);
        return r.Ok ? MarketingResult.Bien(pub.Id) : r;
    }

    public async Task<MarketingResult> CancelarPublicacionAsync(Guid publicationId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var pub = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == publicationId, ct);
        if (pub is null) { return MarketingResult.Mal("La publicacion no existe."); }
        if (pub.Status is not (MarketingPublicationStatus.Programada or MarketingPublicationStatus.Fallida or MarketingPublicationStatus.RequiereRevision))
        {
            return MarketingResult.Mal($"No se puede cancelar una publicacion {MarketingRules.Etiqueta(pub.Status).ToLowerInvariant()}.");
        }
        pub.Status = MarketingPublicationStatus.Cancelada;
        var p = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == pub.PostId, ct);
        if (p is not null)
        {
            await RecalcularEstadoAsync(p, publicationId, MarketingPublicationStatus.Cancelada, ct);
            AddEvento(tenantId, p.Id, "cancelada", $"{MarketingRules.Etiqueta(pub.Channel)} cancelada.", await NombreActualAsync(ct));
        }
        return await GuardarConConcurrenciaAsync(pub.PostId, ct);
    }

    public async Task<MarketingResult> ReintentarPublicacionAsync(Guid publicationId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var pub = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == publicationId, ct);
        if (pub is null) { return MarketingResult.Mal("La publicacion no existe."); }
        if (pub.Status != MarketingPublicationStatus.Fallida) { return MarketingResult.Mal("Solo se reintenta una publicacion fallida."); }
        pub.Status = MarketingPublicationStatus.Programada;
        pub.ScheduledAtUtc = _clock.GetUtcNow();
        pub.Error = null;
        AddEvento(tenantId, pub.PostId, "reintento",
            $"{MarketingRules.Etiqueta(pub.Channel)}: reintento (continua desde la parte {pub.PartesPublicadas + 1}).", await NombreActualAsync(ct));
        return await GuardarConConcurrenciaAsync(pub.PostId, ct);
    }

    public async Task<MarketingResult> AprobarRevisionAsync(Guid publicationId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var pub = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == publicationId, ct);
        if (pub is null) { return MarketingResult.Mal("La publicacion no existe."); }
        if (pub.Status != MarketingPublicationStatus.RequiereRevision) { return MarketingResult.Mal("La publicacion no esta esperando revision."); }
        pub.Status = MarketingPublicationStatus.Programada;
        var ahora = _clock.GetUtcNow();
        if (pub.ScheduledAtUtc < ahora) { pub.ScheduledAtUtc = ahora; }
        AddEvento(tenantId, pub.PostId, "revision",
            $"{MarketingRules.Etiqueta(pub.Channel)}: revision aprobada; vuelve a la cola de publicacion.", await NombreActualAsync(ct));
        return await GuardarConConcurrenciaAsync(pub.PostId, ct);
    }

    public async Task<IReadOnlyList<MarketingPublicationDto>> ListarPublicacionesAsync(DateTimeOffset? desdeUtc = null,
        DateTimeOffset? hastaUtc = null, CancellationToken ct = default)
    {
        var q = _db.MarketingPublications.AsNoTracking().AsQueryable();
        if (desdeUtc is DateTimeOffset d) { q = q.Where(x => x.ScheduledAtUtc >= d); }
        if (hastaUtc is DateTimeOffset h) { q = q.Where(x => x.ScheduledAtUtc < h); }
        return await ListarPublicacionesCoreAsync(q, ct);
    }

    private async Task<List<MarketingPublicationDto>> ListarPublicacionesCoreAsync(IQueryable<MarketingPublication> q, CancellationToken ct)
    {
        var pubs = await q.OrderByDescending(x => x.ScheduledAtUtc).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(500).ToListAsync(ct);
        if (pubs.Count == 0) { return new List<MarketingPublicationDto>(); }
        var postIds = pubs.Select(x => x.PostId).Distinct().ToList();
        var posts = await _db.MarketingPosts.AsNoTracking()
            .Where(p => postIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Titulo, p.CampaignId }).ToDictionaryAsync(p => p.Id, ct);
        var campanas = await _db.MarketingCampaigns.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Color, ct);
        var lineIds = pubs.Where(x => x.WhatsAppLineId != null).Select(x => x.WhatsAppLineId!.Value).Distinct().ToList();
        var lineas = await _db.WhatsAppLines.AsNoTracking().Where(l => lineIds.Contains(l.Id))
            .Select(l => new { l.Id, l.InstanceName, l.PhoneNumber }).ToDictionaryAsync(l => l.Id, ct);
        var pubIds = pubs.Select(x => x.Id).ToList();
        var vistas = await _db.MarketingPublicationViews.AsNoTracking().Where(v => pubIds.Contains(v.PublicationId))
            .GroupBy(v => v.PublicationId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var cifras = await _db.MarketingPublicationStats.AsNoTracking().Where(s => pubIds.Contains(s.PublicationId))
            .ToDictionaryAsync(s => s.PublicationId, s => new MarketingCifrasDto(s.Vistas, s.Alcance, s.MeGusta, s.Comentarios,
                s.Compartidos, s.Guardados, s.ActualizadoAtUtc, s.Error), ct);
        // ADR-0227: nombre de la cuenta de Meta (pagina o @instagram) en la misma columna que la linea de WhatsApp.
        var connIds = pubs.Where(x => x.MetaConnectionId != null).Select(x => x.MetaConnectionId!.Value).Distinct().ToList();
        var cuentas = connIds.Count == 0
            ? new Dictionary<Guid, (string PageName, string? IgUsername)>()
            : (await _db.MarketingMetaConnections.AsNoTracking().Where(c => connIds.Contains(c.Id))
                .Select(c => new { c.Id, c.PageName, c.IgUsername }).ToListAsync(ct))
                .ToDictionary(c => c.Id, c => (c.PageName, c.IgUsername));
        var ttIds = pubs.Where(x => x.TikTokConnectionId != null).Select(x => x.TikTokConnectionId!.Value).Distinct().ToList();
        var cuentasTt = ttIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _db.MarketingTikTokConnections.AsNoTracking().Where(c => ttIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Username, c.DisplayName }).ToListAsync(ct))
                .ToDictionary(c => c.Id, c => string.IsNullOrWhiteSpace(c.Username) ? c.DisplayName : "@" + c.Username);
        return pubs.Select(x =>
        {
            posts.TryGetValue(x.PostId, out var post);
            string? lineaNombre = x.WhatsAppLineId is Guid lid && lineas.TryGetValue(lid, out var l)
                ? (string.IsNullOrWhiteSpace(l.PhoneNumber) ? l.InstanceName : $"{l.InstanceName} ({l.PhoneNumber})")
                : null;
            if (x.MetaConnectionId is Guid mc && cuentas.TryGetValue(mc, out var cuenta))
            {
                lineaNombre = x.Channel == MarketingChannel.Instagram && cuenta.IgUsername is not null ? "@" + cuenta.IgUsername : cuenta.PageName;
            }
            if (x.TikTokConnectionId is Guid tc && cuentasTt.TryGetValue(tc, out var cuentaTt)) { lineaNombre = cuentaTt; }
            string? color = post?.CampaignId is Guid cid && campanas.TryGetValue(cid, out var col) ? col : null;
            return new MarketingPublicationDto(x.Id, x.PostId, post?.Titulo ?? "(pieza eliminada)", x.Channel, x.WhatsAppLineId,
                lineaNombre, x.ScheduledAtUtc, x.Status, x.Intentos, x.PublicadaAtUtc, x.Error, x.PartesPublicadas, x.TextoCanal,
                post?.CampaignId, color, vistas.TryGetValue(x.Id, out var nv) ? nv : 0, x.MetaConnectionId, x.Formato, x.Permalink,
                x.TikTokConnectionId, cifras.GetValueOrDefault(x.Id));
        }).ToList();
    }

    public async Task<IReadOnlyList<MarketingViewerDto>> ListarVistasAsync(Guid publicationId, CancellationToken ct = default)
    {
        var vistas = await _db.MarketingPublicationViews.AsNoTracking().Where(v => v.PublicationId == publicationId)
            .OrderByDescending(v => v.VistoAtUtc).Take(2000).ToListAsync(ct);
        if (vistas.Count == 0) { return new List<MarketingViewerDto>(); }
        // Nombre desde las conversaciones de la empresa: por jid exacto (cubre @lid) o por telefono.
        var jids = vistas.Select(v => v.ViewerJid).Distinct().ToList();
        var phones = vistas.Where(v => v.ViewerPhone != null).Select(v => v.ViewerPhone!).Distinct().ToList();
        var convs = await _db.Conversations.AsNoTracking()
            .Where(c => c.ContactName != null && ((c.RemoteJid != null && jids.Contains(c.RemoteJid)) || phones.Contains(c.ContactPhone)))
            .Select(c => new { c.RemoteJid, c.ContactPhone, c.ContactName, c.LastMessageAt }).ToListAsync(ct);
        var porJid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var porTel = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var c in convs.OrderByDescending(c => c.LastMessageAt))
        {
            if (c.RemoteJid != null) { porJid.TryAdd(c.RemoteJid, c.ContactName!); }
            porTel.TryAdd(c.ContactPhone, c.ContactName!);
        }
        // Sin conversacion: se busca el telefono en el Directorio (empresas y sus contactos).
        var sinNombre = vistas.Where(v => v.ViewerPhone != null && !porJid.ContainsKey(v.ViewerJid) && !porTel.ContainsKey(v.ViewerPhone!))
            .Select(v => v.ViewerPhone!).Distinct().Take(100).ToList();
        foreach (var tel in sinNombre)
        {
            var nombreDir = await NombreEnDirectorioAsync(tel, ct);
            if (nombreDir != null) { porTel.TryAdd(tel, nombreDir); }
        }
        return vistas.Select(v =>
        {
            string? nombre = porJid.TryGetValue(v.ViewerJid, out var n1) ? n1
                : v.ViewerPhone != null && porTel.TryGetValue(v.ViewerPhone, out var n2) ? n2 : null;
            return new MarketingViewerDto(v.ViewerJid, v.ViewerPhone, nombre, v.VistoAtUtc);
        }).ToList();
    }

    /// <summary>
    /// Nombre del Directorio para un telefono en digitos con indicativo ("573001112233"). El Directorio guarda el
    /// telefono en texto libre ("+57 300 111 2233", "3001112233"): prefiltro LIKE por los ultimos 4 digitos y
    /// comparacion exacta en memoria por los ultimos 10. Primero el contacto de una empresa, luego la empresa.
    /// </summary>
    private async Task<string?> NombreEnDirectorioAsync(string telefono, CancellationToken ct)
    {
        var digits = new string(telefono.Where(char.IsDigit).ToArray());
        if (digits.Length < 7) { return null; }
        var cola = digits.Length > 10 ? digits[^10..] : digits;
        var corto = digits[^4..];
        bool Coincide(string? t)
        {
            var d = new string((t ?? string.Empty).Where(char.IsDigit).ToArray());
            // Mas corto que la cola solo desde 8 digitos: un fijo de 7 coincide con el final del celular de otra persona.
            return d.EndsWith(cola, StringComparison.Ordinal) || (d.Length >= 8 && cola.EndsWith(d, StringComparison.Ordinal));
        }

        var contactos = await _db.TerceroContactos.AsNoTracking()
            .Where(c => c.Telefono != null && c.Telefono.Contains(corto))
            .Select(c => new { c.Nombre, c.Telefono, Empresa = c.Tercero != null ? c.Tercero.Nombre : null })
            .Take(200).ToListAsync(ct);
        var contacto = contactos.FirstOrDefault(c => Coincide(c.Telefono));
        if (contacto != null)
        {
            return string.IsNullOrWhiteSpace(contacto.Empresa) ? contacto.Nombre : contacto.Nombre + " (" + contacto.Empresa + ")";
        }
        var terceros = await _db.Terceros.AsNoTracking()
            .Where(t => t.Telefono != null && t.Telefono.Contains(corto))
            .Select(t => new { t.Nombre, t.Telefono })
            .Take(200).ToListAsync(ct);
        return terceros.FirstOrDefault(t => Coincide(t.Telefono))?.Nombre;
    }

    // ============================================ Opciones ============================================

    public async Task<IReadOnlyList<MarketingLineOptionDto>> LineasEstadoAsync(CancellationToken ct = default)
        => await _db.WhatsAppLines.AsNoTracking()
            .Where(l => l.Provider == WhatsAppProvider.Evolution)
            .OrderBy(l => l.InstanceName)
            .Select(l => new MarketingLineOptionDto(l.Id, l.InstanceName, l.PhoneNumber, l.Status == WhatsAppLineStatus.Connected))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MarketingUserOptionDto>> UsuariosAsync(CancellationToken ct = default)
    {
        var usuarios = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.Status == PlatformUserStatus.Active && u.ExternalPortal == null)
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
            .ToListAsync(ct);
        return usuarios.Select(u => new MarketingUserOptionDto(u.Id, string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre!))
            .OrderBy(u => u.Nombre, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private TimeZoneInfo? _zona;

    public async Task<TimeZoneInfo> ZonaAsync(CancellationToken ct = default)
    {
        if (_zona is not null) { return _zona; }
        string? tzId = null;
        if (_tenant.TenantId is Guid t)
        {
            tzId = await _db.Tenants.AsNoTracking().Where(x => x.Id == t).Select(x => x.TimeZoneId).FirstOrDefaultAsync(ct);
        }
        _zona = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        return _zona;
    }

    // ============================================ Internos ============================================

    /// <summary>
    /// Recalcula el estado de la pieza con su cola, considerando el cambio aun no guardado de una publicacion.
    /// </summary>
    private async Task RecalcularEstadoAsync(MarketingPost p, Guid cambiadaId, MarketingPublicationStatus nuevoEstado, CancellationToken ct)
    {
        var estados = await _db.MarketingPublications.AsNoTracking().Where(x => x.PostId == p.Id)
            .Select(x => new { x.Id, x.Status }).ToListAsync(ct);
        var efectivos = estados.Select(x => x.Id == cambiadaId ? nuevoEstado : x.Status);
        p.Status = MarketingRules.EstadoSegunPublicaciones(p.Status, efectivos, p.PublicadoAt is not null);
    }

    private void AddEvento(Guid tenantId, Guid postId, string tipo, string? detalle, string? actor)
        => _db.MarketingPostEvents.Add(new MarketingPostEvent
        {
            TenantId = tenantId,
            PostId = postId,
            Tipo = Clip(tipo, 40) ?? "evento",
            Detalle = Clip(detalle, 1000),
            ActorNombre = Clip(actor, 150)
        });

    private async Task<MarketingResult> GuardarConConcurrenciaAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return MarketingResult.Bien(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MarketingResult.Mal("Otra persona (o la cola de publicacion) cambio esta pieza al mismo tiempo. Recarga e intenta de nuevo.");
        }
    }

    private async Task<string?> NombreActualAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid platformUserId) { return null; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.PlatformUserId == platformUserId)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
        return u is null ? null : Clip(string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, 150);
    }

    private static MarketingAssetDto Map(MarketingAsset a, int usos)
        => new(a.Id, a.StoredFileId, a.Kind, a.FileName, a.MimeType, a.SizeBytes, a.Width, a.Height, a.Descripcion, a.Etiquetas,
            a.CampaignId, a.CreatedAt, a.CreatedByName, usos);

    private static bool Contiene(string? s, string t) => s is not null && s.Contains(t, StringComparison.OrdinalIgnoreCase);

    internal static string? Clip(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var t = s.Trim();
        return t.Length > max ? t[..max] : t;
    }

    /// <summary>Color hex #RGB o #RRGGBB; null si no es valido.</summary>
    internal static string? ColorValido(string? c)
    {
        if (string.IsNullOrWhiteSpace(c)) { return null; }
        var t = c.Trim();
        if (t[0] != '#' || (t.Length != 4 && t.Length != 7)) { return null; }
        return t.Skip(1).All(Uri.IsHexDigit) ? t.ToUpperInvariant() : null;
    }

    private static async Task<byte[]?> LeerTodoAsync(Stream s, long max, CancellationToken ct)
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

    /// <summary>Lanzada por <see cref="LimitedReadStream"/> al pasar el tope de una subida.</summary>
    private sealed class FileTooLargeException(long limit) : Exception("Archivo muy grande.")
    {
        public long Limit { get; } = limit;
    }

    /// <summary>Stream de solo lectura que corta (excepcion) si se leen mas de <c>max</c> bytes.</summary>
    private sealed class LimitedReadStream(Stream inner, long max) : Stream
    {
        private long _read;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _read; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => Track(inner.Read(buffer, offset, count));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => Track(await inner.ReadAsync(buffer, cancellationToken));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        private int Track(int n)
        {
            _read += n;
            if (_read > max) { throw new FileTooLargeException(max); }
            return n;
        }
    }
}
