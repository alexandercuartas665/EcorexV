using Ecorex.Application.Common;
using Ecorex.Application.Scheduling;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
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
///
/// Facebook/Instagram (ADR-0227):
/// - Una pagina PAUSADA no publica: sus publicaciones esperan en Programada hasta "Reanudar".
/// - Ritmo humano (<see cref="MetaPacing"/>): si la publicacion vence fuera de franja, sobre el tope diario o muy
///   pegada a la anterior, se REPROGRAMA (no falla) y queda en la bitacora.
/// - Error bloqueante (bloqueo, token, permisos): pausa la pagina y avisa a los administradores del tenant.
///   Transitorio: reintento automatico con espera creciente (max 3 intentos). Duplicado (506): falla sin reintento.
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

    /// <summary>Variacion aleatoria del ritmo: entero en [0, max]. Reemplazable en pruebas.</summary>
    public Func<int, int> Azar { get; set; } = max => Random.Shared.Next(0, max + 1);

    public async Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        // Barrido de PLATAFORMA: solo ids de tenant; el trabajo real corre con el tenant ambiente.
        var stale = nowUtc - StaleAfter;
        var pausadas = _db.MarketingMetaConnections.IgnoreQueryFilters().Where(c => c.PausedAtUtc != null).Select(c => c.Id);
        var pausadasTt = _db.MarketingTikTokConnections.IgnoreQueryFilters().Where(c => c.PausedAtUtc != null).Select(c => c.Id);
        return await _db.MarketingPublications.IgnoreQueryFilters().AsNoTracking()
            .Where(x => (x.Status == MarketingPublicationStatus.Programada && x.ScheduledAtUtc <= nowUtc
                    && (x.MetaConnectionId == null || !pausadas.Contains(x.MetaConnectionId.Value))
                    && (x.TikTokConnectionId == null || !pausadasTt.Contains(x.TikTokConnectionId.Value)))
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

        // 2) Vencidas, en orden de fecha (las de paginas pausadas esperan). Si empatan sale primero la que se creo
        // antes; Id no sirve de primer desempate porque SQL Server ordena los Guid distinto y pierde el orden v7.
        var pausadas = _db.MarketingMetaConnections.Where(c => c.PausedAtUtc != null).Select(c => c.Id);
        var pausadasTt = _db.MarketingTikTokConnections.Where(c => c.PausedAtUtc != null).Select(c => c.Id);
        var ids = await _db.MarketingPublications.AsNoTracking()
            .Where(x => x.Status == MarketingPublicationStatus.Programada && x.ScheduledAtUtc <= nowUtc
                && (x.MetaConnectionId == null || !pausadas.Contains(x.MetaConnectionId.Value))
                && (x.TikTokConnectionId == null || !pausadasTt.Contains(x.TikTokConnectionId.Value)))
            .OrderBy(x => x.ScheduledAtUtc).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        foreach (var id in ids)
        {
            if (ct.IsCancellationRequested) { break; }
            if (await ProcesarAsync(tenantId, id, ct)) { procesadas++; }
        }
        return procesadas;
    }

    public async Task<MarketingSimulacion> SimularAsync(ProgramarPublicacionRequest req, CancellationToken ct = default)
    {
        if (!MarketingRules.UsaConexion(req.Channel)) { return new(false, "El simulacro esta disponible para Facebook, Instagram y TikTok.", null); }
        var post = await _db.MarketingPosts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == req.PostId, ct);
        if (post is null) { return new(false, "La pieza no existe.", null); }
        var esTikTok = MarketingRules.EsTikTok(req.Channel);
        if (!esTikTok && req.MetaConnectionId is null) { return new(false, "Elige la pagina conectada.", null); }
        if (esTikTok && req.TikTokConnectionId is null) { return new(false, "Elige la cuenta de TikTok conectada.", null); }
        if (esTikTok && (req.TikTok?.Validar(null) ?? "Elige las opciones de TikTok (privacidad y demas).") is string errTt) { return new(false, errTt, null); }

        var medios = await MediosAsync(post.Id, ct);
        var texto = MarketingRules.ComponerTexto(MarketingService.Clip(req.TextoCanal, 4000) ?? post.Texto, post.Hashtags, post.Enlace);
        var error = MarketingRules.ValidarParaCanal(req.Channel, esTikTok ? null : req.Formato, texto, medios);
        if (error is not null) { return new(false, error, null); }
        var publisher = _publishers.FirstOrDefault(p => p.Channel == req.Channel);
        if (publisher is null) { return new(false, $"{MarketingRules.Etiqueta(req.Channel)} aun no tiene publicador en este servidor.", null); }

        var r = await publisher.PublishAsync(new MarketingPublishRequest(Guid.Empty, req.Channel, null, texto, post.ColorFondo, medios, 0,
            esTikTok ? null : req.MetaConnectionId, esTikTok ? null : req.Formato, Simular: true,
            esTikTok ? req.TikTokConnectionId : null, esTikTok ? req.TikTok!.ToJson() : null), ct);
        var salud = MarketingRules.DetectarPromesasSalud(texto);
        var detalle = r.Detalle;
        if (salud.Count > 0)
        {
            detalle = $"Revision de salud: el texto menciona {string.Join(", ", salud)}.\n{detalle}";
        }
        return new(r.Ok, r.Error, detalle);
    }

    private async Task<bool> ProcesarAsync(Guid tenantId, Guid publicationId, CancellationToken ct)
    {
        var pub = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == publicationId, ct);
        if (pub is null || pub.Status != MarketingPublicationStatus.Programada) { return false; }

        // Facebook/Instagram: la pagina debe seguir conectada y sin pausa; luego el ritmo humano.
        if (MarketingRules.EsMeta(pub.Channel))
        {
            var conn = pub.MetaConnectionId is Guid cid
                ? await _db.MarketingMetaConnections.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cid, ct)
                : null;
            if (conn is null)
            {
                pub.Status = MarketingPublicationStatus.Fallida;
                pub.Error = "La pagina de Facebook/Instagram ya no esta conectada. Conectala de nuevo y reprograma.";
                await RecalcularPiezaAsync(tenantId, pub, "fallo", $"{MarketingRules.Etiqueta(pub.Channel)}: {pub.Error}", ct);
                await SaveAsync(ct);
                return true;
            }
            if (conn.PausedAtUtc is not null) { return false; }
            var hueco = await HuecoAsync(pub, conn, tenantId, ct);
            if (hueco is DateTimeOffset h)
            {
                pub.ScheduledAtUtc = h;
                var tz = await ZonaAsync(tenantId, ct);
                AddEvento(tenantId, pub.PostId, "ritmo",
                    $"{MarketingRules.Etiqueta(pub.Channel)}: reprogramada por ritmo de publicacion para {TimeZoneInfo.ConvertTime(h, tz):yyyy-MM-dd HH:mm}.");
                try { await _db.SaveChangesAsync(ct); }
                catch (DbUpdateConcurrencyException) { /* otro ciclo o un usuario la cambio */ }
                return false;
            }
        }

        // TikTok (ADR-0229): la cuenta debe seguir conectada y sin pausa; luego el mismo ritmo humano.
        if (MarketingRules.EsTikTok(pub.Channel))
        {
            var tt = pub.TikTokConnectionId is Guid tid
                ? await _db.MarketingTikTokConnections.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tid, ct)
                : null;
            if (tt is null)
            {
                pub.Status = MarketingPublicationStatus.Fallida;
                pub.Error = "La cuenta de TikTok ya no esta conectada. Conectala de nuevo y reprograma.";
                await RecalcularPiezaAsync(tenantId, pub, "fallo", $"TikTok: {pub.Error}", ct);
                await SaveAsync(ct);
                return true;
            }
            if (tt.PausedAtUtc is not null) { return false; }
            var hueco = await HuecoTikTokAsync(pub, tt, tenantId, ct);
            if (hueco is DateTimeOffset h)
            {
                pub.ScheduledAtUtc = h;
                var tz = await ZonaAsync(tenantId, ct);
                AddEvento(tenantId, pub.PostId, "ritmo",
                    $"TikTok: reprogramada por ritmo de publicacion para {TimeZoneInfo.ConvertTime(h, tz):yyyy-MM-dd HH:mm}.");
                try { await _db.SaveChangesAsync(ct); }
                catch (DbUpdateConcurrencyException) { /* otro ciclo o un usuario la cambio */ }
                return false;
            }
        }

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

        var medios = await MediosAsync(post.Id, ct);
        var texto = MarketingRules.ComponerTexto(pub.TextoCanal ?? post.Texto, post.Hashtags, post.Enlace);

        MarketingPublishResult result;
        var error = MarketingRules.ValidarParaCanal(pub.Channel, pub.Formato, texto, medios);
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
                    post.ColorFondo, medios, pub.PartesPublicadas, pub.MetaConnectionId, pub.Formato,
                    TikTokConnectionId: pub.TikTokConnectionId, OpcionesCanal: pub.OpcionesCanal), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result = new MarketingPublishResult(false, pub.PartesPublicadas, Array.Empty<string>(), "Error inesperado del canal: " + ex.Message,
                    ErrorKind: PublishErrorKind.Transitorio);
            }
        }

        pub.PartesPublicadas = Math.Max(pub.PartesPublicadas, result.PartesPublicadas);
        if (result.ExternalIds.Count > 0)
        {
            var todos = string.IsNullOrWhiteSpace(pub.ExternalIds) ? result.ExternalIds : pub.ExternalIds.Split(',').Concat(result.ExternalIds);
            pub.ExternalIds = MarketingService.Clip(string.Join(',', todos.Where(s => !string.IsNullOrWhiteSpace(s))), 1000);
        }
        var canal = MarketingRules.Etiqueta(pub.Channel);
        if (result.Ok)
        {
            pub.Status = MarketingPublicationStatus.Publicada;
            pub.PublicadaAtUtc = _clock.GetUtcNow();
            pub.Error = null;
            pub.Permalink = MarketingService.Clip(result.Permalink, 500) ?? pub.Permalink;
            await RecalcularPiezaAsync(tenantId, pub, "publicada",
                $"{canal}: publicada ({Math.Max(1, pub.PartesPublicadas)} parte(s))." + (pub.Permalink is null ? string.Empty : " " + pub.Permalink)
                + (string.IsNullOrWhiteSpace(result.Detalle) ? string.Empty : " " + result.Detalle), ct);
        }
        else if (MarketingRules.UsaConexion(pub.Channel) && result.ErrorKind == PublishErrorKind.Transitorio
            && pub.Intentos < MetaErrorPolicy.MaxIntentosTransitorios)
        {
            // Reintento automatico con espera creciente; la pieza sigue Programado.
            var cuando = _clock.GetUtcNow() + MetaErrorPolicy.Espera(pub.Intentos);
            pub.Status = MarketingPublicationStatus.Programada;
            pub.ScheduledAtUtc = cuando;
            pub.Error = MarketingService.Clip(
                $"Reintento automatico {pub.Intentos + 1} de {MetaErrorPolicy.MaxIntentosTransitorios}. {Explicar(pub.Channel, PublishErrorKind.Transitorio)} {result.Error}", 1000);
            var tz = await ZonaAsync(tenantId, ct);
            AddEvento(tenantId, pub.PostId, "reintento",
                $"{canal}: {result.Error} Se reintenta a las {TimeZoneInfo.ConvertTime(cuando, tz):HH:mm}.");
        }
        else
        {
            var prefijo = MarketingRules.UsaConexion(pub.Channel) && result.ErrorKind is PublishErrorKind.Bloqueante or PublishErrorKind.Duplicado
                ? Explicar(pub.Channel, result.ErrorKind.Value) + " "
                : string.Empty;
            pub.Status = MarketingPublicationStatus.Fallida;
            pub.Error = MarketingService.Clip(prefijo + (result.Error ?? "El canal no publico la pieza."), 1000);
            await RecalcularPiezaAsync(tenantId, pub, "fallo", $"{canal}: {pub.Error}", ct);
            if (result.ErrorKind == PublishErrorKind.Bloqueante && pub.MetaConnectionId is Guid connId)
            {
                await PausarConexionAsync(tenantId, connId, $"{canal}: {result.Error}", ct);
            }
            else if (result.ErrorKind == PublishErrorKind.Bloqueante && pub.TikTokConnectionId is Guid ttId)
            {
                await PausarTikTokAsync(tenantId, ttId, $"{canal}: {result.Error}", ct);
            }
        }
        await SaveAsync(ct);
        return true;
    }

    /// <summary>Proximo hueco permitido por el ritmo de la pagina, o null si se puede publicar ya.</summary>
    private async Task<DateTimeOffset?> HuecoAsync(MarketingPublication pub, MarketingMetaConnection conn, Guid tenantId, CancellationToken ct)
    {
        var ahora = _clock.GetUtcNow();
        var desde = ahora.AddHours(-48);
        var recientes = await _db.MarketingPublications.AsNoTracking()
            .Where(x => x.MetaConnectionId == conn.Id && x.Id != pub.Id
                && ((x.Status == MarketingPublicationStatus.Publicada && x.PublicadaAtUtc >= desde)
                    || x.Status == MarketingPublicationStatus.Publicando))
            .Select(x => new { x.Channel, x.Formato, x.PublicadaAtUtc, x.UltimoIntentoAtUtc, x.ScheduledAtUtc })
            .ToListAsync(ct);
        var hechas = recientes
            .Select(x => new MetaPacing.Hecha(x.PublicadaAtUtc ?? x.UltimoIntentoAtUtc ?? x.ScheduledAtUtc, x.Channel,
                x.Formato ?? MarketingPublicationFormat.Feed))
            .ToList();
        var tz = await ZonaAsync(tenantId, ct);
        return MetaPacing.SiguienteHueco(ahora, tz, MetaPacing.Ajustes.De(conn), pub.Channel, pub.Formato ?? MarketingPublicationFormat.Feed,
            hechas, Azar);
    }

    private static string Explicar(MarketingChannel canal, PublishErrorKind kind)
        => MarketingRules.EsTikTok(canal) ? TikTokErrorPolicy.Explicar(kind) : MetaErrorPolicy.Explicar(kind);

    /// <summary>Hueco de ritmo de una cuenta de TikTok (mismas reglas que Meta; un solo tope diario).</summary>
    private async Task<DateTimeOffset?> HuecoTikTokAsync(MarketingPublication pub, MarketingTikTokConnection conn, Guid tenantId, CancellationToken ct)
    {
        var ahora = _clock.GetUtcNow();
        var desde = ahora.AddHours(-48);
        var recientes = await _db.MarketingPublications.AsNoTracking()
            .Where(x => x.TikTokConnectionId == conn.Id && x.Id != pub.Id
                && ((x.Status == MarketingPublicationStatus.Publicada && x.PublicadaAtUtc >= desde)
                    || x.Status == MarketingPublicationStatus.Publicando))
            .Select(x => new { x.PublicadaAtUtc, x.UltimoIntentoAtUtc, x.ScheduledAtUtc })
            .ToListAsync(ct);
        var hechas = recientes
            .Select(x => new MetaPacing.Hecha(x.PublicadaAtUtc ?? x.UltimoIntentoAtUtc ?? x.ScheduledAtUtc, MarketingChannel.TikTok,
                MarketingPublicationFormat.Feed))
            .ToList();
        var tz = await ZonaAsync(tenantId, ct);
        var ajustes = new MetaPacing.Ajustes(conn.MaxPorDia, conn.MaxPorDia, conn.MinutosEntre, conn.MinutosVariacion, conn.HoraInicio, conn.HoraFin);
        return MetaPacing.SiguienteHueco(ahora, tz, ajustes, MarketingChannel.TikTok, MarketingPublicationFormat.Feed, hechas, Azar);
    }

    /// <summary>Pausa la cuenta de TikTok por un error bloqueante y avisa a los administradores del tenant (mismo SaveChanges).</summary>
    private async Task PausarTikTokAsync(Guid tenantId, Guid connId, string motivo, CancellationToken ct)
    {
        var conn = await _db.MarketingTikTokConnections.FirstOrDefaultAsync(c => c.Id == connId, ct);
        if (conn is null || conn.PausedAtUtc is not null) { return; }
        var ahora = _clock.GetUtcNow();
        var tz = await ZonaAsync(tenantId, ct);
        conn.PausedAtUtc = ahora;
        conn.PausedReason = MarketingService.Clip($"Pausada automaticamente el {TimeZoneInfo.ConvertTime(ahora, tz):yyyy-MM-dd HH:mm}. {motivo}", 1000);
        await AvisarAdminsAsync(tenantId, $"Cuenta de TikTok pausada: {conn.DisplayName}",
            $"{TikTokErrorPolicy.Explicar(PublishErrorKind.Bloqueante)} Detalle: {motivo}", ct);
    }

    private async Task AvisarAdminsAsync(Guid tenantId, string titulo, string cuerpo, CancellationToken ct)
    {
        var admins = await _db.TenantUsers.AsNoTracking()
            .Where(u => (u.TenantRole == TenantRole.Owner || u.TenantRole == TenantRole.Admin) && u.Status == PlatformUserStatus.Active)
            .Select(u => u.Id).ToListAsync(ct);
        foreach (var adminId in admins)
        {
            _db.Notifications.Add(new Notification
            {
                TenantId = tenantId,
                RecipientTenantUserId = adminId,
                Kind = NotificationKind.General,
                Title = MarketingService.Clip(titulo, 200)!,
                Body = MarketingService.Clip(cuerpo, 1000)!,
                LinkRoute = "/marketing?tab=conexiones",
                ActorName = "Cola de publicacion"
            });
        }
    }

    /// <summary>Pausa la pagina por un error bloqueante de Meta y avisa a los administradores del tenant (mismo SaveChanges).</summary>
    private async Task PausarConexionAsync(Guid tenantId, Guid connId, string motivo, CancellationToken ct)
    {
        var conn = await _db.MarketingMetaConnections.FirstOrDefaultAsync(c => c.Id == connId, ct);
        if (conn is null || conn.PausedAtUtc is not null) { return; }
        var ahora = _clock.GetUtcNow();
        var tz = await ZonaAsync(tenantId, ct);
        conn.PausedAtUtc = ahora;
        conn.PausedReason = MarketingService.Clip($"Pausada automaticamente el {TimeZoneInfo.ConvertTime(ahora, tz):yyyy-MM-dd HH:mm}. {motivo}", 1000);

        await AvisarAdminsAsync(tenantId, $"Pagina pausada: {conn.PageName}",
            $"{MetaErrorPolicy.Explicar(PublishErrorKind.Bloqueante)} Detalle: {motivo}", ct);
    }

    private async Task<List<MarketingPublishItem>> MediosAsync(Guid postId, CancellationToken ct)
        => await (from pa in _db.MarketingPostAssets.AsNoTracking()
                  join a in _db.MarketingAssets.AsNoTracking() on pa.AssetId equals a.Id
                  where pa.PostId == postId
                  orderby pa.Orden
                  select new MarketingPublishItem(a.Kind, a.StoredFileId, a.FileName, a.MimeType, a.SizeBytes)).ToListAsync(ct);

    private TimeZoneInfo? _zona;

    private async Task<TimeZoneInfo> ZonaAsync(Guid tenantId, CancellationToken ct)
    {
        if (_zona is not null) { return _zona; }
        var tzId = await _db.Tenants.AsNoTracking().Where(x => x.Id == tenantId).Select(x => x.TimeZoneId).FirstOrDefaultAsync(ct);
        _zona = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        return _zona;
    }

    private void AddEvento(Guid tenantId, Guid postId, string tipo, string detalle)
        => _db.MarketingPostEvents.Add(new MarketingPostEvent
        {
            TenantId = tenantId,
            PostId = postId,
            Tipo = tipo,
            Detalle = MarketingService.Clip(detalle, 1000),
            ActorNombre = "Cola de publicacion"
        });

    /// <summary>Recalcula el estado de la pieza con su cola (incluido el cambio en memoria de <paramref name="cambiada"/>) y deja bitacora.</summary>
    private async Task RecalcularPiezaAsync(Guid tenantId, MarketingPublication cambiada, string tipo, string? detalle, CancellationToken ct)
    {
        var post = await _db.MarketingPosts.FirstOrDefaultAsync(x => x.Id == cambiada.PostId, ct);
        if (post is null) { return; }
        var estados = await _db.MarketingPublications.AsNoTracking().Where(x => x.PostId == post.Id)
            .Select(x => new { x.Id, x.Status }).ToListAsync(ct);
        var efectivos = estados.Select(x => x.Id == cambiada.Id ? cambiada.Status : x.Status);
        var nuevo = MarketingRules.EstadoSegunPublicaciones(post.Status, efectivos, post.PublicadoAt is not null);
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
    /// Guarda; si la pieza o la pagina cambiaron en paralelo (un usuario las edito), recarga sus valores de BD,
    /// reaplica lo que decidio la cola y reintenta una vez: el resultado de la publicacion nunca se pierde.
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
                else if (entry.Entity is MarketingTikTokConnection tt)
                {
                    var pausedAt = tt.PausedAtUtc;
                    var reason = tt.PausedReason;
                    await entry.ReloadAsync(ct);
                    if (entry.State == EntityState.Detached) { continue; }
                    tt.PausedAtUtc = pausedAt;
                    tt.PausedReason = reason;
                }
                else if (entry.Entity is MarketingMetaConnection conn)
                {
                    var pausedAt = conn.PausedAtUtc;
                    var reason = conn.PausedReason;
                    await entry.ReloadAsync(ct);
                    if (entry.State == EntityState.Detached) { continue; }
                    conn.PausedAtUtc = pausedAt;
                    conn.PausedReason = reason;
                }
            }
            await _db.SaveChangesAsync(ct);
        }
    }
}
