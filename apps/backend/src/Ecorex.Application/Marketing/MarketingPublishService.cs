using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Cola de publicacion del Estudio de contenido (ADR-0217). El worker (MarketingPublishWorker) barre cada minuto
/// los tenants con publicaciones vencidas y llama <see cref="PublishDueForTenantAsync"/> dentro del tenant.
///
/// Garantias:
/// - Una publicacion se "toma" (Programada -> Publicando) con concurrencia optimista antes de llamar al canal: dos
///   ciclos no publican lo mismo.
/// - Una pieza de varios medios avanza parte por parte (<see cref="MarketingPublication.PartesPublicadas"/>); al
///   reintentar continua donde quedo, sin repetir lo ya publicado.
/// - Una publicacion que quedo en Publicando (reinicio del servidor) se marca Fallida tras <see cref="StaleAfter"/>
///   y NO se reintenta sola: el usuario revisa el canal y decide (evita estados duplicados).
/// </summary>
public sealed class MarketingPublishService : IMarketingPublishService
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);
    private const int BatchCap = 10;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IEnumerable<IMarketingChannelPublisher> _publishers;
    private readonly TimeProvider _clock;

    public MarketingPublishService(IApplicationDbContext db, ITenantContext tenant,
        IEnumerable<IMarketingChannelPublisher> publishers, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _publishers = publishers;
        _clock = clock;
    }

    public async Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        // Barrido de PLATAFORMA: solo ids de tenant; el trabajo real corre con el tenant ambiente.
        var stale = nowUtc - StaleAfter;
        return await _db.MarketingPublications.IgnoreQueryFilters().AsNoTracking()
            .Where(x => (x.Status == MarketingPublicationStatus.Programada && x.ScheduledAtUtc <= nowUtc)
                || (x.Status == MarketingPublicationStatus.Publicando && x.UltimoIntentoAtUtc < stale))
            .Select(x => x.TenantId).Distinct().ToListAsync(ct);
    }

    public async Task<int> PublishDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return 0; }
        var procesadas = 0;

        // 1) Publicaciones colgadas en Publicando: a Fallida (sin reintento automatico).
        var stale = nowUtc - StaleAfter;
        var colgadas = await _db.MarketingPublications
            .Where(x => x.Status == MarketingPublicationStatus.Publicando && x.UltimoIntentoAtUtc < stale).ToListAsync(ct);
        foreach (var pub in colgadas)
        {
            pub.Status = MarketingPublicationStatus.Fallida;
            pub.Error = "La publicacion se interrumpio (reinicio del servidor). Revisa el canal antes de reintentar: "
                + $"{pub.PartesPublicadas} parte(s) alcanzaron a salir.";
            await RecalcularPiezaAsync(tenantId, pub, "fallo", pub.Error, ct);
            procesadas++;
        }
        if (colgadas.Count > 0) { await SaveAsync(ct); }

        // 2) Vencidas, en orden de fecha.
        var ids = await _db.MarketingPublications.AsNoTracking()
            .Where(x => x.Status == MarketingPublicationStatus.Programada && x.ScheduledAtUtc <= nowUtc)
            .OrderBy(x => x.ScheduledAtUtc).Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        foreach (var id in ids)
        {
            if (ct.IsCancellationRequested) { break; }
            if (await ProcesarAsync(tenantId, id, ct)) { procesadas++; }
        }
        return procesadas;
    }

    private async Task<bool> ProcesarAsync(Guid tenantId, Guid publicationId, CancellationToken ct)
    {
        var pub = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == publicationId, ct);
        if (pub is null || pub.Status != MarketingPublicationStatus.Programada) { return false; }

        // Tomar la publicacion (concurrencia optimista sobre Version).
        pub.Status = MarketingPublicationStatus.Publicando;
        pub.Intentos++;
        pub.UltimoIntentoAtUtc = _clock.GetUtcNow();
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false; // otro ciclo la tomo
        }

        var post = await _db.MarketingPosts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pub.PostId, ct);
        if (post is null)
        {
            pub.Status = MarketingPublicationStatus.Cancelada;
            pub.Error = "La pieza fue eliminada.";
            await SaveAsync(ct);
            return true;
        }

        var medios = await (from pa in _db.MarketingPostAssets.AsNoTracking()
                            join a in _db.MarketingAssets.AsNoTracking() on pa.AssetId equals a.Id
                            where pa.PostId == post.Id
                            orderby pa.Orden
                            select new MarketingPublishItem(a.Kind, a.StoredFileId, a.FileName, a.MimeType, a.SizeBytes)).ToListAsync(ct);
        var texto = MarketingRules.ComponerTexto(pub.TextoCanal ?? post.Texto, post.Hashtags, post.Enlace);

        MarketingPublishResult result;
        var error = MarketingRules.ValidarParaCanal(pub.Channel, texto, medios);
        var publisher = _publishers.FirstOrDefault(p => p.Channel == pub.Channel);
        if (error is not null)
        {
            result = new MarketingPublishResult(false, pub.PartesPublicadas, Array.Empty<string>(), error);
        }
        else if (publisher is null)
        {
            result = new MarketingPublishResult(false, pub.PartesPublicadas, Array.Empty<string>(),
                $"{MarketingRules.Etiqueta(pub.Channel)} aun no tiene publicador en este servidor.");
        }
        else
        {
            try
            {
                result = await publisher.PublishAsync(new MarketingPublishRequest(pub.Id, pub.Channel, pub.WhatsAppLineId, texto,
                    post.ColorFondo, medios, pub.PartesPublicadas), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result = new MarketingPublishResult(false, pub.PartesPublicadas, Array.Empty<string>(), "Error inesperado del canal: " + ex.Message);
            }
        }

        pub.PartesPublicadas = Math.Max(pub.PartesPublicadas, result.PartesPublicadas);
        if (result.ExternalIds.Count > 0)
        {
            var todos = string.IsNullOrWhiteSpace(pub.ExternalIds) ? result.ExternalIds : pub.ExternalIds.Split(',').Concat(result.ExternalIds);
            pub.ExternalIds = MarketingService.Clip(string.Join(',', todos.Where(s => !string.IsNullOrWhiteSpace(s))), 1000);
        }
        if (result.Ok)
        {
            pub.Status = MarketingPublicationStatus.Publicada;
            pub.PublicadaAtUtc = _clock.GetUtcNow();
            pub.Error = null;
            await RecalcularPiezaAsync(tenantId, pub, "publicada",
                $"{MarketingRules.Etiqueta(pub.Channel)}: publicada ({Math.Max(1, pub.PartesPublicadas)} parte(s)).", ct);
        }
        else
        {
            pub.Status = MarketingPublicationStatus.Fallida;
            pub.Error = MarketingService.Clip(result.Error ?? "El canal no publico la pieza.", 1000);
            await RecalcularPiezaAsync(tenantId, pub, "fallo", $"{MarketingRules.Etiqueta(pub.Channel)}: {pub.Error}", ct);
        }
        await SaveAsync(ct);
        return true;
    }

    /// <summary>Recalcula el estado de la pieza con su cola (incluido el cambio en memoria de <paramref name="cambiada"/>) y deja bitacora.</summary>
    private async Task RecalcularPiezaAsync(Guid tenantId, MarketingPublication cambiada, string tipo, string? detalle, CancellationToken ct)
    {
        var post = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == cambiada.PostId, ct);
        if (post is null) { return; }
        var estados = await _db.MarketingPublications.AsNoTracking().Where(x => x.PostId == post.Id)
            .Select(x => new { x.Id, x.Status }).ToListAsync(ct);
        var efectivos = estados.Select(x => x.Id == cambiada.Id ? cambiada.Status : x.Status);
        var nuevo = MarketingRules.EstadoSegunPublicaciones(post.Status, efectivos);
        if (nuevo == MarketingPostStatus.Publicado && post.Status != MarketingPostStatus.Publicado)
        {
            post.PublicadoAt = _clock.GetUtcNow();
        }
        post.Status = nuevo;
        _db.MarketingPostEvents.Add(new MarketingPostEvent
        {
            TenantId = tenantId,
            PostId = post.Id,
            Tipo = tipo,
            Detalle = MarketingService.Clip(detalle, 1000),
            ActorNombre = "Cola de publicacion"
        });
    }

    /// <summary>
    /// Guarda; si la pieza cambio en paralelo (un usuario la edito), recarga sus valores de BD y reintenta una vez:
    /// el resultado de la publicacion (lo importante) nunca se pierde.
    /// </summary>
    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries)
            {
                if (entry.Entity is MarketingPost post)
                {
                    var status = post.Status;
                    var publicadoAt = post.PublicadoAt;
                    await entry.ReloadAsync(ct);
                    if (entry.State == EntityState.Detached) { continue; }
                    post.Status = status;
                    post.PublicadoAt = publicadoAt;
                }
            }
            await _db.SaveChangesAsync(ct);
        }
    }
}
